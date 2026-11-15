// ChestGoldenTests.cs: the send-site and request goldens of ChestBase 0xFF (u32 sub), recorded on the code before the
// family got its models (Phase 4 lane L3, commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// ChestBase 0xFF (u32 sub) of Game/Fixtures/Chests, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Chest/World-EnableWindow.hex</c>: a click on a chest (Chests.Interact): EnableWindow (1)
    ///     {u64 chest};</item>
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what the sender is sent for a client packet fed through the receive
    ///     path: InventoryListRequest (3) {u64 chest} for the owner's chest with two items and with none, a stranger off any
    ///     build site (refused), a chest that is not placed, an over-long body; a seven-byte body, StopObservingChest (2)
    ///     and an unknown sub (9) send nothing;</item>
    ///   <item><c>World-Watchers.hex</c>: ItemAdd (5) and ItemDelete (6) to the player looking into the chest, then
    ///     nothing once StopObservingChest (2) arrived.</item>
    /// </list>
    /// </summary>
    public sealed class ChestGoldenTests
    {
        private const ulong Owner = 0x7D50_0001, Stranger = 0x7D50_0002;
        private const ulong Chest = 0x7D5F_0001, EmptyChest = 0x7D5F_0002, Missing = 0x7D5F_0099;
        private const uint ChestProp = 0x7D51;

        /// <summary>A placed chest of <see cref="ChestProp"/> (20 slots) and the stand-in chest table; undone on Dispose.</summary>
        private sealed class ChestScene : IDisposable
        {
            private readonly Dictionary<uint, uint> previousChests = Chests.ChestPropsForTests;
            private readonly List<Props.PlacedProp> placed = new();
            public TickScene Scene { get; } = new();

            public ChestScene()
            {
                Chests.ChestPropsForTests = new Dictionary<uint, uint> { [ChestProp] = 20 };
            }

            public void Place(ulong guid, ulong owner)
                => placed.Add(PlacedProps.PlaceOwned(guid, ChestProp, owner, TickScene.GroundCentre + new Vector3(3f, 0f, 3f)));

            public void Dispose()
            {
                PlacedProps.Remove(placed);
                Chests.ChestPropsForTests = previousChests;
                Scene.Dispose();
            }
        }

        private static ChestItemModel Item(ulong chest, ulong id, uint definition, uint count, uint slot)
            => new() { Id = id, ChestGuid = chest, ItemDefinitionId = definition, Count = count, Slot = slot, Wear = 0.5f };

        private static void Store(ChestItemModel item)
            => ((List<ChestItemModel>)Private.Call(typeof(Chests), "Of", item.ChestGuid)).Add(item);

        private static byte[] Wire(uint sub, byte[] body) => ZoneWire.Of(ZoneMessageOpcode.ChestBase, BitConverter.GetBytes(sub).Concat(body).ToArray());

        [Fact]
        public void World_EnableWindow_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Owner, "Owner");
            Chests.Interact(player.Player, Chest);
            Golden.MatchPackets("Packets/Chest/World-EnableWindow", FakeWorld.Drain(player),
                "ChestBase 0xFF sub 1 EnableWindow on a click (ChestGoldenTests).");
        }

        public static IEnumerable<object[]> Requests
            => new[] { "List", "ListEmpty", "ListStranger", "ListMissing", "ListTrailing", "ListShort", "StopObserving", "UnknownSub" }
                .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var chests = new ChestScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession owner = chests.Scene.AddPlayer(Owner, "Owner", TickScene.GroundCentre);
            WorldSession stranger = chests.Scene.AddPlayer(Stranger, "Stranger", TickScene.GroundCentre + new Vector3(1f, 0f, 1f));
            chests.Place(Chest, Owner);
            chests.Place(EmptyChest, Owner);
            Store(Item(Chest, 0x7D5E_0001, 1, 3, 0));
            Store(Item(Chest, 0x7D5E_0002, 2, 1, 4));
            FakeWorld.Drain(owner);
            FakeWorld.Drain(stranger);
            WorldSession from = name == "ListStranger" ? stranger : owner;
            (uint sub, byte[] body) = name switch
            {
                "List" or "ListStranger" => (3u, BitConverter.GetBytes(Chest)),
                "ListEmpty" => (3u, BitConverter.GetBytes(EmptyChest)),
                "ListMissing" => (3u, BitConverter.GetBytes(Missing)),
                "ListTrailing" => (3u, BitConverter.GetBytes(Chest).Concat(new byte[] { 1, 2, 3 }).ToArray()),
                "ListShort" => (3u, BitConverter.GetBytes(Chest).Take(7).ToArray()),
                "StopObserving" => (2u, BitConverter.GetBytes(Chest)),
                "UnknownSub" => (9u, BitConverter.GetBytes(Chest)),
                _ => throw new ArgumentException(name),
            };
            FakeWorld.Feed(from, Wire(sub, body));
            Golden.MatchPackets($"Packets/Chest/World-Request-{name}", FakeWorld.Drain(from),
                $"What the sender is sent for ChestBase 0xFF sub {sub}, case {name} (ChestGoldenTests).");
        }

        [Fact]
        public void World_Watchers_MatchesTheGolden()
        {
            using var chests = new ChestScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession owner = chests.Scene.AddPlayer(Owner, "Owner", TickScene.GroundCentre);
            chests.Place(Chest, Owner);
            FakeWorld.Feed(owner, Wire(3, BitConverter.GetBytes(Chest)));
            FakeWorld.Drain(owner);
            Private.Call(typeof(Chests), "BroadcastAdd", Chest, Item(Chest, 0x7D5E_0003, 3, 7, 2));
            Private.Call(typeof(Chests), "BroadcastDelete", Chest, 0x7D5E_0003ul);
            FakeWorld.Feed(owner, Wire(2, Array.Empty<byte>()));
            Private.Call(typeof(Chests), "BroadcastAdd", Chest, Item(Chest, 0x7D5E_0004, 3, 1, 3));
            Golden.MatchPackets("Packets/Chest/World-Watchers", FakeWorld.Drain(owner),
                "ChestBase 0xFF sub 5 ItemAdd and sub 6 ItemDelete to the chest's watcher, none after StopObservingChest (ChestGoldenTests).");
        }

        /// <summary>
        /// A sub without a model (the client sends none) goes to the family's fallback, ChestHandler.Other (which logs it
        /// at debug level, as the retired legacy ChestRequest handler did), and nothing is sent.
        /// </summary>
        [Fact]
        public void AnUnknownSub_GoesToTheFamilysFallback()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession owner = world.Session(Owner, "Owner");
            byte[] wire = Wire(7, new byte[8]);
            Assert.Equal(ZoneDispatchOutcome.Fallback, ZoneMessageManager.Instance.Dispatcher.Decode(owner, wire, Direction.ToServer).Outcome);
            FakeWorld.Feed(owner, wire);
            Assert.Empty(FakeWorld.Drain(owner));
        }
    }
}
