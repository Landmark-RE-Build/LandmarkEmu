// One item of a Player Studio / Marketplace product (rewrite Phase 4 lane L8; a record of the InGamePurchase family only,
// so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A ProductItem of a <see cref="CommerceProduct"/> (FUN_143184b70; the client's writer FUN_143181750 sends the same in
    /// a ProductCreate, <see cref="InGamePurchaseProductCreateBody"/>) [P]: <c>{u64 item id, u32 item type, u32 quantity,
    /// u64, u8, str}</c>. Item type 2 = a design (item id = the design), 3 = a build site (the claim). A design's string
    /// is its TemplateData XML (FUN_1434d4590 → FUN_1434c1740), where the review window takes ItemOwner (CreatorName) and
    /// the screenshots.
    /// </summary>
    public sealed class CommerceProductItem : IZoneRecord
    {
        /// <summary>The smallest item on the wire (an empty string).</summary>
        public const uint MinimumSize = 8 + 4 + 4 + 8 + 1 + 4;

        public ulong ItemId { get; set; }
        public uint ItemType { get; set; }
        public uint Quantity { get; set; }

        /// <summary>The u64 after the quantity [?]; the server always sent 0.</summary>
        public ulong Unknown0 { get; set; }

        /// <summary>The byte after it [?]: a bool to the client's reader; the server always sent 0 and never read it.</summary>
        public byte Unknown1 { get; set; }

        /// <summary>A design's TemplateData XML; "" for a build site.</summary>
        public string Data { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            ItemId = reader.ReadU64();
            ItemType = reader.ReadU32();
            Quantity = reader.ReadU32();
            Unknown0 = reader.ReadU64();
            Unknown1 = reader.ReadU8();
            Data = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(ItemId);
            writer.WriteU32(ItemType);
            writer.WriteU32(Quantity);
            writer.WriteU64(Unknown0);
            writer.WriteU8(Unknown1);
            writer.WriteStr(Data);
        }
    }
}
