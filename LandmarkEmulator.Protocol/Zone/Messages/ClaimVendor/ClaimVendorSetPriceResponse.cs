// ClaimVendorBase 0x112 sub 3 (S→C): the answer to a price change (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Vendors.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimVendorSetPriceResponse, 0x112 sub 3, S→C [P]. Layout: <c>{u64 vendor, u32, u64 listing, u32 price, u32 item
    /// definition, u32 currency item, u32 result}</c>. Result 1 success, 2 not enough coins, 3 no such item, else a
    /// generic failure (the client's ClaimVendor.* strings). Sent by Game/Economy/Vendors for a
    /// <see cref="ClaimVendorSetPriceRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimVendor, ClaimVendorSub.SetPriceResponse, Direction.ToClient)]
    public sealed class ClaimVendorSetPriceResponse : ZoneMessage
    {
        public ulong Vendor { get; set; }

        /// <summary>The u32 before the listing [?]; the server always sent 0.</summary>
        public uint Unknown0 { get; set; }

        public ulong ListingId { get; set; }
        public uint Price { get; set; }
        public uint ItemDefinitionId { get; set; }
        public uint CurrencyItem { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Vendor = reader.ReadU64();
            Unknown0 = reader.ReadU32();
            ListingId = reader.ReadU64();
            Price = reader.ReadU32();
            ItemDefinitionId = reader.ReadU32();
            CurrencyItem = reader.ReadU32();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Vendor);
            writer.WriteU32(Unknown0);
            writer.WriteU64(ListingId);
            writer.WriteU32(Price);
            writer.WriteU32(ItemDefinitionId);
            writer.WriteU32(CurrencyItem);
            writer.WriteU32(Result);
        }
    }
}
