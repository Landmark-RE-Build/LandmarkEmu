// IgnoreGoldenTests.cs: the send-site and request goldens of the Ignore family (IgnoreBase 0x72 S→C and its request,
// Command 0x1E sub 0x20 C→S), the second pilot family of the packet models (rewrite step W0.7, commit A: recorded on
// the code before the family got its models; docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The Ignore family end to end, in both processes that run it, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Ignore/World-List.hex</c>: the world's list on entry (Game/Social/Ignores.Enter, the
    ///     in-process social service) from an empty character database (the stand-in has no rows, so the list is
    ///     empty; the entries are pinned by the social service's goldens, which write the same layout).</item>
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what the requesting player is sent for an IgnoreRequest (Command
    ///     0x1E sub 0x20 {u64 guid, name block {3 × u32, str first, str last}, u8 ignore / stop}) fed through the receive
    ///     path, for each way the world resolves the target without a database row (no name, a name, a two-part name, a
    ///     guid, stop ignoring) and for an over-long body; a short and an empty body are dropped (nothing sent).</item>
    ///   <item><c>Social-Session.hex</c>: the social service (SocialHub on a loopback port with an in-memory store, the
    ///     path of a world that runs the service remotely): the entry burst with the list (two entries, one without a
    ///     name), then every request outcome: added by name and by guid, a two-part name, already listed, yourself,
    ///     unknown, a deleted character, stop ignoring (listed and not), an unreadable and an over-long body. A request
    ///     for an unknown name follows each case as a barrier, so the stream is the same on every run.</item>
    ///   <item><c>Social-Full.hex</c>: a full list (100 entries) on entry, then one more request refused.</item>
    /// </list>
    /// </summary>
    public sealed class IgnoreGoldenTests
    {
        private const ulong Me = 0x7D30_0001, Marian = 0x7D30_0002, Robin = 0x7D30_0003, TwoParts = 0x7D30_0004,
            Gone = 0x7D30_0005, Listed = 0x7D30_0006, Ghost = 0x7D30_0099;
        private const ulong MyConnection = 0x7D3C_0001;

        // ------------------------------------------------------------------------------------------------ the world

        [Fact]
        public void World_ListOnEntry_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Me, "Ignorer");
            Ignores.Enter(player.Player);
            Golden.MatchPackets("Packets/Ignore/World-List", FakeWorld.Drain(player),
                "IgnoreBase 0x72 sub 1 List from the world on entry, empty database (IgnoreGoldenTests).");
        }

        public static IEnumerable<object[]> WorldRequests
            => new[] { "NoName", "ByName", "TwoParts", "ByGuid", "Stop", "Trailing", "Short", "Empty" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(WorldRequests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Me, "Ignorer");
            byte[] body = name switch
            {
                "NoName" => Request(0, "", "", true),
                "ByName" => Request(0, "Nobody", "", true),
                "TwoParts" => Request(0, "  Two ", " Parts  ", true),
                "ByGuid" => Request(Ghost, "Ghost", "", true),
                "Stop" => Request(0, "Nobody", "", false),
                "Trailing" => Request(0, "Nobody", "", true).Concat(new byte[] { 1, 2, 3, 4, 5 }).ToArray(),
                "Short" => BitConverter.GetBytes(Ghost),
                "Empty" => Array.Empty<byte>(),
                _ => throw new ArgumentException(name),
            };
            byte[] wire = CommandWire(body);
            if (name is "Short" or "Empty")
                FakeWorld.FeedUnchecked(player, wire);
            else
                FakeWorld.Feed(player, wire);
            Golden.MatchPackets($"Packets/Ignore/World-Request-{name}", FakeWorld.Drain(player),
                $"What the player is sent for IgnoreRequest (Command 0x1E sub 0x20), case {name}, empty database (IgnoreGoldenTests).");
        }

        /// <summary>
        /// The request reaches the social service as the dispatcher read it (rewrite step W0.7): the requesting player,
        /// the typed values, and the bytes the client sent after the sub (<see cref="ZoneMessage.Source"/>, what a remote
        /// service is handed), also for an over-long body. A body the model cannot read never reaches it.
        /// </summary>
        [Fact]
        public void World_Request_ReachesTheSocialService_AsTheClientSentIt()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Me, "Ignorer");
            ISocialService before = SocialServices.ServiceForTests;
            var service = DispatchProxy.Create<ISocialService, RecordingSocialService>();
            SocialServices.ServiceForTests = service;
            try
            {
                byte[] plain = Request(Ghost, " Gh", "ost ", false), longer = Request(0, "Two", "Parts", true).Concat(new byte[] { 7, 7 }).ToArray();
                FakeWorld.Feed(player, CommandWire(plain));
                FakeWorld.Feed(player, CommandWire(longer));
                FakeWorld.FeedUnchecked(player, CommandWire(new byte[] { 1, 2, 3 }));
                List<(Player Player, CommandIgnoreRequest Request)> seen = ((RecordingSocialService)(object)service).Ignored;
                Assert.Equal(2, seen.Count);
                Assert.Same(player.Player, seen[0].Player);
                Assert.Equal((Ghost, " Gh", "ost ", (byte)0), (seen[0].Request.Guid, seen[0].Request.Name.First, seen[0].Request.Name.Last, seen[0].Request.Ignore));
                Assert.Equal(plain, seen[0].Request.Source.ToArray());
                Assert.Equal((0ul, "Two", "Parts", (byte)1), (seen[1].Request.Guid, seen[1].Request.Name.First, seen[1].Request.Name.Last, seen[1].Request.Ignore));
                Assert.Equal(new byte[] { 7, 7 }, seen[1].Request.Tail);
                Assert.Equal(longer, seen[1].Request.Source.ToArray());
            }
            finally
            {
                SocialServices.ServiceForTests = before;
            }
        }

        /// <summary>A social service that only writes down the ignore requests it is handed.</summary>
        public class RecordingSocialService : DispatchProxy
        {
            public List<(Player Player, CommandIgnoreRequest Request)> Ignored { get; } = new();

            protected override object Invoke(MethodInfo targetMethod, object[] args)
            {
                if (targetMethod.Name == nameof(ISocialService.Ignore))
                    Ignored.Add(((Player)args[0], (CommandIgnoreRequest)args[1]));
                Type r = targetMethod.ReturnType;
                return r == typeof(void) ? null : r.IsValueType ? Activator.CreateInstance(r) : null;
            }
        }

        // ------------------------------------------------------------------------------------------------ the social service

        [Fact]
        public void SocialService_Session_MatchesTheGolden()
        {
            var store = new MemorySocialStore();
            store.UpsertCharacter(Marian, 20, "Marian");
            store.UpsertCharacter(Robin, 21, "Robin");
            store.UpsertCharacter(TwoParts, 22, "Two Parts");
            store.UpsertCharacter(Gone, 23, "Gone", deleted: true);
            store.UpsertCharacter(Listed, 24, "Listed");
            store.AddIgnore(Me, Listed, "Listed");
            store.AddIgnore(Me, Ghost, null);
            using var social = new SocialEnd(store, Me, "Ignorer");
            var packets = new List<byte[]>();
            packets.AddRange(social.Barrier());                                     // the entry burst
            foreach (byte[] body in new[]
            {
                Request(0, "Marian", "", true),                                     // added by name
                Request(0, "marian", "", true),                                     // already listed: no answer
                Request(Robin, "", "", true),                                       // added by guid
                Request(0, " Two ", " Parts ", true),                               // a two-part name
                Request(0, "Ignorer", "", true),                                    // yourself
                Request(0, "Nobody", "", true),                                     // unknown
                Request(Gone, "Gone", "", true),                                    // a deleted character
                Request(0, "Listed", "", false),                                    // stop ignoring
                Request(0, "Listed", "", false),                                    // not listed any more: no answer
                Request(0, "Robin", "", false).Concat(new byte[] { 9, 9, 9 }).ToArray(),   // over-long: read as before
                new byte[] { 1, 2, 3 },                                             // unreadable: dropped
            })
            {
                social.Ignore(body);
                packets.AddRange(social.Barrier());
            }
            Golden.MatchPackets("Packets/Ignore/Social-Session", packets,
                "The social service's packets for one character: the entry burst, then each IgnoreRequest outcome, each followed by "
                + "the barrier line 'There is no player named Barrier-<n>.' (IgnoreGoldenTests).");
        }

        [Fact]
        public void SocialService_FullList_MatchesTheGolden()
        {
            var store = new MemorySocialStore();
            store.UpsertCharacter(Marian, 20, "Marian");
            for (ulong i = 0; i < 100; i++)
                store.AddIgnore(Me, 0x7D31_0000 + i, $"Ignored{i:D3}");
            using var social = new SocialEnd(store, Me, "Ignorer");
            var packets = new List<byte[]>();
            packets.AddRange(social.Barrier());
            social.Ignore(Request(0, "Marian", "", true));
            packets.AddRange(social.Barrier());
            Golden.MatchPackets("Packets/Ignore/Social-Full", packets,
                "The social service: a full ignore list (100) on entry, then a refused request, each followed by a barrier line (IgnoreGoldenTests).");
        }

        // ------------------------------------------------------------------------------------------------ helpers

        /// <summary>IgnoreRequest's body as the client writes it (after the Command sub).</summary>
        private static byte[] Request(ulong guid, string first, string last, bool ignore) => Wire.Write(w =>
        {
            w.Write(guid);
            w.Write(0u);
            w.Write(0u);
            w.Write(0u);
            w.Write(first);
            w.Write(last);
            w.Write((byte)(ignore ? 1 : 0));
        });

        /// <summary>Command 0x1E sub 0x20 with this body, as the client sends it.</summary>
        private static byte[] CommandWire(byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.CommandBase, new byte[] { 0x20, 0x00 }.Concat(body).ToArray());

        /// <summary>
        /// A social hub on a loopback port and one world link with one character on it: what reaches the character's
        /// connection, in order (the hub runs its work on one loop, and the link keeps the order).
        /// </summary>
        private sealed class SocialEnd : IDisposable
        {
            private readonly SocialHub hub;
            private readonly InternalLink link;
            private readonly BlockingCollection<byte[]> client = new();
            private readonly ulong guid;
            private int barriers;

            public SocialEnd(MemorySocialStore store, ulong guid, string name)
            {
                this.guid = guid;
                hub = new SocialHub(store, IPAddress.Loopback, 0, TimeSpan.Zero);
                hub.Start();
                var tcp = new TcpClient();
                tcp.Connect(IPAddress.Loopback, hub.Port);
                link = new InternalLink(tcp);
                link.Received += (_, m) =>
                {
                    switch (m)
                    {
                        case TunnelToExternal one when one.Destination.ConnectionId == MyConnection:
                            client.Add(one.Packet);
                            break;
                        case TunnelToExternalList many when many.Destinations.Any(d => d.ConnectionId == MyConnection):
                            client.Add(many.Packet);
                            break;
                    }
                };
                link.Start();
                link.Send(new PresenceSnapshot { WorldId = 1, Characters = new[] { new CharacterPresence(MyConnection, guid, 10, name, 1, 5, "0.695") } }.ToPacket());
            }

            /// <summary>Hands an IgnoreRequest body on, as a world does (ClientRequestForward).</summary>
            public void Ignore(byte[] body)
                => link.Send(new ClientRequestForward { Sub = SocialMessages.IgnoreRequest, ConnectionId = MyConnection, CharacterGuid = guid, Body = body }.ToPacket());

            /// <summary>
            /// Sends a request for an unknown name and returns every packet the connection got up to and including its
            /// answer ("There is no player named Barrier-&lt;n&gt;."): everything the requests before it caused.
            /// </summary>
            public List<byte[]> Barrier()
            {
                string name = $"Barrier-{++barriers}";
                byte[] marker = Encoding.UTF8.GetBytes($"There is no player named {name}.");
                Ignore(Request(0, name, "", true));
                var got = new List<byte[]>();
                DateTime until = DateTime.UtcNow.AddSeconds(20);
                while (DateTime.UtcNow < until)
                    if (client.TryTake(out byte[] packet, 50))
                    {
                        got.Add(packet);
                        if (packet.AsSpan().IndexOf(marker) >= 0)
                            return got;
                    }
                throw new XunitException($"no answer to {name} within 20 s");
            }

            public void Dispose()
            {
                link.Close();
                hub.Dispose();
            }
        }
    }
}
