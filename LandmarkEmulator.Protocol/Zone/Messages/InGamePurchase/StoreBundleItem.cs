// One item of a store bundle in the InGamePurchase 0x45 StoreBundles message (rewrite Phase 4 lane L8; a record of this
// family only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One item of a <see cref="StoreBundleDefinition"/> (FUN_1432337c0 / FUN_14322d0a0) [P layout]: <c>{u32 quantity
    /// (+8, the item list's "Quantity", FUN_143700ce0), u32 (+0xc), u64 item id (+0x10: the item → bundle map key,
    /// FUN_1435793e0), u32 type (+0x18; 1 = an item: FUN_143584f70 looks type-1 ids up in the item definitions), str
    /// (+0x20), str (+0x38)}</c>.
    /// </summary>
    public sealed class StoreBundleItem : IZoneRecord
    {
        /// <summary>The smallest item on the wire (empty strings).</summary>
        public const uint MinimumSize = 4 + 4 + 8 + 4 + 4 + 4;

        public uint Quantity { get; set; }

        /// <summary>+0xc [?]; the server always sent 0.</summary>
        public uint Unknown0C { get; set; }

        public ulong ItemId { get; set; }
        public uint Type { get; set; }

        /// <summary>+0x20 [?]; the server always sent "".</summary>
        public string Unknown20 { get; set; } = "";

        /// <summary>+0x38 [?]; the server always sent "".</summary>
        public string Unknown38 { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            Quantity = reader.ReadU32();
            Unknown0C = reader.ReadU32();
            ItemId = reader.ReadU64();
            Type = reader.ReadU32();
            Unknown20 = reader.ReadStr();
            Unknown38 = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Quantity);
            writer.WriteU32(Unknown0C);
            writer.WriteU64(ItemId);
            writer.WriteU32(Type);
            writer.WriteStr(Unknown20);
            writer.WriteStr(Unknown38);
        }
    }
}
