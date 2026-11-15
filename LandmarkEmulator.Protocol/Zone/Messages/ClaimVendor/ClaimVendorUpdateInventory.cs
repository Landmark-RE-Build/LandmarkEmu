// ClaimVendorBase 0x112 sub 1 (S→C): a vendor's stock (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Vendors.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimVendorUpdateInventory, 0x112 sub 1, S→C (header reader 0.589 FUN_1432cb500, reader FUN_1432cc620, handler
    /// FUN_1432cd730) [P]. Layout: <c>{u64 vendor, bool show, bool include empty rows, u32 n × ClaimVendorItem}</c>. Show
    /// opens the window (through Lua HandlerClaimVendor); the server sends true when a player clicks the vendor and false
    /// when the stock changes for everyone with its window open (Game/Economy/Vendors).
    /// </summary>
    [ZoneMessage(ZoneBase.ClaimVendor, ClaimVendorSub.UpdateInventory, Direction.ToClient)]
    public sealed class ClaimVendorUpdateInventory : ZoneMessage
    {
        public ulong Vendor { get; set; }
        public bool Show { get; set; }

        /// <summary>Include empty rows [?]; the server always sent false.</summary>
        public bool IncludeEmpty { get; set; }

        public List<ClaimVendorItem> Items { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Vendor = reader.ReadU64();
            Show = reader.ReadBool();
            IncludeEmpty = reader.ReadBool();
            Items = reader.ReadRecords<ClaimVendorItem>(ClaimVendorItem.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Vendor);
            writer.WriteBool(Show);
            writer.WriteBool(IncludeEmpty);
            writer.WriteRecords(Items);
        }
    }
}
