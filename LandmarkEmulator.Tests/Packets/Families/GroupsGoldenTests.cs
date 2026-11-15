// GroupsGoldenTests.cs: the send-site and request goldens of the Groups family (GroupsBase 0x2B, both directions),
// recorded on the code before the family got its packet models (rewrite Phase 4, lane L1a, commit A of the per-family
// recipe: docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The Groups family end to end, in both processes that run it, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Groups/World-&lt;player&gt;.hex</c>: the world's in-process groups (Game/Social/Groups.cs,
    ///     no social service) for four players, one file per player, every request fed through the receive path: invites
    ///     by name and by guid (unknown, invited, already invited, already grouped, full), joins (accepted, declined, with
    ///     no invite, short), the party-frame rows, set owner, kick, leave, disband, an invite that lapses, the hidden
    ///     "/party" subs (auto-party, flags, description, find, info, join), the Chaos Cavern trip's accept with no trip,
    ///     an unknown sub, the content invite (<c>SendContentInvite</c>) and a group the service forgot (<c>ServiceState</c>).</item>
    ///   <item><c>World-Forwarded.txt</c>: with the social service remote, what the world hands it for each request it
    ///     forwards (sub, body, the requester's member record), and what the player is sent for the subs the world keeps.</item>
    ///   <item><c>Social-&lt;character&gt;.hex</c>: the social service (SocialHub on a loopback port, in-memory store, two
    ///     world links) for four characters, three on world 1 and one on world 2, one file per character: invites, joins
    ///     (a member on another world sees hidden locations), a row update, refusals, set owner, kick, leave, disband, an
    ///     unreadable invite and a kick by a non-leader. Barrier invites for unknown names follow each case on both links (the requester's world first),
    ///     so the streams are the same on every run.</item>
    /// </list>
    /// </summary>
    public sealed class GroupsGoldenTests
    {
        private const ulong Ana = 0x7D50_0001, Bo = 0x7D50_0002, Cy = 0x7D50_0003, Di = 0x7D50_0004, Ev = 0x7D50_0005,
            Ghost = 0x7D50_0099;
        private const ulong AnaConnection = 0x7D5C_0001, BoConnection = 0x7D5C_0002, CyConnection = 0x7D5C_0003,
            DiConnection = 0x7D5C_0004;

        // ------------------------------------------------------------------------------------------------ the world

        [Fact]
        public void World_Session_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            var players = new Dictionary<string, WorldSession>();
            var streams = new Dictionary<string, List<byte[]>>();
            foreach ((ulong guid, string name) in new[] { (Ana, "Ana"), (Bo, "Bo"), (Cy, "Cy"), (Di, "Di"), (Ev, "Ev") })
            {
                WorldSession s = world.Session(guid, name);
                s.CharacterForTests.ZoneId = 5;
                PlayerManager.PlayersForTests.Add(s.Player);
                players[name] = s;
                streams[name] = new List<byte[]>();
            }
            void Collect()
            {
                foreach ((string name, WorldSession s) in players)
                    streams[name].AddRange(FakeWorld.Drain(s));
            }
            void Send(string who, byte sub, byte[] body, bool check = true)
            {
                byte[] wire = GroupsWire(sub, body);
                if (check)
                    FakeWorld.Feed(players[who], wire);
                else
                    FakeWorld.FeedUnchecked(players[who], wire);
                Collect();
            }
            void Tick(int ms)
            {
                world.Advance(ms);
                Groups.Update();
                Collect();
            }

            Send("Ana", 1, Invite(Ana, "Ana", 0, "Nobody"));                     // unknown by name: 9
            Send("Ana", 1, Invite(Ana, "Ana", Ghost, ""));                       // unknown by guid: 9
            Send("Ana", 1, Invite(Ana, "Ana", 0, " bo "));                       // invited (name trimmed, any case)
            Send("Ana", 1, Invite(Ana, "Ana", Bo, ""));                          // already invited: 13
            Send("Ana", 1, Invite(Ana, "Ana", Ana, ""));                         // yourself: nothing
            Send("Bo", 2, Join(1));                                              // accepted: the group forms
            Tick(1500);                                                          // the first party-frame rows
            Send("Ana", 1, Invite(Ana, "Ana", Cy, ""));
            Send("Cy", 2, Join(1));                                              // a third member: AddMember
            Send("Ana", 1, Invite(Ana, "Ana", Bo, ""));                          // already grouped: 14
            Send("Ana", 1, Invite(Ana, "Ana", Di, ""));
            Send("Di", 2, Join(1));                                              // the fourth member
            Send("Ana", 1, Invite(Ana, "Ana", Ev, ""));                          // full: 5
            Send("Ev", 2, Join(2));                                              // declined: 16 to nobody (no invite)
            Send("Ev", 2, Join(1));                                              // no invite: 2
            Send("Ev", 2, new byte[] { 1, 0 });                                  // short: read as decline
            Tick(1500);                                                          // rows again (unchanged: nothing)
            players["Bo"].LastPositionForTests = new System.Numerics.Vector3(40f, 0f, 40f);
            Tick(1500);                                                          // Bo moved: UpdateMember
            Send("Ana", 8, SetOwner(Bo));                                        // the crown to Bo
            Send("Ana", 8, SetOwner(Cy));                                        // not the leader any more: nothing
            Send("Bo", 8, new byte[] { 1, 0, 0, 0, 0 });                         // short: nothing
            Send("Bo", 5, Kick(Bo, Di));                                         // kicked
            Send("Ana", 5, Kick(Ana, Cy));                                       // not the leader: nothing
            Send("Bo", 5, new byte[] { 1, 0, 0, 0 });                            // short: nothing
            Send("Bo", 3, Header());                                             // auto-party while grouped: 3
            Send("Di", 3, Header());                                             // auto-party alone: 5
            Send("Bo", 7, Header().Concat(new byte[] { 0x0C }).ToArray());       // flags by the leader: applied to all
            Send("Ana", 7, Header().Concat(new byte[] { 0x0C }).ToArray());      // flags by a member: 3
            Send("Di", 7, Header());                                             // flags alone, short: 2
            Send("Bo", 9, Header().Concat(Str("Looking for miners")).ToArray()); // description by the leader
            Send("Bo", 9, Header().Concat(Str(new string('x', 140))).ToArray()); // cut to 127
            Send("Ana", 9, Header().Concat(Str("Mine")).ToArray());              // by a member: 3
            Send("Di", 9, new byte[] { 1, 0, 0, 0, 0, 0, 0, 0, 9, 0, 0, 0 }, check: false);   // unreadable text, alone
            Send("Bo", 0x0D, Header());                                          // lfm search: no reply
            Send("Bo", 0x0E, Header().Concat(BitConverter.GetBytes(1u)).ToArray());   // own group's info: 0
            Send("Bo", 0x0E, Header().Concat(BitConverter.GetBytes(77u)).ToArray());  // another group: 2
            Send("Di", 0x0E, Header());                                          // alone, short: 2
            Send("Bo", 0x10, Header().Concat(BitConverter.GetBytes(1u)).ToArray());   // lfm join while grouped: 2
            Send("Di", 0x10, Header());                                          // alone: 3
            Send("Di", 0x26, AcceptTeleport(Bo));                                // no trip waiting: nothing
            Send("Di", 0x26, new byte[] { 1, 0, 0 });                            // short: nothing
            Send("Di", 0x2A, new byte[] { 1, 2, 3 });                            // an unknown sub: unanswered
            Groups.SendContentInvite(players["Ana"].Player, players["Bo"].Player);             // the cavern trip offer
            Collect();
            Send("Ana", 4, Header());                                            // Ana leaves: Bo, Cy stay
            Send("Cy", 4, Array.Empty<byte>());                                  // Cy leaves: too small
            Send("Bo", 1, Invite(Bo, "Bo", Cy, ""));
            Send("Cy", 2, Join(1));
            Send("Cy", 6, Header());                                             // disband by a member: nothing
            Send("Bo", 6, Header());                                             // disband by the leader
            Send("Di", 1, Invite(Di, "Di", Ev, ""));
            Tick(121_000);                                                       // the invite lapses: RemoveInvitation
            Send("Ev", 2, Join(1));                                              // too late: 2
            Send("Ana", 1, new byte[] { 1, 2, 3 }, check: false);                // unreadable invite: nothing
            Groups.ServiceState(Ana, 9, 0, GroupStateForZone.FlagEntry);         // a group the service forgot
            Collect();

            foreach ((string name, List<byte[]> packets) in streams)
                Golden.MatchPackets($"Packets/Groups/World-{name}", packets,
                    $"What {name} is sent by the world's in-process groups through one scripted session (GroupsGoldenTests).");
        }

        [Fact]
        public void World_Forwarded_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession ana = world.Session(Ana, "Ana");
            ana.CharacterForTests.ZoneId = 5;
            ana.LastPositionForTests = new System.Numerics.Vector3(1.5f, 2f, -3f);
            PlayerManager.PlayersForTests.Add(ana.Player);
            PropertyInfo property = typeof(SocialServices).GetProperty(nameof(SocialServices.Groups))!;
            object before = property.GetValue(null);
            var service = DispatchProxy.Create<IGroupService, RecordingGroups>();
            property.GetSetMethod(true)!.Invoke(null, new object[] { service });
            var text = new StringBuilder();
            try
            {
                foreach ((byte sub, byte[] body) in new (byte, byte[])[]
                {
                    (1, Invite(Ana, "Ana", 0, "Bo")), (1, new byte[] { 1, 2, 3 }), (2, Join(1)), (2, Array.Empty<byte>()),
                    (4, Header()), (5, Kick(Ana, Bo)), (5, new byte[] { 9 }), (6, Header()), (8, SetOwner(Bo)),
                    (8, Array.Empty<byte>()), (3, Header()), (7, Header().Concat(new byte[] { 4 }).ToArray()),
                    (9, Header().Concat(Str("x")).ToArray()), (0x0E, Header()), (0x10, Header()), (0x26, AcceptTeleport(Bo)),
                })
                {
                    FakeWorld.FeedUnchecked(ana, GroupsWire(sub, body));
                    text.Append($"client sub 0x{sub:X2} body {Wire.Show(body)}\n");
                    foreach (string call in ((RecordingGroups)(object)service).Calls)
                        text.Append("  service ").Append(call).Append('\n');
                    ((RecordingGroups)(object)service).Calls.Clear();
                    foreach (byte[] packet in FakeWorld.Drain(ana))
                        text.Append("  client ").Append(Wire.Show(packet)).Append('\n');
                }
            }
            finally
            {
                property.GetSetMethod(true)!.Invoke(null, new[] { before });
            }
            Golden.MatchText("Packets/Groups/World-Forwarded", text.ToString(),
                "With the social service remote: each client request, what the world handed the service, what the player got (GroupsGoldenTests).");
        }

        /// <summary>A group service that writes down what the world hands it (reachable, no groups).</summary>
        public class RecordingGroups : DispatchProxy
        {
            public List<string> Calls { get; } = new();

            protected override object Invoke(MethodInfo targetMethod, object[] args)
            {
                switch (targetMethod.Name)
                {
                    case nameof(IGroupService.Request):
                        Calls.Add($"Request {Describe(args)}");
                        return true;
                    case nameof(IGroupService.PublishRow):
                        Calls.Add($"PublishRow {Describe(args)}");
                        return true;
                    case "get_" + nameof(IGroupService.IsConnected):
                        return true;
                    case nameof(IGroupService.GroupedHere):
                        return Array.Empty<ulong>();
                }
                Type r = targetMethod.ReturnType;
                return r == typeof(void) ? null : r.IsValueType ? Activator.CreateInstance(r) : null;
            }

            /// <summary>The arguments after the player: numbers in hex, byte arrays as hex bytes.</summary>
            private static string Describe(object[] args) => string.Join(" | ", args.Skip(1).Select(a => a switch
            {
                byte[] bytes => Wire.Show(bytes),
                ReadOnlyMemory<byte> memory => Wire.Show(memory.ToArray()),
                byte b => $"0x{b:X2}",
                uint u => $"0x{u:X}",
                int i => i.ToString(),
                null => "null",
                _ => a.ToString(),
            }));
        }

        // ------------------------------------------------------------------------------------------------ the social service

        [Fact]
        public void SocialService_Session_MatchesTheGolden()
        {
            var store = new MemorySocialStore();
            using var social = new SocialEnd(store);
            social.Barrier();                                                               // the entry bursts
            social.Request(1, Ana, 1, Invite(Ana, "Ana", 0, "Bo"), row: true);              // invited by name
            social.Barrier();
            social.Request(1, Ana, 1, Invite(Ana, "Ana", Bo, ""));                          // already invited: 13
            social.Barrier();
            social.Request(1, Bo, 2, Join(1), row: true);                                   // accepted: the group forms
            social.Barrier();
            social.Request(1, Ana, 1, Invite(Ana, "Ana", Di, ""));                          // Di on world 2, by guid
            social.Barrier();
            social.Request(2, Di, 2, Join(1), row: true);                                   // joins from another world
            social.Barrier(firstWorld: 2);
            social.Row(1, Ana, 3);                                                          // Ana's row changed
            social.Barrier();
            social.Request(1, Ana, 1, Invite(Ana, "Ana", 0, "Bo"));                         // already grouped: 14
            social.Barrier();
            social.Request(1, Ana, 1, Invite(Ana, "Ana", Cy, ""));
            social.Barrier();
            social.Request(1, Cy, 2, Join(2));                                              // declined: 16
            social.Barrier();
            social.Request(1, Cy, 2, Join(1));                                              // no invite: 2
            social.Barrier();
            social.Request(1, Ana, 8, SetOwner(Bo));                                        // the crown to Bo
            social.Barrier();
            social.Request(1, Ana, 5, Kick(Ana, Di));                                       // not the leader: nothing
            social.Barrier();
            social.Request(1, Bo, 5, Kick(Bo, Di));                                         // kicked across worlds
            social.Barrier();
            social.Request(1, Ana, 4, Header());                                            // Ana leaves: too small
            social.Barrier();
            social.Request(1, Bo, 1, Invite(Bo, "Bo", Cy, ""), row: true);
            social.Barrier();
            social.Request(1, Cy, 2, Join(1), row: true);
            social.Barrier();
            social.Request(1, Bo, 6, Header());                                             // disbanded
            social.Barrier();
            social.Request(1, Ana, 1, new byte[] { 1, 2, 3 });                              // unreadable: dropped
            social.Barrier();
            foreach ((ulong connection, string who) in new[] { (AnaConnection, "Ana"), (BoConnection, "Bo"), (CyConnection, "Cy"), (DiConnection, "Di") })
                Golden.MatchPackets($"Packets/Groups/Social-{who}", social.Packets(connection),
                    $"The social service's packets for {who} (three characters on world 1, one on world 2): each group request case, each "
                    + "followed by the barrier invites of Ana and Di for 'Barrier-<character>-<n>' (InviteResult 9, the requester's world first) (GroupsGoldenTests).");
        }

        // ------------------------------------------------------------------------------------------------ helpers

        /// <summary>The u32 pair every request starts with ({u32 1 request, u32 0}).</summary>
        private static byte[] Header() => Wire.Write(w => { w.Write(1u); w.Write(0u); });

        private static byte[] Str(string value) => Wire.Write(w => w.Write(value));

        /// <summary>A player block {u64 guid, name block {3 × u32, first, last}, u8 kind}.</summary>
        private static void Player(GamePacketWriter w, ulong guid, string name)
        {
            w.Write(guid);
            w.Write(0u);
            w.Write(0u);
            w.Write(0u);
            w.Write(name);
            w.Write("");
            w.Write((byte)1);
        }

        /// <summary>Invite as the client sends it: {u32 1, u32 0, invite {u32, u64, u32 raid, inviter, invitee, u32}}.</summary>
        private static byte[] Invite(ulong inviter, string inviterName, ulong invitee, string inviteeName) => Wire.Write(w =>
        {
            w.Write(1u);
            w.Write(0u);
            w.Write(0u);
            w.Write(0ul);
            w.Write(0u);
            Player(w, inviter, inviterName);
            Player(w, invitee, inviteeName);
            w.Write(0u);
        });

        /// <summary>Join: {u32 1, u32 0, u32 response (1 accept, 2 decline), u32, invite}.</summary>
        private static byte[] Join(uint response) => Wire.Write(w =>
        {
            w.Write(1u);
            w.Write(0u);
            w.Write(response);
            w.Write(0u);
            w.Write(0ul);
            w.Write(0u);
        });

        /// <summary>Kick: {u32, u32, u64 kicker, u64 kicked, u8}.</summary>
        private static byte[] Kick(ulong kicker, ulong kicked) => Wire.Write(w =>
        {
            w.Write(1u);
            w.Write(0u);
            w.Write(kicker);
            w.Write(kicked);
            w.Write((byte)0);
        });

        /// <summary>SetGroupOwner: {u32 state 1, u32 reason, u64 new leader, u32}.</summary>
        private static byte[] SetOwner(ulong leader) => Wire.Write(w =>
        {
            w.Write(1u);
            w.Write(0u);
            w.Write(leader);
            w.Write(0u);
        });

        /// <summary>AcceptTeleport: {u32 1, u64 inviter, u64 own guid, bool}.</summary>
        private static byte[] AcceptTeleport(ulong inviter) => Wire.Write(w =>
        {
            w.Write(1u);
            w.Write(inviter);
            w.Write(Di);
            w.Write(true);
        });

        /// <summary>GroupsBase 0x2B with this u8 sub and body, as the client sends it.</summary>
        private static byte[] GroupsWire(byte sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.GroupsBase, new[] { sub }.Concat(body).ToArray());

        /// <summary>A member record as a zone would publish it (opaque to the service but for the location block at 24).</summary>
        private static byte[] Record(ulong guid, byte version) => Wire.Write(w =>
        {
            w.Write(guid);
            w.Write(0u);
            w.Write(0u);
            w.Write(version);
            w.Write(0u);
            w.Write(1u);
            w.Write(77u);
            w.Write(5u);
            w.Write(0u);
            w.Write(10f);
            w.Write(20f);
            w.Write(30f);
            w.Write(0u);
        });

        private const int RecordLocation = 24;

        /// <summary>
        /// A social hub on a loopback port and two world links (world 1: Ana, Bo, Cy; world 2: Di): what reaches each
        /// connection, in order (the hub runs its work on one loop and each link keeps its order).
        /// </summary>
        private sealed class SocialEnd : IDisposable
        {
            private readonly SocialHub hub;
            private readonly Dictionary<uint, InternalLink> links = new();
            private readonly BlockingCollection<(ulong Connection, byte[] Packet)> arrived = new();
            private readonly Dictionary<ulong, List<byte[]>> packets = new();
            private readonly Dictionary<ulong, ulong> connectionOf = new()
            {
                [Ana] = AnaConnection, [Bo] = BoConnection, [Cy] = CyConnection, [Di] = DiConnection,
            };
            private readonly Dictionary<string, int> barriers = new() { ["Ana"] = 0, ["Di"] = 0 };

            public SocialEnd(MemorySocialStore store)
            {
                hub = new SocialHub(store, IPAddress.Loopback, 0, TimeSpan.Zero);
                hub.Start();
                links[1] = Link(1, new CharacterPresence(AnaConnection, Ana, 30, "Ana", 1, 5, "0.695"),
                    new CharacterPresence(BoConnection, Bo, 31, "Bo", 1, 5, "0.695"), new CharacterPresence(CyConnection, Cy, 32, "Cy", 1, 5, "0.695"));
                links[2] = Link(2, new CharacterPresence(DiConnection, Di, 33, "Di", 2, 6, "0.695"));
            }

            private InternalLink Link(uint worldId, params CharacterPresence[] characters)
            {
                var tcp = new TcpClient();
                tcp.Connect(IPAddress.Loopback, hub.Port);
                var link = new InternalLink(tcp);
                link.Received += (_, m) =>
                {
                    switch (m)
                    {
                        case TunnelToExternal one:
                            arrived.Add((one.Destination.ConnectionId, one.Packet));
                            break;
                        case TunnelToExternalList many:
                            foreach (ExternalDestination d in many.Destinations)
                                arrived.Add((d.ConnectionId, many.Packet));
                            break;
                    }
                };
                link.Start();
                link.Send(new PresenceSnapshot { WorldId = worldId, Characters = characters }.ToPacket());
                return link;
            }

            /// <summary>A member's party-frame row, as its zone publishes it (GroupMemberRow).</summary>
            public void Row(uint world, ulong guid, byte version)
                => links[world].Send(new GroupMemberRow
                {
                    CharacterGuid = guid, WorldId = world, ZoneId = 5, LocationOffset = RecordLocation, Record = Record(guid, version),
                }.ToPacket());

            /// <summary>A GroupsBase request handed on, as a zone does (an invite or join right after the requester's row).</summary>
            public void Request(uint world, ulong guid, byte sub, byte[] body, bool row = false)
            {
                if (row)
                    Row(world, guid, 1);
                links[world].Send(new ClientRequestForward
                {
                    Family = GroupMessages.GroupFamily, Sub = sub, ConnectionId = connectionOf[guid], CharacterGuid = guid, Body = body,
                }.ToPacket());
            }

            public List<byte[]> Packets(ulong connection) => packets.TryGetValue(connection, out List<byte[]> list) ? list : new List<byte[]>();

            private void WaitFor(ulong connection, byte[] marker)
            {
                DateTime until = DateTime.UtcNow.AddSeconds(20);
                while (DateTime.UtcNow < until)
                    if (arrived.TryTake(out var item, 50))
                    {
                        if (!packets.TryGetValue(item.Connection, out List<byte[]> list))
                            packets[item.Connection] = list = new List<byte[]>();
                        list.Add(item.Packet);
                        if (item.Connection == connection && item.Packet.AsSpan().IndexOf(marker) >= 0)
                            return;
                    }
                throw new XunitException("no barrier answer within 20 s");
            }

            /// <summary>
            /// Ana (world 1) and Di (world 2) invite an unknown name, the requester's world first (the links are separate
            /// connections, so only the order within one link is fixed); every packet up to each answer (InviteResult 9
            /// naming "Barrier-&lt;character&gt;-&lt;n&gt;") is kept: everything the requests before them caused, on both links.
            /// </summary>
            public void Barrier(uint firstWorld = 1)
            {
                var both = new[] { (World: 1u, Guid: Ana, Name: "Ana"), (World: 2u, Guid: Di, Name: "Di") };
                foreach (var (world, guid, name) in firstWorld == 1 ? both : both.Reverse())
                {
                    string target = $"Barrier-{name}-{++barriers[name]}";
                    Request(world, guid, 1, Invite(guid, name, 0, target));
                    WaitFor(connectionOf[guid], Encoding.UTF8.GetBytes(target));
                }
            }

            public void Dispose()
            {
                foreach (InternalLink link in links.Values)
                    link.Close();
                hub.Dispose();
            }
        }
    }
}
