// One listing of ClaimVendorBase 0x112 sub 1's list (rewrite Phase 4 lane L8; a record of this family only, so it lives
// next to its message).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One listing of <see cref="ClaimVendorUpdateInventory"/> (ClaimVendorItem; reader 0.589 FUN_1432cb590, rows
    /// FUN_1432cd010): <c>{u64 listing id, u32 item definition, u32 name text, u32 description text, u32 quality, u32
    /// quantity, u32 price, u32 listing fee paid}</c>. The client shows the quality value as 2 when it is 0.
    /// </summary>
    public sealed class ClaimVendorItem : IZoneRecord
    {
        /// <summary>The size of one listing on the wire.</summary>
        public const uint MinimumSize = 8 + 7 * 4;

        public ulong ListingId { get; set; }
        public uint ItemDefinitionId { get; set; }
        public uint NameId { get; set; }
        public uint DescriptionId { get; set; }
        public uint Quality { get; set; }
        public uint Quantity { get; set; }
        public uint Price { get; set; }
        public uint FeePaid { get; set; }

        public void Read(GamePacketReader reader)
        {
            ListingId = reader.ReadU64();
            ItemDefinitionId = reader.ReadU32();
            NameId = reader.ReadU32();
            DescriptionId = reader.ReadU32();
            Quality = reader.ReadU32();
            Quantity = reader.ReadU32();
            Price = reader.ReadU32();
            FeePaid = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(ListingId);
            writer.WriteU32(ItemDefinitionId);
            writer.WriteU32(NameId);
            writer.WriteU32(DescriptionId);
            writer.WriteU32(Quality);
            writer.WriteU32(Quantity);
            writer.WriteU32(Price);
            writer.WriteU32(FeePaid);
        }
    }
}
