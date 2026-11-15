// ClaimVendorGoldenTests.cs: the request and send-site goldens of the ClaimVendor family (ClaimVendorBase 0x112, u32
// sub, both directions), recorded on the code before the family got its models (rewrite Phase 4 lane L8, commit A of
// the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/ClaimVendor/World-&lt;case&gt;.hex</c>: what a buyer (and, for <c>-Watcher</c>, a player with
    /// the vendor's window open) is sent, with vendor shops on and one listing of another owner in memory:
    /// <list type="bullet">
    ///   <item>Open: <see cref="Vendors.Open"/> sends UpdateInventory (sub 1 {vendor, show, include empty, n × item}).</item>
    ///   <item>Requests fed through the receive path: PurchaseItem (sub 7 {vendor, listing, quantity}: unknown listing,
    ///     too poor, bought (the watcher's window refreshes), an own listing), SetPrice (sub 2 {vendor, u32 slot, listing,
    ///     price}: not the owner's, the owner's), ListItem (sub 4 {vendor, slot, price, count}: an empty slot, an item
    ///     without a vendor prop), StopObserving (sub 6: the window closes, no refresh), short bodies, an unknown sub,
    ///     vendor shops off.</item>
    /// </list>
    /// The listing table is set in memory and the character / world databases are the empty stand-in
    /// (<see cref="PlayerGoldenDatabase"/>).
    /// </summary>
    public sealed class ClaimVendorGoldenTests
    {
        private const ulong Buyer = 0x7D80_0401, Owner = 0x7D80_0402, Watcher = 0x7D80_0403;
        private const ulong Vendor = 0x4000_0000_0000_1234, Listing = 0x6100_0001;
        private const uint Stone = 1500;

        private static byte[] Packet(uint sub, Action<GamePacketWriter> body)
            => ZoneWire.Of(ZoneMessageOpcode.ClaimVendorBase, BitConverter.GetBytes(sub).Concat(Wire.Write(body)).ToArray());

        public static IEnumerable<object[]> Cases => new[]
        {
            "Open", "BuyUnknown", "BuyPoor", "Bought", "BuyOwn", "SetPriceNotOwner", "SetPriceOwner", "ListEmptySlot", "ListNoVendor",
            "StopObserving", "BuyShort", "VendorShort", "Unknown", "Off",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void World_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(c => c.VendorShops = name != "Off", deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Stone, NameId = 0, DescriptionId = 0, MaxStack = 100 });
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Inventory.CurrencyItem, MaxStack = 1_000_000 });
            bool rich = name == "Bought";
            WorldSession buyer = rich
                ? world.Session(Buyer, "Buyer", FakeWorld.Item(3253), FakeWorld.Item(Inventory.CurrencyItem, 500, Inventory.CurrencyContainer, 0))
                : world.Session(Buyer, "Buyer", FakeWorld.Item(3253), FakeWorld.Item(Stone, 5, Inventory.BagContainer, 3));
            WorldSession watcher = world.Session(Watcher, "Watcher");
            FieldInfo listingsField = typeof(Vendors).GetField("listings", BindingFlags.NonPublic | BindingFlags.Static)!;
            object listingsBefore = listingsField.GetValue(null);
            try
            {
                Run(world, name, buyer, watcher, listingsField);
            }
            finally
            {
                // The loaded listings are not part of the test reset: put the start state back for the next test.
                listingsField.SetValue(null, listingsBefore);
            }
        }

        private static void Run(FakeWorld world, string name, WorldSession buyer, WorldSession watcher, FieldInfo listingsField)
        {
            listingsField.SetValue(null, new List<ClaimVendorItemModel>
            {
                new() { Id = Listing, VendorId = Vendor, OwnerGuid = name is "BuyOwn" or "SetPriceOwner" ? Buyer : Owner,
                    ItemDefinitionId = Stone, Count = 10, Price = 25, FeePaid = 3, ListedAt = GameClock.UtcNow },
            });
            Vendors.Open(watcher.Player, Vendor);
            FakeWorld.Drain(watcher);
            void Unchecked(byte[] wire) => FakeWorld.FeedUnchecked(buyer, wire);
            switch (name)
            {
                case "Open": Vendors.Open(buyer.Player, Vendor); break;
                case "BuyUnknown": FakeWorld.Feed(buyer, Packet(7, w => { w.Write(Vendor); w.Write(Listing + 1); w.Write(1u); })); break;
                case "BuyPoor": FakeWorld.Feed(buyer, Packet(7, w => { w.Write(Vendor); w.Write(Listing); w.Write(2u); })); break;
                case "Bought": FakeWorld.Feed(buyer, Packet(7, w => { w.Write(Vendor); w.Write(Listing); w.Write(4u); })); break;
                case "BuyOwn": FakeWorld.Feed(buyer, Packet(7, w => { w.Write(Vendor); w.Write(Listing); w.Write(1u); })); break;
                case "SetPriceNotOwner":
                    FakeWorld.Feed(buyer, Packet(2, w => { w.Write(Vendor); w.Write(uint.MaxValue); w.Write(Listing); w.Write(40u); }));
                    break;
                case "SetPriceOwner":
                    FakeWorld.Feed(buyer, Packet(2, w => { w.Write(Vendor); w.Write(uint.MaxValue); w.Write(Listing); w.Write(40u); }));
                    break;
                case "ListEmptySlot": FakeWorld.Feed(buyer, Packet(4, w => { w.Write(Vendor); w.Write(9u); w.Write(10u); w.Write(1u); })); break;
                case "ListNoVendor": FakeWorld.Feed(buyer, Packet(4, w => { w.Write(Vendor); w.Write(3u); w.Write(10u); w.Write(2u); })); break;
                case "StopObserving":
                    FakeWorld.Feed(watcher, Packet(6, w => w.Write(Vendor)));
                    FakeWorld.Feed(buyer, Packet(2, w => { w.Write(Vendor); w.Write(uint.MaxValue); w.Write(Listing); w.Write(40u); }));
                    break;
                case "BuyShort": Unchecked(Packet(7, w => { w.Write(Vendor); w.Write(Listing); })); break;
                case "VendorShort": Unchecked(Packet(7, w => w.Write(5u))); break;
                case "Unknown": Unchecked(Packet(9, w => { w.Write(Vendor); w.Write(1u); })); break;
                case "Off": Unchecked(Packet(7, w => { w.Write(Vendor); w.Write(Listing); w.Write(1u); })); break;
            }
            Golden.MatchPackets($"Packets/ClaimVendor/World-{name}", FakeWorld.Drain(buyer),
                "ClaimVendorBase 0x112 to the buyer: UpdateInventory, the responses to each request (ClaimVendorGoldenTests).");
            Golden.MatchPackets($"Packets/ClaimVendor/World-{name}-Watcher", FakeWorld.Drain(watcher),
                "ClaimVendorBase 0x112 to a player with the vendor's window open (ClaimVendorGoldenTests).");
        }
    }
}
