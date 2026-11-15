// FriendGoldenTests.cs: the send-site goldens of the Friend family (FriendBase 0x4D S→C) and of the friend request
// popup it goes with (CommandPacketConfirmFriendRequest, Command 0x1E sub 0x13 S→C), recorded on the code before the
// family got its packet models (rewrite Phase 4, lane L1a, commit A of the per-family recipe: docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The Friend family end to end, in both processes that send it, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Friend/World-List.hex</c>: the world's list on entry (Game/Social/Friends.Enter, the
    ///     in-process social service) from the empty character database (the stand-in has no rows, so the list is empty
    ///     and nobody gets an online note; the entries are pinned by the social service's goldens, same layout).</item>
    ///   <item><c>World-Add-&lt;case&gt;.hex</c>: what the asker is sent for an AddFriendRequest (Command 0x1E sub 0x10)
    ///     fed through the receive path: by name and by guid, both unknown in the empty database (FriendMessage 0x0C).</item>
    ///   <item><c>World-Confirm.hex</c>: the world's CommandPacketConfirmFriendRequest (Command 0x1E sub 0x13), the
    ///     "Friend Invite" popup, for an asker with a name and one without.</item>
    ///   <item><c>World-Positions-&lt;case&gt;.hex</c>: the answer to the friends-on-the-map request (Command 0x1E sub
    ///     0x18, FriendUpdatePositions 0x4D sub 5): no friend online, and two friends (one on the requester's landscape,
    ///     one on another, sent hidden), through a stand-in for the zone's friend-of cache.</item>
    ///   <item><c>Social-&lt;character&gt;.hex</c>: the social service (SocialHub on a loopback port with an in-memory
    ///     store) for three characters on one world, one file per character: the entry burst with the lists, an online
    ///     note, every AddFriendRequest outcome (unknown by name and by guid, yourself, already listed, offline, asked,
    ///     asked again, accepted, declined), a removal by name, one of nobody listed, an unreadable body and an offline
    ///     note. A request for an unknown name follows each case as a barrier, so the streams are the same on every run.</item>
    /// </list>
    /// </summary>
    public sealed class FriendGoldenTests
    {
        private const ulong Robin = 0x7D40_0001, Marian = 0x7D40_0002, Late = 0x7D40_0003, Listed = 0x7D40_0004,
            Away = 0x7D40_0005, Ghost = 0x7D40_0099;
        private const ulong RobinConnection = 0x7D4C_0001, MarianConnection = 0x7D4C_0002, LateConnection = 0x7D4C_0003;

        // ------------------------------------------------------------------------------------------------ the world

        [Fact]
        public void World_ListOnEntry_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Robin, "Robin");
            Friends.Enter(player.Player);
            Golden.MatchPackets("Packets/Friend/World-List", FakeWorld.Drain(player),
                "FriendBase 0x4D sub 1 List from the world on entry, empty database (FriendGoldenTests).");
        }

        public static IEnumerable<object[]> WorldAdds => new[] { "ByName", "ByGuid" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(WorldAdds))]
        public void World_Add_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Robin, "Robin");
            byte[] body = name == "ByName" ? AddRequest(" Nobody ", 0) : AddRequest("", Ghost);
            FakeWorld.Feed(player, CommandWire(0x10, body));
            Golden.MatchPackets($"Packets/Friend/World-Add-{name}", FakeWorld.Drain(player),
                $"What the asker is sent for AddFriendRequest (Command 0x1E sub 0x10), case {name}, empty database (FriendGoldenTests).");
        }

        [Fact]
        public void World_ConfirmRequest_MatchesTheGolden()
        {
            Golden.MatchPackets("Packets/Friend/World-Confirm", new[] { Social.Confirm(Robin, "Robin"), Social.Confirm(Marian, null) },
                "The world's Command 0x1E sub 0x13 ConfirmFriendRequest (the Friend Invite popup): a named asker, then one without a name (FriendGoldenTests).");
        }

        public static IEnumerable<object[]> WorldPositions => new[] { "None", "Two" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(WorldPositions))]
        public void World_Positions_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Robin, "Robin");
            WorldSession near = world.Session(Marian, "Marian"), far = world.Session(Late, "Late"), stranger = world.Session(Away, "Away");
            player.CharacterForTests.ZoneId = 5;
            near.CharacterForTests.ZoneId = 5;
            far.CharacterForTests.ZoneId = 6;
            stranger.CharacterForTests.ZoneId = 5;
            near.LastPositionForTests = new System.Numerics.Vector3(10.5f, -2.25f, 300f);
            far.LastPositionForTests = new System.Numerics.Vector3(1f, 2f, 3f);
            foreach (WorldSession s in new[] { player, near, far, stranger })
                PlayerManager.PlayersForTests.Add(s.Player);
            PropertyInfo cache = typeof(SocialServices).GetProperty(nameof(SocialServices.FriendCache))!;
            object before = cache.GetValue(null);
            var friendOf = DispatchProxy.Create<IFriendOfCache, FriendOfStandIn>();
            ((FriendOfStandIn)(object)friendOf).Lists = name == "Two"
                ? new Dictionary<ulong, ulong[]> { [Marian] = new[] { Robin }, [Late] = new[] { Robin, Away } }
                : new Dictionary<ulong, ulong[]>();
            cache.GetSetMethod(true)!.Invoke(null, new object[] { friendOf });
            try
            {
                FakeWorld.Feed(player, CommandWire(0x18, Array.Empty<byte>()));
            }
            finally
            {
                cache.GetSetMethod(true)!.Invoke(null, new[] { before });
            }
            Golden.MatchPackets($"Packets/Friend/World-Positions-{name}", FakeWorld.Drain(player),
                $"FriendBase 0x4D sub 5 UpdatePositions for the request Command 0x1E sub 0x18, case {name} (FriendGoldenTests).");
        }

        /// <summary>The zone's friend-of cache with fixed lists (who lists each character).</summary>
        public class FriendOfStandIn : DispatchProxy
        {
            public Dictionary<ulong, ulong[]> Lists { get; set; } = new();

            protected override object Invoke(MethodInfo targetMethod, object[] args)
                => Lists.TryGetValue((ulong)args[0], out ulong[] list) ? list : Array.Empty<ulong>();
        }

        // ------------------------------------------------------------------------------------------------ the social service

        [Fact]
        public void SocialService_Session_MatchesTheGolden()
        {
            var store = new MemorySocialStore();
            store.UpsertCharacter(Robin, 20, "Robin");
            store.UpsertCharacter(Marian, 21, "Marian");
            store.UpsertCharacter(Late, 22, "Late");
            store.UpsertCharacter(Listed, 23, "Listed");
            store.UpsertCharacter(Away, 24, "Away");
            store.UpsertCharacter(Ghost, 25, "Ghost", deleted: true);
            store.AddFriend(Robin, Listed);
            store.AddFriend(Robin, Late);
            store.AddFriend(Marian, Robin);
            using var social = new SocialEnd(store);
            social.Barrier();                                                               // the entry burst
            social.Enter(new CharacterPresence(LateConnection, Late, 22, "Late", 1, 5, "0.695"));
            social.Barrier();                                                               // Robin: Late online
            foreach (byte[] body in new[]
            {
                AddRequest("Nobody", 0),                                                    // unknown by name
                AddRequest("", Ghost),                                                      // a deleted character by guid
                AddRequest("Robin", 0),                                                     // yourself
                AddRequest("listed", 0),                                                    // already listed
                AddRequest("Away", 0),                                                      // offline: timed out at once
                AddRequest("Marian", 0),                                                    // asked: Marian's popup
                AddRequest("Marian", 0),                                                    // asked again: no spam
            })
            {
                social.Forward(RobinConnection, Robin, SocialMessages.AddFriendRequest, body);
                social.Barrier();
            }
            social.Forward(MarianConnection, Marian, SocialMessages.ConfirmFriendResponse, Response(Robin, true, "Robin"));
            social.Barrier();                                                               // accepted
            social.Forward(RobinConnection, Robin, SocialMessages.RemoveFriendRequest, FriendRemoveRequest.Write("Listed", 0));
            social.Barrier();                                                               // removed by name
            social.Forward(RobinConnection, Robin, SocialMessages.RemoveFriendRequest, FriendRemoveRequest.Write("Nobody", 0));
            social.Barrier();                                                               // nobody listed: nothing
            social.Forward(LateConnection, Late, SocialMessages.AddFriendRequest, AddRequest("Away", 0));
            social.Barrier();
            social.Forward(RobinConnection, Robin, SocialMessages.AddFriendRequest, AddRequest("", Away));
            social.Barrier();                                                               // by guid, offline
            social.Forward(LateConnection, Late, SocialMessages.AddFriendRequest, AddRequest("Marian", 0));
            social.Barrier();
            social.Forward(MarianConnection, Marian, SocialMessages.ConfirmFriendResponse, Response(Late, false, "Late"));
            social.Barrier();                                                               // declined
            social.Forward(RobinConnection, Robin, SocialMessages.AddFriendRequest, new byte[] { 1, 2 });
            social.Barrier();                                                               // unreadable: dropped
            social.Leave(LateConnection, Late);
            social.WaitFor(RobinConnection, p => p.Length >= 3 && p[0] == 0x4D && p[1] == 0 && p[2] == 3);
            social.Barrier();                                                               // Robin: Late offline
            foreach ((ulong connection, string who) in new[] { (RobinConnection, "Robin"), (MarianConnection, "Marian"), (LateConnection, "Late") })
                Golden.MatchPackets($"Packets/Friend/Social-{who}", social.Packets(connection),
                    $"The social service's packets for {who} (one of three characters on one world): the entry burst, then each friend "
                    + "request case, each followed by Robin's barrier line, FriendMessage 0x0C for 'Barrier-<n>' (FriendGoldenTests).");
        }

        // ------------------------------------------------------------------------------------------------ helpers

        /// <summary>The builders whose return type the family's move changes, called through one place.</summary>
        private static class Social
        {
            /// <summary>The world's ConfirmFriendRequest as a whole wire packet.</summary>
            public static byte[] Confirm(ulong asker, string name) => LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(Friends.ConfirmRequest(asker, name));
        }

        /// <summary>AddFriendRequest's body as the client writes it (after the Command sub): {string name, u64 guid}.</summary>
        private static byte[] AddRequest(string name, ulong guid) => Wire.Write(w =>
        {
            w.Write(name);
            w.Write(guid);
        });

        /// <summary>ConfirmFriendResponse's body: {u64 asker, u32 accept, name block of the asker}.</summary>
        private static byte[] Response(ulong asker, bool accept, string name)
            => new InternalWriter().U64(asker).U32(accept ? 1u : 0u).U32(0).U32(0).U32(0).Str(name).Str("").ToArray();

        /// <summary>Command 0x1E with this sub and body, as the client sends it.</summary>
        private static byte[] CommandWire(ushort sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.CommandBase, BitConverter.GetBytes(sub).Concat(body).ToArray());

        /// <summary>
        /// A social hub on a loopback port and one world link with Robin and Marian on it (Late enters later): what reaches
        /// each connection, in order (the hub runs its work on one loop, and the link keeps the order across connections).
        /// </summary>
        private sealed class SocialEnd : IDisposable
        {
            private readonly SocialHub hub;
            private readonly InternalLink link;
            private readonly BlockingCollection<(ulong Connection, byte[] Packet)> arrived = new();
            private readonly Dictionary<ulong, List<byte[]>> packets = new();
            private int barriers;

            public SocialEnd(MemorySocialStore store)
            {
                hub = new SocialHub(store, IPAddress.Loopback, 0, TimeSpan.Zero);
                hub.Start();
                var tcp = new TcpClient();
                tcp.Connect(IPAddress.Loopback, hub.Port);
                link = new InternalLink(tcp);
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
                link.Send(new PresenceSnapshot
                {
                    WorldId = 1,
                    Characters = new[]
                    {
                        new CharacterPresence(RobinConnection, Robin, 20, "Robin", 1, 5, "0.695"),
                        new CharacterPresence(MarianConnection, Marian, 21, "Marian", 1, 5, "0.695"),
                    },
                }.ToPacket());
            }

            public void Enter(CharacterPresence character) => link.Send(new CharacterEnteredWorld { Character = character }.ToPacket());

            public void Leave(ulong connection, ulong guid)
                => link.Send(new CharacterLeftWorld { ConnectionId = connection, CharacterGuid = guid, Reason = CloseReason.Logout }.ToPacket());

            /// <summary>Hands a client request on, as a world does (ClientRequestForward).</summary>
            public void Forward(ulong connection, ulong guid, uint sub, byte[] body)
                => link.Send(new ClientRequestForward { Sub = sub, ConnectionId = connection, CharacterGuid = guid, Body = body }.ToPacket());

            /// <summary>The packets each connection got, in order (barriers included).</summary>
            public List<byte[]> Packets(ulong connection) => packets.TryGetValue(connection, out List<byte[]> list) ? list : new List<byte[]>();

            private void Take((ulong Connection, byte[] Packet) item)
            {
                if (!packets.TryGetValue(item.Connection, out List<byte[]> list))
                    packets[item.Connection] = list = new List<byte[]>();
                list.Add(item.Packet);
            }

            /// <summary>Waits (20 s) for a packet to <paramref name="connection"/> that matches, keeping everything before it.</summary>
            public void WaitFor(ulong connection, Func<byte[], bool> match)
            {
                DateTime until = DateTime.UtcNow.AddSeconds(20);
                while (DateTime.UtcNow < until)
                    if (arrived.TryTake(out var item, 50))
                    {
                        Take(item);
                        if (item.Connection == connection && match(item.Packet))
                            return;
                    }
                throw new XunitException("the awaited packet did not arrive within 20 s");
            }

            /// <summary>
            /// Robin asks for an unknown name and every packet up to its answer (FriendMessage 0x0C naming "Barrier-&lt;n&gt;")
            /// is kept: everything the requests before it caused, for every connection on the link.
            /// </summary>
            public void Barrier()
            {
                string name = $"Barrier-{++barriers}";
                byte[] marker = Encoding.UTF8.GetBytes(name);
                Forward(RobinConnection, Robin, SocialMessages.AddFriendRequest, AddRequest(name, 0));
                WaitFor(RobinConnection, p => p.AsSpan().IndexOf(marker) >= 0);
            }

            public void Dispose()
            {
                link.Close();
                hub.Dispose();
            }
        }
    }
}
