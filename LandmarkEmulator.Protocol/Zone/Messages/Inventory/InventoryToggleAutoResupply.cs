// Inventory 0x2D sub 0xD (C→S): switch an item's auto-resupply (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketToggleAutoResupply, Inventory 0x2D sub 0xD, C→S [P: writer FUN_142f18aa0]. Layout: <c>{u64 item guid, u8 on}</c>
    /// (any value but 0 is on, as the server always read it). No reply (Game/Inventory/InventoryRequests.ToggleAutoResupply).
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler does nothing, as the old length check did.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.ToggleAutoResupply, Direction.ToServer)]
    public sealed class InventoryToggleAutoResupply : ZoneMessage
    {
        /// <summary>The item.</summary>
        public ulong Guid { get; set; }
        /// <summary>Not 0 = on.</summary>
        public byte On { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 9)
                Truncated = true;
            else
            {
                Guid = reader.ReadU64();
                On = reader.ReadU8();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Guid);
                writer.WriteU8(On);
            }
            writer.WriteBytes(Tail);
        }
    }
}
