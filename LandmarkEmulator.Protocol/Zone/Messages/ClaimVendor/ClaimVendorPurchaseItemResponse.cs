// ClaimVendorBase 0x112 sub 8 (S→C): the answer to a purchase (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Vendors.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimVendorPurchaseItemResponse, 0x112 sub 8, S→C [P]. Layout: <c>{u64 vendor, u64 listing, u32 item definition, u32
    /// result, u32 quantity, u32 price}</c>: the price is what the purchase cost in all (results as
    /// <see cref="ClaimVendorSetPriceResponse"/>). Sent by Game/Economy/Vendors.Buy for a
    /// <see cref="ClaimVendorPurchaseItemRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimVendor, ClaimVendorSub.PurchaseItemResponse, Direction.ToClient)]
    public sealed class ClaimVendorPurchaseItemResponse : ZoneMessage
    {
        public ulong Vendor { get; set; }
        public ulong ListingId { get; set; }
        public uint ItemDefinitionId { get; set; }
        public uint Result { get; set; }
        public uint Quantity { get; set; }
        public uint Total { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Vendor = reader.ReadU64();
            ListingId = reader.ReadU64();
            ItemDefinitionId = reader.ReadU32();
            Result = reader.ReadU32();
            Quantity = reader.ReadU32();
            Total = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Vendor);
            writer.WriteU64(ListingId);
            writer.WriteU32(ItemDefinitionId);
            writer.WriteU32(Result);
            writer.WriteU32(Quantity);
            writer.WriteU32(Total);
        }
    }
}
