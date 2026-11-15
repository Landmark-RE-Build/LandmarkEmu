// Inventory 0x2D sub 0x2 (C→S): unequip a slot (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The unequip request, Inventory 0x2D sub 2, C→S [P] (the right-click "Equip" Lua call EquipItem with no item, FUN_14331fc60).
    /// Layout: <c>{u32 equip slot, u32 profile}</c>; the server reads the slot (the profile is in <see cref="Tail"/>) and
    /// unequips it (Game/Inventory/ItemTransfers.Unequip).
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler does nothing, as the old length check did.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.EquippedRemove, Direction.ToServer)]
    public sealed class InventoryEquippedRemove : ZoneMessage
    {
        /// <summary>The equip slot to empty.</summary>
        public uint EquipSlot { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 4)
                Truncated = true;
            else
            {
                EquipSlot = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(EquipSlot);
            }
            writer.WriteBytes(Tail);
        }
    }
}
