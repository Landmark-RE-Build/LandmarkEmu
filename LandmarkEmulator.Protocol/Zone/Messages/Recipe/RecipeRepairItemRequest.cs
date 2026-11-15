// Recipe 0x42 sub 0x21 (C→S): repair an item at a repair station (rewrite Phase 4 lane L5; written by hand in Game/Items/Durability before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeRepairItemRequestPacket, Recipe 0x42 sub 0x21, C→S (built by the 0.695 client) [P].
    /// Layout: <c>{u64 item guid, u32 currency item, u32 cost}</c>; the server reads the guid only and works out the price
    /// itself (the currency and the cost are in <see cref="Tail"/>). A body shorter than the guid does not read (the dispatcher
    /// drops it; the old system threw on it). Answered by <see cref="RecipeRepairItemResponse"/> (Game/Items/Durability.Repair).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.RepairItemRequest, Direction.ToServer)]
    public sealed class RecipeRepairItemRequest : ZoneMessage
    {
        /// <summary>The item to repair.</summary>
        public ulong Guid { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteBytes(Tail);
        }
    }
}
