// ClaimVendorBase 0x112 sub 5 (S→C): the answer to a listing (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Vendors.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimVendorListItemResponse, 0x112 sub 5, S→C [P]. Layout: <c>{u64 vendor, u32 item definition, u32 fee, u32 count,
    /// u32 result, u32 currency item}</c> (results as <see cref="ClaimVendorSetPriceResponse"/>). Sent by
    /// Game/Economy/Vendors for a <see cref="ClaimVendorListItemRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimVendor, ClaimVendorSub.ListItemResponse, Direction.ToClient)]
    public sealed class ClaimVendorListItemResponse : ZoneMessage
    {
        public ulong Vendor { get; set; }
        public uint ItemDefinitionId { get; set; }
        public uint Fee { get; set; }
        public uint Count { get; set; }
        public uint Result { get; set; }
        public uint CurrencyItem { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Vendor = reader.ReadU64();
            ItemDefinitionId = reader.ReadU32();
            Fee = reader.ReadU32();
            Count = reader.ReadU32();
            Result = reader.ReadU32();
            CurrencyItem = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Vendor);
            writer.WriteU32(ItemDefinitionId);
            writer.WriteU32(Fee);
            writer.WriteU32(Count);
            writer.WriteU32(Result);
            writer.WriteU32(CurrencyItem);
        }
    }
}
