// Claims 0xF9: one item of SendInventoryDetails (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/ClaimInventory.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One ClaimItemDetails of <see cref="ClaimsSendInventoryDetails"/> (element FUN_142d9fe40) [P layout]: <c>{u64
    /// item guid, u32, u32, u32, u32, u32, bool, u32, u64, u32, u32}</c>. Only the guid is read by anything; the rest
    /// is filled [I] as item definition, tint, count, slot (the list index), 0, placed, 0, prop guid, 0, 0.
    /// </summary>
    public sealed class ClaimsItemDetails : IZoneRecord
    {
        public const uint MinimumSize = 45;

        public ulong ItemGuid { get; set; }
        public uint Item { get; set; }
        public uint Tint { get; set; }
        public uint Count { get; set; }
        public uint Slot { get; set; }
        public uint Unknown0 { get; set; }
        public bool Placed { get; set; }
        public uint Unknown1 { get; set; }
        public ulong PropGuid { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }

        public void Read(GamePacketReader reader)
        {
            ItemGuid = reader.ReadU64();
            Item = reader.ReadU32();
            Tint = reader.ReadU32();
            Count = reader.ReadU32();
            Slot = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            Placed = reader.ReadBool();
            Unknown1 = reader.ReadU32();
            PropGuid = reader.ReadU64();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(ItemGuid);
            writer.WriteU32(Item);
            writer.WriteU32(Tint);
            writer.WriteU32(Count);
            writer.WriteU32(Slot);
            writer.WriteU32(Unknown0);
            writer.WriteBool(Placed);
            writer.WriteU32(Unknown1);
            writer.WriteU64(PropGuid);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
        }
    }
}
