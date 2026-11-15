// EncounterGoldenTests.cs: the request and send-site goldens of the Encounter family (EncounterBase 0x2C, u16 sub,
// both directions) on the world's in-process back end, recorded on the code before the family got its models (rewrite
// Phase 4 lane L9, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Encounter/World-&lt;case&gt;.hex</c>: what the two duellists (the challenger, then the challenged)
    /// are sent, the in-process back end running the encounter (<see cref="Encounters"/>; no world-channel service):
    /// <list type="bullet">
    ///   <item>a duel started (/duel then /duelaccept: DetailsResponse 0x72 and ZoneIsReady 0x6B to both), the
    ///     challenged answering with DuelInvitationResponse 0x69 {hdr, u64 inviter, u8 accept} (accept, decline, a body
    ///     without the accept byte), RequestEntrance 0x6C by one and by both (PlayerEnter 2, State 0x6A, the fight line),
    ///     RequestExit 0x6D (Terminate 0x79 and Shutdown 6 to both, the chat lines), InvitationResponse 0x67 declined,
    ///     CancelPending 0x7C, an unhandled sub, a body too short for the header and an empty body;</item>
    ///   <item>the death window (0x7D / 0x7E) and a ParticipantMessage 0x78;</item>
    ///   <item>the typed entries (<see cref="Encounters.RequestEntrance"/> ..., rewrite Phase 5 wave D1, for lane L1b's
    ///     world-channel seam) given the requests' models: the same files as the fed cases.</item>
    /// </list>
    /// </summary>
    public sealed class EncounterGoldenTests
    {
        private const uint Zone = 0x7D912C;   // a landscape no other test uses
        private const ulong Red = 0x7D90_0501;
        private const ulong Blue = 0x7D90_0502;

        private static byte[] Packet(params byte[] subAndBody) => ZoneWire.Of(ZoneMessageOpcode.EncounterBase, subAndBody);

        private static byte[] Request(ushort sub, uint encounter, Action<GamePacketWriter> body = null)
            => Packet(Wire.Write(w => { w.WriteUShort(sub); w.Write(encounter); w.Write(encounter); body?.Invoke(w); }));

        public static IEnumerable<object[]> Cases => new[]
        {
            "DuelStart", "DuelAnswerAccept", "DuelAnswerDecline", "DuelAnswerShort", "EnterOne", "EnterBoth", "Exit",
            "InvitationDecline", "CancelPending", "Unknown", "Short", "Empty", "DeathShow", "DeathHide",
            "ParticipantMessage",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void World_Encounter_MatchesTheGolden(string name) => Run(name, typed: false);

        /// <summary>The requests' cases again, each request given to its typed entry as the model the dispatcher reads.</summary>
        public static IEnumerable<object[]> TypedCases => new[]
        {
            "DuelAnswerAccept", "DuelAnswerDecline", "DuelAnswerShort", "EnterOne", "EnterBoth", "Exit",
            "InvitationDecline", "CancelPending",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(TypedCases))]
        public void Typed_Encounter_MatchesTheFedGolden(string name) => Run(name, typed: true);

        /// <summary>
        /// A request {u32 encounter as pending, u32 encounter, body} with sub <paramref name="sub"/>: fed through the receive
        /// path (checked unless <paramref name="unchecked"/>), or, <paramref name="typed"/>, read as its model and given to
        /// the typed entry.
        /// </summary>
        private static void Ask(WorldSession s, bool typed, ushort sub, uint encounter, Action<GamePacketWriter> body = null,
            bool @unchecked = false)
        {
            if (!typed)
            {
                byte[] wire = Request(sub, encounter, body);
                if (@unchecked)
                    FakeWorld.FeedUnchecked(s, wire);
                else
                    FakeWorld.Feed(s, wire);
                return;
            }
            byte[] model = Wire.Write(w => { w.Write(encounter); w.Write(encounter); body?.Invoke(w); });
            T Read<T>() where T : ZoneMessage, new()
                => ZoneMessage.TryRead(model, out T m) ? m : throw new InvalidOperationException($"{typeof(T).Name} did not read");
            switch (sub)
            {
                case 0x67: Encounters.InvitationResponse(s.Player, Read<EncounterInvitationResponse>()); break;
                case 0x69: Encounters.DuelInvitationResponse(s.Player, Read<EncounterDuelInvitationResponse>()); break;
                case 0x6C: Encounters.RequestEntrance(s.Player, Read<EncounterRequestEntrance>()); break;
                case 0x6D: Encounters.RequestExit(s.Player, Read<EncounterRequestExit>()); break;
                case 0x7C: Encounters.CancelPending(s.Player, Read<EncounterCancelPending>()); break;
                default: throw new ArgumentOutOfRangeException(nameof(sub));
            }
        }

        private void Run(string name, bool typed)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession At(ulong guid, string who, float x)
            {
                WorldSession s = world.Session(guid, who);
                s.CharacterForTests.PositionX = x;
                s.CharacterForTests.ZoneId = Zone;
                s.Player.LoadingScreenDown = true;
                PlayerManager.PlayersForTests.Add(s.Player);
                return s;
            }
            WorldSession red = At(Red, "Red", 0f), blue = At(Blue, "Blue", 10f);
            try
            {
                uint Duel()
                {
                    Encounters.Challenge(red.Player, "Blue");
                    Encounters.Answer(blue.Player, Red, true);
                    return Encounters.IdOf(red.Player);
                }
                switch (name)
                {
                    case "DuelStart": Duel(); break;
                    case "DuelAnswerAccept":
                        Encounters.Challenge(red.Player, "Blue");
                        Ask(blue, typed, 0x69, 0, w => { w.Write(Red); w.Write((byte)1); });
                        break;
                    case "DuelAnswerDecline":
                        Encounters.Challenge(red.Player, "Blue");
                        Ask(blue, typed, 0x69, 0, w => { w.Write(Red); w.Write((byte)0); });
                        break;
                    case "DuelAnswerShort":
                        Encounters.Challenge(red.Player, "Blue");
                        Ask(blue, typed, 0x69, 0, w => w.Write(Red), @unchecked: true);
                        break;
                    case "EnterOne":
                    {
                        uint id = Duel();
                        Ask(red, typed, 0x6C, id, w => w.Write(0ul));
                        break;
                    }
                    case "EnterBoth":
                    {
                        uint id = Duel();
                        Ask(red, typed, 0x6C, id, w => w.Write(0ul));
                        Ask(blue, typed, 0x6C, id, w => w.Write(0ul));
                        break;
                    }
                    case "Exit":
                    {
                        uint id = Duel();
                        Ask(red, typed, 0x6C, id, w => w.Write(0ul));
                        Ask(blue, typed, 0x6C, id, w => w.Write(0ul));
                        Ask(red, typed, 0x6D, id);
                        break;
                    }
                    case "InvitationDecline":
                    {
                        uint id = Duel();
                        Ask(blue, typed, 0x67, id, w => { w.Write(Red); w.Write((byte)0); });
                        break;
                    }
                    case "CancelPending":
                        Encounters.Challenge(red.Player, "Blue");
                        Ask(blue, typed, 0x7C, 0);
                        Encounters.Answer(blue.Player, Red, true);
                        break;
                    case "Unknown": FakeWorld.FeedUnchecked(red, Request(0x70, 0, w => w.Write(5u))); break;
                    case "Short": FakeWorld.FeedUnchecked(red, Packet(0x6C, 0, 1, 2, 3)); break;
                    case "Empty": FakeWorld.FeedUnchecked(red, Packet()); break;
                    case "DeathShow": Encounters.SendDeathWindow(red.Player, true); break;
                    case "DeathHide":
                        Duel();
                        Encounters.SendDeathWindow(red.Player, false);
                        break;
                    case "ParticipantMessage": Private.Call(typeof(Encounters), "SendMessage", red, 7u, 1234u, blue); break;
                }
                Golden.MatchPackets($"Packets/Encounter/World-{name}", FakeWorld.Drain(red).Concat(FakeWorld.Drain(blue)).ToList(),
                    "EncounterBase 0x2C on the in-process back end: what the challenger, then the challenged, is sent (EncounterGoldenTests).");
            }
            finally
            {
                foreach (WorldSession s in new[] { red, blue })
                {
                    Encounters.Leave(s.Player, "logout");
                    PlayerManager.PlayersForTests.Remove(s.Player);
                }
            }
        }
    }
}
