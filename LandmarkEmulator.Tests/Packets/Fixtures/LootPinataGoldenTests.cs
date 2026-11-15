// LootPinataGoldenTests.cs: the send-site and request goldens of LootPinataBase 0xFB (u8 sub), recorded on the code
// before the family got its models (Phase 4 lane L3, commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// LootPinataBase 0xFB (u8 sub) of Game/Npc/LootPinatas, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/LootPinata/World-Spawn.hex</c>: SpawnLoot (1) of a harvest chunk (kind 3 and its three
    ///     extra numbers), of a loot bag (LootPinatas.SpawnBag) and nothing for an empty bag, to the owner; then the
    ///     cleanup RemoveLoot (2) of the chunk;</item>
    ///   <item><c>World-Ownerless.hex</c>: an ownerless bag (LootPinatas.SpawnOwnerless) to two viewers, both viewers'
    ///     packets in turn (one random throw for all);</item>
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what each player is sent for client packets fed through the
    ///     receive path: PickupLoot (5) {u32 id, u64 player} by the bag's owner (its item given and the loot toast, a
    ///     LootNotification of Inventory 0x2D), by another player, of an unknown id, an over-long and a short body;
    ///     RequestClaimOwnerlessLoot (7) {u32 id, u64 0} won by a viewer in range, then a second claim, a claim from out of
    ///     range, and the winner's pickup (the other viewer's copy removed); an unknown sub (9).</item>
    /// </list>
    /// </summary>
    public sealed class LootPinataGoldenTests
    {
        private const ulong Owner = 0x7D60_0001, Other = 0x7D60_0002, Far = 0x7D60_0003;
        private const uint Ore = 0x7D61;

        private static byte[] Wire(byte sub, byte[] body) => ZoneWire.Of(ZoneMessageOpcode.LootPinataBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] Pickup(uint id, ulong player) => BitConverter.GetBytes(id).Concat(BitConverter.GetBytes(player)).ToArray();

        [Fact]
        public void World_Spawn_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession owner = world.Session(Owner, "Owner");
            LootPinatas.Spawn(owner.Player, new Vector3(10f, 20f, 30f), LootPinatas.DefaultChunk, kind: 3, a: 4, b: 5, c: 6, item: Ore, count: 2);
            LootPinatas.SpawnBag(owner.Player, new Vector3(11f, 21f, 31f), new[] { (Ore, 3u) });
            LootPinatas.SpawnBag(owner.Player, new Vector3(12f, 22f, 32f), Array.Empty<(uint, uint)>());
            Private.Call(typeof(LootPinatas), "RemoveIfLeft", 1u);
            Golden.MatchPackets("Packets/LootPinata/World-Spawn", FakeWorld.Drain(owner),
                "LootPinataBase 0xFB sub 1 SpawnLoot (a chunk, a bag), sub 2 RemoveLoot of the chunk (LootPinataGoldenTests).");
        }

        [Fact]
        public void World_Ownerless_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession first = world.Session(Owner, "First"), second = world.Session(Other, "Second");
            LootPinatas.SpawnOwnerless(new[] { first.Player, second.Player }, new Vector3(5f, 6f, 7f), new[] { (Ore, 1u) });
            LootPinatas.SpawnOwnerless(new[] { first.Player, second.Player }, new Vector3(5f, 6f, 7f), Array.Empty<(uint, uint)>());
            Golden.MatchPackets("Packets/LootPinata/World-Ownerless", FakeWorld.Drain(first).Concat(FakeWorld.Drain(second)).ToList(),
                "LootPinataBase 0xFB sub 1 SpawnLoot of an ownerless bag to two viewers (LootPinataGoldenTests).");
        }

        public static IEnumerable<object[]> Requests
            => new[] { "PickupOwner", "PickupOther", "PickupUnknown", "PickupTrailing", "PickupShort", "Claim", "UnknownSub" }
                .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var scene = new TickScene();
            using IDisposable database = PlayerGoldenDatabase.Use();
            scene.World.Define(new ItemDefinitionManager.ItemDefinition { Id = Ore, MaxStack = 100 });
            Vector3 at = TickScene.GroundCentre;
            WorldSession owner = scene.AddPlayer(Owner, "Owner", at);
            WorldSession other = scene.AddPlayer(Other, "Other", at + new Vector3(2f, 0f, 0f));
            WorldSession far = scene.AddPlayer(Far, "Far", at + new Vector3(40f, 0f, 0f));
            WorldSession[] players = { owner, other, far };
            Player[] playing = players.Select(s => s.Player).ToArray();
            var packets = new List<byte[]>();
            void Take()
            {
                foreach (WorldSession p in players)
                    packets.AddRange(FakeWorld.Drain(p));
            }
            Take();
            packets.Clear();
            switch (name)
            {
                case "PickupOwner":
                case "PickupOther":
                case "PickupUnknown":
                case "PickupTrailing":
                case "PickupShort":
                    LootPinatas.SpawnBag(owner.Player, at, new[] { (Ore, 3u) });
                    Take();
                    packets.Clear();
                    WorldSession from = name == "PickupOther" ? other : owner;
                    byte[] body = name switch
                    {
                        "PickupUnknown" => Pickup(99, Owner),
                        "PickupTrailing" => Pickup(1, Owner).Concat(new byte[] { 1, 2, 3 }).ToArray(),
                        "PickupShort" => new byte[] { 1, 0, 0 },
                        _ => Pickup(1, from.Player.PlayerGuid),
                    };
                    if (name == "PickupShort")
                        FakeWorld.FeedUnchecked(from, Wire(5, body));
                    else
                        FakeWorld.Feed(from, Wire(5, body));
                    Take();
                    break;
                case "Claim":
                    LootPinatas.SpawnOwnerless(playing, at + new Vector3(1f, 0f, 0f), new[] { (Ore, 2u) });
                    Take();
                    packets.Clear();
                    FakeWorld.Feed(other, Wire(7, Pickup(1, 0)));        // in range: wins
                    Take();
                    FakeWorld.Feed(owner, Wire(7, Pickup(1, 0)));        // already claimed: no reply
                    FakeWorld.Feed(far, Wire(7, Pickup(1, 0)));          // out of range: no reply
                    Take();
                    FakeWorld.Feed(other, Wire(5, Pickup(1, Other)));    // the winner picks it up
                    Take();
                    break;
                case "UnknownSub":
                    FakeWorld.Feed(owner, Wire(9, Pickup(1, Owner)));
                    Take();
                    break;
                default:
                    throw new ArgumentException(name);
            }
            Golden.MatchPackets($"Packets/LootPinata/World-Request-{name}", packets,
                $"What the players are sent for LootPinataBase 0xFB requests, case {name} (LootPinataGoldenTests).");
        }

        /// <summary>
        /// A sub without a model goes to the family's fallback, LootPinataHandler.Other (which ignores it, as the retired
        /// legacy LootPinataRequest handler did), and nothing is sent.
        /// </summary>
        [Fact]
        public void AnUnknownSub_GoesToTheFamilysFallback()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession owner = world.Session(Owner, "Owner");
            byte[] wire = Wire(9, new byte[8]);
            Assert.Equal(ZoneDispatchOutcome.Fallback, ZoneMessageManager.Instance.Dispatcher.Decode(owner, wire, Direction.ToServer).Outcome);
            FakeWorld.Feed(owner, wire);
            Assert.Empty(FakeWorld.Drain(owner));
        }
    }
}
