// ClientUpdateItemDeleteGoldenTests.cs: the send-site goldens of ClientUpdate 0x29 sub 4 ItemDelete (the one ClientUpdate sub
// lane L5 owns), recorded on the code before the model moved to the new form (rewrite Phase 4 lane L5, commit A of the
// per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// What a player is sent, as whole wire packets, when a stack leaves their inventory
    /// (<c>Golden/Packets/ClientUpdate/L5-&lt;case&gt;.hex</c>), one case per send site of ClientUpdateItemDelete
    /// (wire 29 00 04 00, u64 item guid):
    /// <list type="bullet">
    ///   <item><c>DeleteWhole</c>: Inventory DeleteItem 0x0B for a whole stack (Player.TakeFromStack);</item>
    ///   <item><c>TakeItem</c>: a stack used up by Player.TakeItem (crafting components, item uses);</item>
    ///   <item><c>Merge</c>: a stack dropped whole onto a matching stack (TransferItem 0x16, ItemTransfers' merge);</item>
    ///   <item><c>Absorb</c>: an overflow stack taken whole into a bag stack (RequestOverflowAbsorb 0x1C,
    ///     InventoryRequests.AbsorbOverflow);</item>
    ///   <item><c>Expire</c>: an overflow stack whose time ran out while the player was online (OverflowExpiry.Update).</item>
    /// </list>
    /// </summary>
    public sealed class ClientUpdateItemDeleteGoldenTests
    {
        private const uint Stone = 0x7A29_01;
        private const ulong Me = 0x7A29_0001;

        public static IEnumerable<object[]> Cases => new[] { "DeleteWhole", "TakeItem", "Merge", "Absorb", "Expire" }
            .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void ItemDelete_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Stone, MaxStack = 100 });
            CharacterItemModel stone = FakeWorld.Item(Stone, 40, slot: 2), second = FakeWorld.Item(Stone, 10, slot: 3),
                spilled = FakeWorld.Item(Stone, 5, Inventory.OverflowContainer, 0);
            WorldSession player = name switch
            {
                "Absorb" or "Expire" => world.Session(Me, "Deleter", stone, spilled),
                _ => world.Session(Me, "Deleter", stone, second),
            };
            FakeWorld.Drain(player);
            switch (name)
            {
                case "DeleteWhole":
                    Feed(player, 0x0B, U64(stone.Id).Concat(U32(40)).Concat(U32(0)).ToArray());
                    break;
                case "TakeItem":
                    Assert.True(player.Player.TakeItem(Stone, 50));
                    break;
                case "Merge":
                    Feed(player, 0x16, Transfer(Inventory.BagContainer, 2, Inventory.BagContainer, 3, second.Id, 10));
                    break;
                case "Absorb":
                    Feed(player, 0x1C, Array.Empty<byte>());
                    break;
                case "Expire":
                    // The world tick looks at the online players (PlayerManager's list; FakeWorld resets it).
                    PlayerManager.PlayersForTests.Add(player.Player);
                    spilled.ExpiresAt = GameClock.UtcNow.AddMinutes(-1);
                    OverflowExpiry.Update();
                    break;
                default:
                    throw new ArgumentException(name);
            }
            Golden.MatchPackets($"Packets/ClientUpdate/L5-{name}", FakeWorld.Drain(player),
                $"ClientUpdate 0x29 sub 4 ItemDelete, case {name} (ClientUpdateItemDeleteGoldenTests).");
        }

        private static void Feed(WorldSession player, ushort sub, byte[] body)
            => FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.InventoryBase, BitConverter.GetBytes(sub).Concat(body).ToArray()));

        /// <summary>TransferItem bag → bag: destination {u32 owner type 1, u32 container, u32 slot}, source the same, u64 guid,
        /// u32 quantity, bool swap.</summary>
        private static byte[] Transfer(uint toContainer, uint toSlot, uint fromContainer, uint fromSlot, ulong guid, uint count)
            => U32(1).Concat(U32(toContainer)).Concat(U32(toSlot)).Concat(U32(1)).Concat(U32(fromContainer)).Concat(U32(fromSlot))
                .Concat(U64(guid)).Concat(U32(count)).Concat(new byte[] { 0 }).ToArray();

        private static byte[] U32(uint v) => BitConverter.GetBytes(v);

        private static byte[] U64(ulong v) => BitConverter.GetBytes(v);
    }
}
