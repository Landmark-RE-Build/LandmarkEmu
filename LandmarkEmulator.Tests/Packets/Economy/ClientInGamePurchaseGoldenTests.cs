// ClientInGamePurchaseGoldenTests.cs: the request goldens of PacketClientInGamePurchase 0xD0 (no sub, C→S) and its
// reply PlayerUpdate 0x26 sub 0x4B cPlayerInGamePurchaseResult (S→C), recorded on the code before the two got their
// new-form models (rewrite Phase 4 lane L8, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// ClientInGamePurchase 0xD0 {u32, u32, u32} fed through the receive path (<see cref="StoreBundles.HandlePurchase"/>):
    /// each <c>Golden/Packets/ClientInGamePurchase/World-Request-&lt;case&gt;.hex</c> holds what the player is sent, the
    /// PlayerUpdate 0x4B result {first, second, code} and the chat line. The store sells one Marketplace product (the
    /// Fantasy Parlor Pack at 499 Lumens) to a player with no Lumens and to one with enough; cases: no such bundle, the
    /// bundle in the first field, in the second, too poor, bought, an over-long body, a short and an empty one.
    /// </summary>
    public sealed class ClientInGamePurchaseGoldenTests
    {
        private const ulong Guid = 0x7D80_0101;
        private const uint Product = Unlockers.FantasyParlorPack, Price = 499;
        private const uint Bundle = StoreBundles.BundleIdBase + Product;

        private static byte[] Body(params uint[] values) => values.SelectMany(BitConverter.GetBytes).ToArray();

        public static IEnumerable<object[]> Requests => new[]
        {
            "NoBundle", "BundleFirst", "BundleSecond", "Bought", "Trailing", "Short", "Empty",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var store = new DefinitionsStaticState(typeof(Store), typeof(StoreBundles));
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Product, NameId = 571000, DescriptionId = 571001, MaxStack = 1 });
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Inventory.CurrencyItem, MaxStack = 1_000_000 });
            Store.CatalogueForTests = new List<Store.Item> { new(Product, "Fantasy Parlor Pack", "", 0, "Cosmetics", "Crimson Parlor", Price) };
            WorldSession player = name == "Bought"
                ? world.Session(Guid, "Shopper", FakeWorld.Item(3253), FakeWorld.Item(Inventory.CurrencyItem, 600, Inventory.CurrencyContainer, 0))
                : world.Session(Guid, "Shopper");
            byte[] body = name switch
            {
                "NoBundle" => Body(5, 1, 0),
                "BundleFirst" => Body(Bundle, 2, 0),
                "BundleSecond" => Body(1, Bundle, 0),
                "Bought" => Body(Bundle, 1, 0),
                "Trailing" => Body(Bundle, 1, 0, 0xEEEE_EEEE),
                "Short" => Body(Bundle),
                _ => Array.Empty<byte>(),
            };
            byte[] wire = ZoneWire.Of(ZoneMessageOpcode.InGamePurchase, body);
            if (name is "Trailing" or "Short" or "Empty")
                FakeWorld.FeedUnchecked(player, wire);
            else
                FakeWorld.Feed(player, wire);
            Golden.MatchPackets($"Packets/ClientInGamePurchase/World-Request-{name}", FakeWorld.Drain(player),
                "ClientInGamePurchase 0xD0 fed through the receive path: PlayerUpdate 0x4B result and the chat line (ClientInGamePurchaseGoldenTests).");
        }
    }
}
