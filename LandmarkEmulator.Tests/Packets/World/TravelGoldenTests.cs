// TravelGoldenTests.cs: the request and send-site goldens of the travel families (TeleportBase 0xFC, u8 sub;
// LoginQueueStatus 0xE0, no sub; WarpNetwork 0x113, u32 sub; ZoneSafeTeleportRequest 0x7C, no sub), recorded on the code
// before the families got their models (rewrite Phase 4 lane L11, commit A of the per-family recipe,
// docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// What a traveller (A) and a player beside them (B) are sent, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Teleport/World-&lt;case&gt;-A.hex</c> / <c>-B.hex</c>: TeleportBase requests fed
    ///     through the receive path (sub 2 RequestLocations, 4 TeleportRequest, 6 / 7 the travel queue's Accept and
    ///     Cancel, 8 IntraZone, 9 PlayEffect, 0x0A Managed, 0x0B RandomUnderground, 0x0D NextUndergroundReply, an unknown
    ///     sub, short, over-long and empty bodies, no sub byte), with one landscape of the world (407) and another
    ///     world's id the server does not know; and the server's own TeleportBase sends (sub 1 ActivateTerminal, 3
    ///     Locations, 5 PostQueueNotify, 0x0C NextUndergroundOffer).</item>
    ///   <item><c>Golden/Packets/LoginQueueStatus/World-&lt;case&gt;.hex</c>: the travel queue's LoginQueueStatus 0xE0
    ///     (a full landscape queues the player; a freed place is offered, then taken).</item>
    ///   <item><c>Golden/Packets/WarpNetwork/World-&lt;case&gt;.hex</c>: WarpNetworkClientRequest (sub 4: the network
    ///     with two crystals on two layers, a warp too poor, a warp paid, an unknown node, an unknown type, short
    ///     bodies) and the ZoneNetwork answer (sub 2).</item>
    ///   <item><c>Golden/Packets/ZoneSafeTeleportRequest/World-&lt;case&gt;.hex</c>: the safe-point request (empty and
    ///     over-long).</item>
    /// </list>
    /// The players stand on the ground of a <see cref="TickScene"/> landscape; the landscape table and the warp crystals
    /// are set in memory and put back afterwards; the character database is the empty stand-in
    /// (<see cref="PlayerGoldenDatabase"/>).
    /// </summary>
    public sealed class TravelGoldenTests
    {
        private const ulong Me = 0x7D11_0001, Watcher = 0x7D11_0002;
        private const uint UnknownWorld = 77, Lumens = 1579;

        /// <summary>
        /// The landscape travelled to: the home continent's zone id, which a re-zone reaches without asking the terrain
        /// heights (Landscapes.TravelTo arrives there at a fixed point); the scene's players stand on another one.
        /// </summary>
        private static uint Landscape => TerrainStore.HomeContinent;

        private static byte[] Teleport(byte sub, params byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.TeleportBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] Warp(uint sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.WarpNetworkWire, BitConverter.GetBytes(sub).Concat(body).ToArray());

        private static byte[] Body(Action<GamePacketWriter> write) => Wire.Write(write);

        /// <summary>Runs <paramref name="use"/> with landscape 407 in the landscape table, and puts the table back.</summary>
        private static void WithLandscape(Action use)
        {
            var zones = (Dictionary<uint, Landscapes.Zone>)Private.Field(typeof(Landscapes), "zones");
            var before = new Dictionary<uint, Landscapes.Zone>(zones);
            zones[Landscape] = new Landscapes.Zone
            {
                Id = Landscape, Continent = Landscape, NameText = 561_406, OriginMetres = new Vector3(100f, 0f, -200f),
                Extents = new Vector3(4096f, 2048f, 4096f), NewbieZone = true,
            };
            try
            {
                use();
            }
            finally
            {
                zones.Clear();
                foreach (var pair in before)
                    zones[pair.Key] = pair.Value;
            }
        }

        /// <summary>
        /// The traveller and a player beside them on the scene's landscape (<see cref="TickScene"/>: its ground, the
        /// in-process environment server a re-zone's manifest asks), with what their arrival sent taken out.
        /// </summary>
        private static (WorldSession Me, WorldSession Watcher) Players(TickScene scene)
        {
            WorldSession me = scene.AddPlayer(Me, "Traveller", TickScene.GroundCentre);
            WorldSession watcher = scene.AddPlayer(Watcher, "Watcher", TickScene.GroundCentre + new Vector3(3f, 0f, 0f));
            FakeWorld.Drain(me);
            FakeWorld.Drain(watcher);
            return (me, watcher);
        }

        public static IEnumerable<object[]> TeleportCases => new[]
        {
            "RequestLocations", "RequestLocationsTrailing", "Travel", "TravelUnknown", "TravelOtherWorld", "TravelShort",
            "QueueAccept", "QueueCancel", "QueueShort", "IntraZone", "IntraZoneShort", "PlayEffect", "PlayEffectShort",
            "Managed", "ManagedShort", "RandomUnderground", "NextUndergroundNoOffer", "NextUndergroundOffer",
            "NextUndergroundShort", "Unknown", "NoSub", "ActivateTerminalMap", "ActivateTerminalMenu", "PostQueueNotify",
            "NextCaveOffer",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(TeleportCases))]
        public void Teleport_MatchesTheGolden(string name)
        {
            WithLandscape(() =>
            {
                using var scene = new TickScene();
                using IDisposable database = PlayerGoldenDatabase.Use();
                (WorldSession me, WorldSession watcher) = Players(scene);
                uint here = Landscapes.WorldId;
                byte[] Travel(uint w, uint z) => Body(b => { b.Write(w); b.Write(z); });
                switch (name)
                {
                    case "RequestLocations": FakeWorld.Feed(me, Teleport(2)); break;
                    case "RequestLocationsTrailing": FakeWorld.FeedUnchecked(me, Teleport(2, 1, 2, 3, 4)); break;
                    case "Travel": FakeWorld.Feed(me, Teleport(4, Travel(here, Landscape))); break;
                    case "TravelUnknown": FakeWorld.Feed(me, Teleport(4, Travel(here, 9_999))); break;
                    case "TravelOtherWorld": FakeWorld.Feed(me, Teleport(4, Travel(UnknownWorld, Landscape))); break;
                    case "TravelShort": FakeWorld.FeedUnchecked(me, Teleport(4, 1, 2, 3, 4, 5, 6, 7)); break;
                    case "QueueAccept": FakeWorld.Feed(me, Teleport(6, Travel(here, Landscape))); break;
                    case "QueueCancel": FakeWorld.Feed(me, Teleport(7, Travel(here, Landscape))); break;
                    case "QueueShort": FakeWorld.FeedUnchecked(me, Teleport(6, 0x97, 1, 0)); break;
                    case "IntraZone":
                        FakeWorld.Feed(me, Teleport(8, Body(b =>
                        {
                            b.Write(12.5f); b.Write(1010f); b.Write(-40f); b.Write(1f); b.Write(0ul); b.Write((byte)0);
                        })));
                        break;
                    case "IntraZoneShort": FakeWorld.FeedUnchecked(me, Teleport(8, Body(b => { b.Write(1f); b.Write(2f); b.Write(3f); }))); break;
                    case "PlayEffect": FakeWorld.Feed(me, Teleport(9, Body(b => { b.Write(0x55ul); b.Write(1234u); b.Write(2500u); }))); break;
                    case "PlayEffectShort": FakeWorld.FeedUnchecked(me, Teleport(9, Body(b => { b.Write(0x55ul); b.Write(1234u); }))); break;
                    case "Managed":
                        FakeWorld.Feed(me, Teleport(0x0A, Body(b =>
                        {
                            b.Write(0x6600_0000_0000_0042ul); b.Write((byte)0); b.Write(1u); b.Write(0u); b.Write(uint.MaxValue);
                            b.Write(0ul); b.Write(0ul);
                        })));
                        break;
                    case "ManagedShort": FakeWorld.FeedUnchecked(me, Teleport(0x0A, 1, 2, 3)); break;
                    case "RandomUnderground": FakeWorld.Feed(me, Teleport(0x0B)); break;
                    case "NextUndergroundNoOffer": FakeWorld.Feed(me, Teleport(0x0D, Body(b => b.Write(0x1234ul)))); break;
                    case "NextUndergroundOffer":
                    {
                        Private.Call(typeof(Outposts), "SendNextCaveOffer", me);
                        byte[] offer = FakeWorld.Drain(me).Single();
                        FakeWorld.Feed(me, Teleport(0x0D, offer[^8..]));
                        break;
                    }
                    case "NextUndergroundShort": FakeWorld.FeedUnchecked(me, Teleport(0x0D, 1, 2, 3, 4)); break;
                    case "Unknown": FakeWorld.FeedUnchecked(me, Teleport(0x0E, 9, 8, 7)); break;
                    case "NoSub": FakeWorld.FeedUnchecked(me, ZoneWire.Of(ZoneMessageOpcode.TeleportBase, Array.Empty<byte>())); break;
                    case "ActivateTerminalMap": WarpNetwork.ActivateTerminal(me.Player, 0x2B00_0000_0000_03E8ul, true); break;
                    case "ActivateTerminalMenu": WarpNetwork.ActivateTerminal(me.Player, 0x2B00_0000_0000_03E9ul, false); break;
                    case "PostQueueNotify": Private.Call(typeof(TravelQueue), "SendPostQueueNotify", me, Landscape); break;
                    case "NextCaveOffer": Private.Call(typeof(Outposts), "SendNextCaveOffer", me); break;
                    default: throw new ArgumentException(name);
                }
                Golden.MatchPackets($"Packets/Teleport/World-{name}-A", FakeWorld.Drain(me),
                    $"What the traveller is sent for TeleportBase 0xFC, case {name} (TravelGoldenTests).");
                Golden.MatchPackets($"Packets/Teleport/World-{name}-B", FakeWorld.Drain(watcher),
                    $"What a player in the same landscape is sent for that case, {name} (TravelGoldenTests).");
            });
        }

        public static IEnumerable<object[]> QueueCases => new[] { "Queued", "Offered", "Taken" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(QueueCases))]
        public void LoginQueueStatus_MatchesTheGolden(string name)
        {
            WithLandscape(() =>
            {
                using var scene = new TickScene();
                using IDisposable database = PlayerGoldenDatabase.Use();
                (WorldSession me, WorldSession watcher) = Players(scene);
                byte[] travel = Body(b => { b.Write(Landscapes.WorldId); b.Write(Landscape); });
                try
                {
                    TravelQueue.Override = TravelQueue.Full;
                    FakeWorld.Feed(me, Teleport(4, travel));
                    if (name != "Queued")
                    {
                        TravelQueue.Override = null;
                        TravelQueue.Update();
                    }
                    if (name == "Taken")
                        FakeWorld.Feed(me, Teleport(6, travel));
                }
                finally
                {
                    TravelQueue.Override = null;
                }
                Golden.MatchPackets($"Packets/LoginQueueStatus/World-{name}", FakeWorld.Drain(me),
                    $"The travel queue's packets to the waiting player (LoginQueueStatus 0xE0, TeleportBase 0xFC), case {name} (TravelGoldenTests).");
                Golden.MatchPackets($"Packets/LoginQueueStatus/World-{name}-B", FakeWorld.Drain(watcher),
                    $"What a player in the same landscape is sent meanwhile, case {name} (TravelGoldenTests).");
            });
        }

        public static IEnumerable<object[]> TypedQueueCases => new[] { "QueueAccept", "QueueCancel", "Taken" }.Select(c => new object[] { c });

        /// <summary>
        /// The travel queue's Accept / Cancel through the typed entry (<c>TravelQueue.Handle(Player, bool, uint, uint)</c>,
        /// the values the TeleportToQueuedLocation / TeleportCancelQueue models carry) sends what the request fed through
        /// the receive path sends: the same golden files as <see cref="Teleport_MatchesTheGolden"/> (QueueAccept,
        /// QueueCancel) and <see cref="LoginQueueStatus_MatchesTheGolden"/> (Taken: the offered place).
        /// </summary>
        [Theory]
        [MemberData(nameof(TypedQueueCases))]
        public void TravelQueue_TypedHandle_MatchesTheRequestGolden(string name)
        {
            WithLandscape(() =>
            {
                using var scene = new TickScene();
                using IDisposable database = PlayerGoldenDatabase.Use();
                (WorldSession me, WorldSession watcher) = Players(scene);
                uint here = Landscapes.WorldId;
                if (name == "Taken")
                {
                    byte[] travel = Body(b => { b.Write(here); b.Write(Landscape); });
                    try
                    {
                        TravelQueue.Override = TravelQueue.Full;
                        FakeWorld.Feed(me, Teleport(4, travel));
                        TravelQueue.Override = null;
                        TravelQueue.Update();
                        Assert.True(TravelQueue.Handle(me.Player, cancel: false, here, Landscape));
                    }
                    finally
                    {
                        TravelQueue.Override = null;
                    }
                    Golden.MatchPackets($"Packets/LoginQueueStatus/World-{name}", FakeWorld.Drain(me),
                        $"The travel queue's packets to the waiting player (LoginQueueStatus 0xE0, TeleportBase 0xFC), case {name} (TravelGoldenTests).");
                    Golden.MatchPackets($"Packets/LoginQueueStatus/World-{name}-B", FakeWorld.Drain(watcher),
                        $"What a player in the same landscape is sent meanwhile, case {name} (TravelGoldenTests).");
                    return;
                }
                Assert.True(TravelQueue.Handle(me.Player, cancel: name == "QueueCancel", here, Landscape));
                Golden.MatchPackets($"Packets/Teleport/World-{name}-A", FakeWorld.Drain(me),
                    $"What the traveller is sent for TeleportBase 0xFC, case {name} (TravelGoldenTests).");
                Golden.MatchPackets($"Packets/Teleport/World-{name}-B", FakeWorld.Drain(watcher),
                    $"What a player in the same landscape is sent for that case, {name} (TravelGoldenTests).");
            });
        }

        public static IEnumerable<object[]> WarpCases => new[]
        {
            "Network", "NetworkEmpty", "WarpPoor", "WarpPaid", "WarpUnknownNode", "WarpSameNode", "WarpShortTo", "OtherType",
            "Short", "Empty", "OtherSub",
        }.Select(c => new object[] { c });

        /// <summary>Two crystals of the scene's landscape, on cave tiers 1 and 2, put into the warp network in memory.</summary>
        private static void WithCrystals(Action use)
        {
            Type nodeType = Private.Nested(typeof(WarpNetwork), "Node");
            var underground = (System.Collections.IDictionary)Private.Field(typeof(WarpNetwork), "underground");
            var zoneOfNode = (System.Collections.IDictionary)Private.Field(typeof(WarpNetwork), "zoneOfNode");
            var nodes = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(nodeType))!;
            object Node(ulong id, uint biome, int layer, Vector3 at)
            {
                object node = Activator.CreateInstance(nodeType)!;
                nodeType.GetField("Id")!.SetValue(node, id);
                nodeType.GetField("Type")!.SetValue(node, 2u);
                nodeType.GetField("Biome")!.SetValue(node, biome);
                nodeType.GetField("Layer")!.SetValue(node, layer);
                nodeType.GetField("Position")!.SetValue(node, at);
                nodeType.GetField("Cell")!.SetValue(node, 0x0102_0304ul + id);
                nodeType.GetField("Piece")!.SetValue(node, at + new Vector3(0f, 1f, 0f));
                return node;
            }
            uint home = TickScene.Zone;
            nodes.Add(Node(CrystalA, 3, 1, new Vector3(120f, 640f, -80f)));
            nodes.Add(Node(CrystalB, 4, 2, new Vector3(-300f, 420f, 260f)));
            underground[home] = nodes;
            zoneOfNode[CrystalA] = home;
            zoneOfNode[CrystalB] = home;
            try
            {
                use();
            }
            finally
            {
                underground.Remove(home);
                zoneOfNode.Remove(CrystalA);
                zoneOfNode.Remove(CrystalB);
            }
        }

        private const ulong CrystalA = 0x2B00_0000_0000_03E8, CrystalB = 0x2B00_0000_0000_03E9;

        [Theory]
        [MemberData(nameof(WarpCases))]
        public void WarpNetwork_MatchesTheGolden(string name)
        {
            void Run()
            {
                using var scene = new TickScene();
                using IDisposable database = PlayerGoldenDatabase.Use();
                scene.World.Define(new ItemDefinitionManager.ItemDefinition { Id = Lumens, MaxStack = 1_000_000 });
                (WorldSession me, WorldSession watcher) = Players(scene);
                if (name == "WarpPaid")
                {
                    me.Player.GiveItem(Lumens, 10);
                    FakeWorld.Drain(me);
                }
                uint zone = TickScene.Zone, here = Landscapes.WorldId;
                byte[] Request(uint type, ulong? from, ulong? to) => Body(b =>
                {
                    b.Write(type); b.Write(zone); b.Write(here);
                    if (from is ulong f)
                        b.Write(f);
                    if (to is ulong t)
                        b.Write(t);
                });
                void Request4()
                {
                    switch (name)
                    {
                        case "Network":
                        case "NetworkEmpty": FakeWorld.Feed(me, Warp(4, Request(1, null, null))); break;
                        case "WarpPoor": FakeWorld.Feed(me, Warp(4, Request(2, CrystalA, CrystalB))); break;
                        case "WarpPaid": FakeWorld.Feed(me, Warp(4, Request(2, CrystalA, CrystalB))); break;
                        case "WarpUnknownNode": FakeWorld.Feed(me, Warp(4, Request(2, CrystalA, 0x2B00_0000_0000_0999ul))); break;
                        case "WarpSameNode": FakeWorld.Feed(me, Warp(4, Request(2, CrystalA, CrystalA))); break;
                        case "WarpShortTo": FakeWorld.FeedUnchecked(me, Warp(4, Request(2, CrystalA, null))); break;
                        case "OtherType": FakeWorld.Feed(me, Warp(4, Request(5, CrystalA, CrystalB))); break;
                        case "Short": FakeWorld.FeedUnchecked(me, Warp(4, Body(b => { b.Write(1u); b.Write(zone); }))); break;
                        case "Empty": FakeWorld.FeedUnchecked(me, Warp(4, Array.Empty<byte>())); break;
                        case "OtherSub": FakeWorld.FeedUnchecked(me, Warp(2, Request(1, null, null))); break;
                        default: throw new ArgumentException(name);
                    }
                }
                // The crystals go in after the players are in the world: their arrival would stream the crystal props,
                // which need the client's prop table the tests do not load.
                if (name == "NetworkEmpty")
                    Request4();
                else
                    WithCrystals(Request4);
                Golden.MatchPackets($"Packets/WarpNetwork/World-{name}", FakeWorld.Drain(me),
                    $"What the player is sent for WarpNetwork 0x113, case {name} (TravelGoldenTests).");
                Golden.MatchPackets($"Packets/WarpNetwork/World-{name}-B", FakeWorld.Drain(watcher),
                    $"What a player in the same landscape is sent for that case, {name} (TravelGoldenTests).");
            }
            Run();
        }

        public static IEnumerable<object[]> SafeCases => new[] { "Empty", "Trailing" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(SafeCases))]
        public void ZoneSafeTeleport_MatchesTheGolden(string name)
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            (WorldSession me, WorldSession watcher) = Players(scene);
            byte[] body = name == "Trailing" ? new byte[] { 1, 2, 3 } : Array.Empty<byte>();
            FakeWorld.FeedUnchecked(me, ZoneWire.Of(ZoneMessageOpcode.ZoneSafeTeleportRequest, body));
            Golden.MatchPackets($"Packets/ZoneSafeTeleportRequest/World-{name}", FakeWorld.Drain(me),
                $"What the player is sent for ZoneSafeTeleportRequest 0x7C, case {name} (TravelGoldenTests).");
            Golden.MatchPackets($"Packets/ZoneSafeTeleportRequest/World-{name}-B", FakeWorld.Drain(watcher),
                $"What a player in the same landscape is sent for that case, {name} (TravelGoldenTests).");
        }
    }
}
