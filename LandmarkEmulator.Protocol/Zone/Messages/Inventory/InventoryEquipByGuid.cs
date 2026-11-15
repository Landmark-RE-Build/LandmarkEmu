// Inventory 0x2D sub 0x3 (C→S): equip an item by its guid (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketEquipByGuid, Inventory 0x2D sub 3, C→S [P] (Lua EquipItem → FUN_14331fc60, the right-click "Equip").
    /// Layout: <c>{u64 item guid, u32 profile, u32 equip slot}</c>; the server equips the item into the slot
    /// (Game/Inventory/ItemTransfers.Equip); the profile is not used.
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler does nothing, as the old length check did.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.EquipByGuid, Direction.ToServer)]
    public sealed class InventoryEquipByGuid : ZoneMessage
    {
        /// <summary>The item.</summary>
        public ulong Guid { get; set; }
        /// <summary>The profile (not used).</summary>
        public uint Profile { get; set; }
        /// <summary>The equip slot.</summary>
        public uint EquipSlot { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 16)
                Truncated = true;
            else
            {
                Guid = reader.ReadU64();
                Profile = reader.ReadU32();
                EquipSlot = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Guid);
                writer.WriteU32(Profile);
                writer.WriteU32(EquipSlot);
            }
            writer.WriteBytes(Tail);
        }
    }
}
