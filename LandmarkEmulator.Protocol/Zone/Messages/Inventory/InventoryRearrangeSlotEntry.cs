// One slot of an Inventory 0x2D sub 0xE RearrangeItemSlots request (rewrite Phase 4 lane L5).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>One entry of <see cref="InventoryRearrangeItemSlots"/>: <c>{u32 slot, u64 item guid}</c>, where the item goes.</summary>
    public sealed class InventoryRearrangeSlotEntry : IZoneRecord
    {
        /// <summary>An entry's size.</summary>
        public const uint MinimumSize = 12;

        public uint Slot { get; set; }
        public ulong Guid { get; set; }

        public void Read(GamePacketReader reader)
        {
            Slot = reader.ReadU32();
            Guid = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Slot);
            writer.WriteU64(Guid);
        }
    }
}
