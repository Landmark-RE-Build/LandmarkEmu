using LandmarkEmulator.Protocol.Zone.Records;

namespace LandmarkEmulator.WorldChannel
{
    /// <summary>
    /// The encounter broker (trace/architecture/world-channel-service.md §3.4, §4 "Encounters / duels", §6.5; build
    /// step 7, §8): the encounter <b>lifecycle</b> runs here, the <b>combat</b> stays in the zone. Every encounter
    /// request the client sends travels on the World channel (EncounterBase 0x2C; docs/encounters.md): RequestEntrance
    /// 0x6C (FUN_142cbe6e0 / 0.695 FUN_142d57a70), RequestExit 0x6D (FUN_142ca26b0 / FUN_142d3bbd0), CancelPending 0x7C
    /// (FUN_142c0cfb0 / FUN_142ca6d90), InvitationResponse 0x67 (FUN_143350240 / FUN_1433fc300) and
    /// DuelInvitationResponse 0x69 (FUN_1433501d0 / FUN_1433fc290). This class answers them with the S→C lifecycle
    /// packets — DetailsResponse 0x72, ZoneIsReady 0x6B, PlayerEnter 2, State 0x6A, Terminate 0x79, Shutdown 6 — in
    /// exactly the bytes the zone's Encounters.cs sends in-process (the 0.695 client's numbering, sent as given (docs/protocol.md §1.6); the Zone-channel destination as before, the client reads them in one handler FUN_142c428b0 →
    /// FUN_143310250 whatever the channel). The death window 0x7D / 0x7E stays the zone's (Health.cs).
    /// <para>The flow (messages in <see cref="EncounterMessages"/>, all on the link to the zone):</para>
    /// <list type="number">
    /// <item>/duel name is a <b>zone</b> command: the zone checks what only it knows (both online on one landscape within
    /// 150 m, neither in an encounter) and sends <b>EncounterCreateDuel</b>. A challenge is opened here (one minute, as
    /// in-process) and both players get the chat lines through <b>EncounterNotice</b> (the zone prints them).</item>
    /// <item>The answer: the client's 0x69 (World channel, here directly) or /duelaccept, /dueldecline (zone commands →
    /// <b>EncounterDuelAnswer</b>). Decline → two chat lines. Accept → <see cref="Start"/>: an encounter id from
    /// <see cref="EncounterMessages.FirstBrokerEncounterId"/>, DetailsResponse 0x72 (the receiver takes part, "may
    /// enter") then ZoneIsReady 0x6B to each, and <b>EncounterParticipants</b> state Open to the zone.</item>
    /// <item>Each client answers ZoneIsReady with RequestEntrance 0x6C: PlayerEnter 2 to everyone in the encounter, State
    /// 0x6A to the enterer. When all have entered: EncounterParticipants state <b>Running</b> (the zone's duel rules now
    /// apply) and "Duel: A vs B. Fight!" to both.</item>
    /// <item>Out: RequestExit 0x6D / InvitationResponse decline (here), or the zone's <b>EncounterForfeit</b> (a killing
    /// blow, out of range / off the landscape, /duelleave, logout). Shutdown 6 to the leaver; a duel then ends for the
    /// other with Terminate 0x79 + Shutdown 6 and "You win!"; EncounterParticipants state Ended.</item>
    /// </list>
    /// <para>
    /// Encounter ids this broker did not hand out (one the zone started itself while this service was away, when the
    /// gateway routes channel 1 to the zone) are passed on to the zone unchanged, so such an encounter can still be
    /// entered or left; likewise a 0x69 / 0x7C for a challenge this broker does not hold. When the zone link drops every
    /// encounter here is forgotten; the zone ends them on its side (spec §7, as it cancels brokered trades). Encounters
    /// are memory only (spec §6.1).
    /// </para>
    /// <para>
    /// Threading: <see cref="TryTake"/> runs on the gateway link's thread, <see cref="FromZone"/> on the zone link's and
    /// <see cref="Sweep"/> on a timer; the registry is guarded by one lock, packets are sent outside it.
    /// </para>
    /// </summary>
    public static class EncounterBroker
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>The subs (docs/encounters.md; the same constants as the zone's Encounters.cs).</summary>
        // The request subs this broker reads (the models: Protocol/Zone/Messages/Encounter).
        private const ushort SubInvitationResponse = 0x67, SubDuelInvitationResponse = 0x69, SubRequestEntrance = 0x6C,
            SubRequestExit = 0x6D, SubCancelPending = 0x7C;

        /// <summary>How long a duel challenge stays open (Encounters.ChallengeLifetime in-process).</summary>
        private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(1);

        private sealed class Participant
        {
            public ulong Connection, Character;
            public string Name = "";
            public bool Entered;
        }

        private sealed class Encounter
        {
            public uint Id;
            public string Kind = "";
            public readonly List<Participant> Participants = new();
            public DateTime Started = DateTime.UtcNow;
            public bool AllEntered => Participants.Count > 0 && Participants.All(p => p.Entered);
            public uint State => AllEntered ? EncounterMessages.StateRunning : EncounterMessages.StateOpen;
            public Participant Of(ulong character) => Participants.FirstOrDefault(p => p.Character == character);
        }

        private sealed class DuelChallenge
        {
            public Participant From, To;
            public DateTime At = DateTime.UtcNow;
        }

        private static readonly object sync = new();
        private static readonly Dictionary<uint, Encounter> encounters = new();
        private static readonly Dictionary<ulong, Encounter> encounterOf = new();
        /// <summary>Open duel challenges: challenged character → challenge.</summary>
        private static readonly Dictionary<ulong, DuelChallenge> challenges = new();
        private static uint nextId = EncounterMessages.FirstBrokerEncounterId - 1;

        /// <summary>WorldChannel.json EncounterBroker (default true): false hands every encounter packet on to the zone as in step 2.</summary>
        public static bool Enabled { get; set; } = true;

        private static Func<IInternalMessage, bool> toGateway, toZone;

        /// <summary>The two links' send functions (<see cref="ChannelRelay"/>).</summary>
        public static void Start(Func<IInternalMessage, bool> gateway, Func<IInternalMessage, bool> zone)
        {
            toGateway = gateway;
            toZone = zone;
        }

        // ---- from the client (World channel) ---------------------------------------------------------------------------

        /// <summary>
        /// A channel-1 packet from the gateway: true when it was an encounter request this broker took (for an
        /// encounter or a challenge it holds); false hands it on to the zone (its own encounters, or anything else).
        /// Wire: u16 base 0x2C (bytes 2C 00), i16 sub, u32 pending id, u32 encounter id, body (reader FUN_142b7dda0).
        /// </summary>
        public static bool TryTake(TunnelFromExternal packet)
        {
            byte[] p = packet.Packet;
            if (!Enabled || p.Length < 12 || p[0] != 0x2C || p[1] != 0x00)
                return false;
            ushort sub = (ushort)(p[2] | (p[3] << 8));
            ulong me = packet.CharacterGuid;
            byte[] body = p[4..];
            try
            {
                // The header every request starts with (RequestExit is that header alone; the length check above holds it).
                ZoneMessage.TryRead(body, out EncounterRequestExit header);
                uint pending = header.Pending;
                uint encounterId = header.EncounterId;
                switch (sub)
                {
                    case SubRequestEntrance:
                        // {u32 pending (manager +0x3e0c), u32 encounter, u64 (game +0x32508)} after ZoneIsReady.
                        return Enter(me, encounterId);
                    case SubRequestExit:
                        return Leave(me, EncounterMessages.ReasonLeft);
                    case SubCancelPending:
                    {
                        // {u32 (manager +0x3e0c)}: the challenged player drops the pending encounter (FUN_142c0cfb0).
                        bool ours;
                        lock (sync)
                            ours = challenges.Remove(me);
                        if (ours)
                            log.Info($"Character {me} cancelled a pending encounter ({pending}).");
                        return ours;
                    }
                    case SubInvitationResponse:
                    {
                        // {u64 player, u8 accept} (FUN_143350240; the client also auto-accepts one invitation kind).
                        ZoneMessage.TryRead(body, out EncounterInvitationResponse response);
                        if (response.FieldsRead < 1)
                            return Unreadable(packet, sub);
                        bool accept = response.FieldsRead == 2 && response.Accept;
                        bool ours;
                        lock (sync)
                            ours = encounterOf.ContainsKey(me);
                        if (!ours)
                            return IsOurs(encounterId);
                        log.Info($"Character {me} answered encounter {encounterId}: {(accept ? "accept" : "decline")}.");
                        if (!accept)
                            Leave(me, EncounterMessages.ReasonDeclined);
                        return true;
                    }
                    case SubDuelInvitationResponse:
                    {
                        // {u64 inviter, u8 accept} (FUN_1433501d0).
                        ZoneMessage.TryRead(body, out EncounterDuelInvitationResponse response);
                        if (response.FieldsRead < 1)
                            return Unreadable(packet, sub);
                        ulong inviter = response.Inviter;
                        bool accept = response.FieldsRead == 2 && response.Accept;
                        bool ours;
                        lock (sync)
                            ours = challenges.ContainsKey(me);
                        if (!ours)
                            return false;
                        Answer(me, inviter, accept);
                        return true;
                    }
                    default:
                        // Other requests (none in 0.589's send sites) belong to whoever holds the encounter.
                        return IsOurs(encounterId);
                }
            }
            catch (Exception e)
            {
                log.Debug($"Unreadable encounter packet 0x2C/0x{sub:X} from connection {packet.ConnectionId:X}: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// A request whose body ends before a field the broker needs: handed on to the zone with a debug line, as the old
        /// reader's exception did.
        /// </summary>
        private static bool Unreadable(TunnelFromExternal packet, ushort sub)
        {
            log.Debug($"Unreadable encounter packet 0x2C/0x{sub:X} from connection {packet.ConnectionId:X}: the body ends early.");
            return false;
        }

        /// <summary>An id from this broker's range: ours even when the encounter is already gone (the zone never knew it).</summary>
        private static bool IsOurs(uint encounterId) => encounterId >= EncounterMessages.FirstBrokerEncounterId;

        // ---- from the zone -----------------------------------------------------------------------------------------------

        /// <summary>An encounter message from the zone (CreateDuel / DuelAnswer / Forfeit). True when it was one.</summary>
        public static bool FromZone(ServicePacket packet)
        {
            switch (EncounterMessages.Parse(packet))
            {
                case EncounterCreateDuel duel:
                    Challenge(duel);
                    return true;
                case EncounterDuelAnswer answer:
                    Answer(answer.Character, answer.Inviter, answer.Accept);
                    return true;
                case EncounterForfeit forfeit:
                    Forfeit(forfeit);
                    return true;
                case null:
                    return false;
                default:
                    log.Debug($"Encounter message 0x{packet.Sub:X} from the zone: not for the world channel.");
                    return true;
            }
        }

        // ---- duels (the texts are the in-process Encounters.cs lines, printed by the zone through EncounterNotice) -------

        /// <summary>/duel name, checked by the zone (range, landscape, online): open the challenge (Encounters.Challenge).</summary>
        private static void Challenge(EncounterCreateDuel duel)
        {
            var from = new Participant { Connection = duel.ChallengerConnection, Character = duel.Challenger, Name = duel.ChallengerName };
            var to = new Participant { Connection = duel.TargetConnection, Character = duel.Target, Name = duel.TargetName };
            lock (sync)
            {
                if (duel.Challenger == 0 || duel.Target == 0 || duel.Challenger == duel.Target)
                    return;
                // The zone checked its mirror of the registry; this is the authority (a push may be in flight).
                if (encounterOf.ContainsKey(duel.Challenger) || encounterOf.ContainsKey(duel.Target))
                {
                    Notice(duel.Challenger, "One of you is already in an encounter.");
                    return;
                }
                challenges[duel.Target] = new DuelChallenge { From = from, To = to };
            }
            Notice(duel.Challenger, $"You challenged {to.Name} to a duel.");
            Notice(duel.Target, $"{from.Name} challenges you to a duel. Type /duelaccept or /dueldecline.");
            log.Info($"{from.Name} challenged {to.Name} to a duel.");
        }

        /// <summary>/duelaccept, /dueldecline, or the client's DuelInvitationResponse 0x69 (Encounters.Answer).</summary>
        private static void Answer(ulong character, ulong inviter, bool accept)
        {
            DuelChallenge c;
            lock (sync)
            {
                if (!challenges.Remove(character, out c) || DateTime.UtcNow - c.At > ChallengeLifetime
                    || (inviter != 0 && c.From.Character != inviter))
                {
                    Notice(character, "You have no duel challenge to answer.");
                    return;
                }
            }
            if (!accept)
            {
                Notice(c.From.Character, $"{c.To.Name} declined your duel.");
                Notice(character, "Duel declined.");
                log.Info($"{c.To.Name} declined {c.From.Name}'s duel.");
                return;
            }
            Start("duel", c.From, c.To);
        }

        /// <summary>The zone's combat rules took a participant out (Encounters.Hit / Update / Leave), or a player left the world.</summary>
        private static void Forfeit(EncounterForfeit forfeit)
        {
            lock (sync)
            {
                challenges.Remove(forfeit.Character);
                if (forfeit.Reason == EncounterMessages.ReasonLogout)
                    foreach (ulong target in challenges.Where(c => c.Value.From.Character == forfeit.Character).Select(c => c.Key).ToList())
                        challenges.Remove(target);
            }
            if (forfeit.EncounterId == 0)
                return;
            if (!Leave(forfeit.Character, forfeit.Reason))
                log.Debug($"Forfeit of encounter {forfeit.EncounterId} by character {forfeit.Character}: not in one here.");
        }

        // ---- lifecycle (docs/encounters.md "Server": the order the client's handlers require) ----------------------------

        /// <summary>Starts an encounter: every participant is told its zone is ready and is expected to ask to enter.</summary>
        private static void Start(string kind, params Participant[] participants)
        {
            Encounter e;
            lock (sync)
            {
                e = new Encounter { Id = NextId(), Kind = kind };
                foreach (Participant p in participants)
                {
                    if (encounterOf.TryGetValue(p.Character, out Encounter old))
                        old.Participants.RemoveAll(x => x.Character == p.Character);
                    p.Entered = false;
                    e.Participants.Add(p);
                    encounterOf[p.Character] = e;
                }
                encounters[e.Id] = e;
            }
            foreach (Participant p in participants)
            {
                // 1. DetailsResponse (0x72) first: "may enter" (game +0x327c8 = 1, FUN_143273c70); 2. ZoneIsReady (0x6B):
                // the client answers RequestEntrance (FUN_142cbe6e0 checks +0x327c8 == 1).
                SendDetails(p, e);
                Send(p, new EncounterZoneIsReady { Pending = e.Id, EncounterId = e.Id });
            }
            Push(e, EncounterMessages.StateOpen);
            log.Info($"Encounter {e.Id} ({kind}) started: {string.Join(", ", participants.Select(p => p.Name))}.");
        }

        /// <summary>RequestEntrance: the participant is in; everyone in the encounter sees PlayerEnter, then its state.</summary>
        private static bool Enter(ulong character, uint encounterId)
        {
            Encounter e;
            Participant me;
            List<Participant> all;
            bool running;
            lock (sync)
            {
                if (!encounters.TryGetValue(encounterId, out e))
                    return IsOurs(encounterId);
                me = e.Of(character);
                if (me == null)
                    return true;
                me.Entered = true;
                all = e.Participants.ToList();
                running = e.AllEntered;
            }
            foreach (Participant p in all)
                Send(p, new EncounterPlayerEnter { Pending = e.Id, EncounterId = e.Id, Player = character });
            Send(me, new EncounterState { Pending = e.Id, EncounterId = e.Id });
            if (running)
            {
                Push(e, EncounterMessages.StateRunning);
                if (e.Kind == "duel")
                    foreach (Participant p in all)
                        Notice(p.Character, $"Duel: {string.Join(" vs ", all.Select(x => x.Name))}. Fight!");
            }
            return true;
        }

        /// <summary>A participant leaves; a duel left with one ends for the other; an encounter left empty ends. False = not in one here.</summary>
        private static bool Leave(ulong character, byte reason)
        {
            Encounter e;
            Participant me;
            lock (sync)
            {
                challenges.Remove(character);
                if (!encounterOf.Remove(character, out e))
                    return false;
                me = e.Of(character) ?? new Participant { Character = character };
                e.Participants.Remove(me);
            }
            // Terminate {false} + Shutdown, as the zone's Encounters.Leave (Shutdown alone leaves the client's encounter
            // state set: 0.695 FUN_143315580 only fires the UI ":exit" event; Terminate resets it, FUN_142ca6d90).
            SendEnd(me, e.Id);
            bool defeated = reason == EncounterMessages.ReasonDefeated;
            if (e.Kind == "duel")
            {
                Participant winner;
                lock (sync)
                    winner = e.Participants.FirstOrDefault();
                if (winner != null)
                {
                    Notice(winner.Character, $"{me.Name} {(defeated ? "was defeated" : "left the duel")}. You win!");
                    End(e);
                }
                else
                    Push(e, EncounterMessages.StateEnded);
                if (reason != EncounterMessages.ReasonLogout)
                    Notice(character, defeated ? "You lost the duel." : "You left the duel.");
            }
            else
            {
                bool empty;
                lock (sync)
                    empty = e.Participants.Count == 0;
                if (empty)
                    End(e);
                else
                    Push(e, e.State);
            }
            log.Info($"Character {character} ({me.Name}) left encounter {e.Id} (reason {reason}).");
            return true;
        }

        /// <summary>
        /// Ends an encounter: Terminate (0x79) then Shutdown (6) to everyone still in it. Terminate's bool is "took too
        /// long" (the client prints the code string "TookTooLong" when it is set; 0.695 case 0x79 at 0x1433bdbcd), so a
        /// normal end sends false (Encounters.End).
        /// </summary>
        private static void End(Encounter e)
        {
            List<Participant> rest;
            lock (sync)
            {
                encounters.Remove(e.Id);
                rest = e.Participants.ToList();
                foreach (Participant p in rest)
                    encounterOf.Remove(p.Character);
            }
            foreach (Participant p in rest)
            {
                SendEnd(p, e.Id);
            }
            // The zone forgets it, with whoever was still in it (its mirror of the participants).
            Zone(new EncounterParticipants
            {
                EncounterId = e.Id, Kind = e.Kind, State = EncounterMessages.StateEnded, Characters = rest.Select(p => p.Character).ToList()
            });
            lock (sync)
                e.Participants.Clear();
            log.Info($"Encounter {e.Id} ({e.Kind}) ended.");
        }

        /// <summary>Timer: stale challenges expire (the in-process Update tick did this each server tick).</summary>
        public static void Sweep()
        {
            lock (sync)
                foreach (ulong stale in challenges.Where(c => DateTime.UtcNow - c.Value.At > ChallengeLifetime).Select(c => c.Key).ToList())
                    challenges.Remove(stale);
        }

        /// <summary>The zone link is gone: the zone ends the encounters it mirrored itself (Terminate + Shutdown); forget them here.</summary>
        public static void ZoneLost()
        {
            int n;
            lock (sync)
            {
                n = encounters.Count;
                encounters.Clear();
                encounterOf.Clear();
                challenges.Clear();
            }
            if (n > 0)
                log.Warn($"Zone link lost: {n} encounter(s) forgotten (the zone ends them).");
        }

        // ---- to the zone -------------------------------------------------------------------------------------------------

        /// <summary>EncounterParticipants with the encounter's current list (spec §6.5: on every state change).</summary>
        private static void Push(Encounter e, uint state)
        {
            List<ulong> chars;
            lock (sync)
                chars = e.Participants.Select(p => p.Character).ToList();
            Zone(new EncounterParticipants { EncounterId = e.Id, Kind = e.Kind, State = state, Characters = chars });
        }

        /// <summary>A system chat line to one player, printed by the zone (EncounterNotice).</summary>
        private static void Notice(ulong character, string text)
        {
            if (!Zone(new EncounterNotice { Character = character, Text = text }))
                log.Debug($"Notice to character {character} not sent (zone unreachable): {text}");
        }

        private static bool Zone(ISocialMessage message) => toZone?.Invoke(message.ToPacket()) ?? false;

        private static uint NextId()
        {
            // Never 0, never below the broker's range (the zone's own encounters count up from 1).
            if (++nextId < EncounterMessages.FirstBrokerEncounterId || nextId == uint.MaxValue)
                nextId = EncounterMessages.FirstBrokerEncounterId;
            return nextId;
        }

        // ---- packets (byte-identical to the zone's Encounters.cs; comments there give the client readers) ----------------

        /// <summary>
        /// One encounter packet to a client (an EncounterBase 0x2C model, its whole wire packet: bytes 2C 00, u16 sub, u32
        /// pending id, u32 encounter id, body). The client finds its pending encounter by the pending id (FUN_143268a70 /
        /// FUN_143261290) and keeps the encounter id at game +0x32f28; the zone sends the encounter id in both fields, so
        /// does this.
        /// </summary>
        private static void Send(Participant to, ZoneMessage message)
            => toGateway?.Invoke(new TunnelToExternal
            {
                Destination = new ExternalDestination(to.Connection, GatewayChannel.Zone, ExternalDestination.Reliable),
                Packet = ZoneWire.Encode(message)
            });

        /// <summary>Terminate (0x79, not "took too long") then Shutdown (6) with the receiver's guid.</summary>
        private static void SendEnd(Participant to, uint encounterId)
        {
            Send(to, new EncounterTerminate { Pending = encounterId, EncounterId = encounterId, TookTooLong = false });
            Send(to, new EncounterShutdown { Pending = encounterId, EncounterId = encounterId, Player = to.Character });
        }

        /// <summary>
        /// EncounterDetailsResponse (0x72; reader FUN_1432e5dd0): the details with the encounter's id and kind, the
        /// receiver taking part and every other field 0 / false. Its three RewardBundles carry icon and name text 0, where
        /// the zone's (Game/Combat/Encounters.cs) carry 0xFFFFFFFF (the live empty-bundle values). With the receiver taking
        /// part and the bool after the details false the client records the encounter as joinable (game +0x327c8 = 1,
        /// FUN_143273c70) and keeps the header's pending id (+0x14) for its RequestEntrance.
        /// </summary>
        private static void SendDetails(Participant to, Encounter e)
            => Send(to, new EncounterDetailsResponse
            {
                Pending = e.Id, EncounterId = e.Id, DetailsId = e.Id, Kind = e.Kind ?? "", Participant = true,
                Reward0 = EmptyBundle(), Reward1 = EmptyBundle(), Reward2 = EmptyBundle(),
            });

        /// <summary>An empty RewardBundle as this service has always written it: every field 0 (icon and name text too).</summary>
        private static RewardBundle EmptyBundle() => new() { IconId = 0, NameTextId = 0 };

        /// <summary>Encounters and open challenges now (for the log).</summary>
        public static (int Encounters, int Challenges) Count
        {
            get
            {
                lock (sync)
                    return (encounters.Count, challenges.Count);
            }
        }
    }
}
