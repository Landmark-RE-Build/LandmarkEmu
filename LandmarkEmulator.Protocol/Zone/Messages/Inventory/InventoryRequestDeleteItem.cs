// Inventory 0x2D sub 0xB (C→S): destroy items (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketRequestDeleteItem, Inventory 0x2D sub 0xB, C→S [P: 6× in play]. Layout: <c>{u64 item guid, u32 count, u32 mode}</c>;
    /// the server reads the guid and the count (the mode is in <see cref="Tail"/>) and takes them from the stack
    /// (Game/Inventory/InventoryRequests.Delete).
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler does nothing, as the old length check did.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.RequestDeleteItem, Direction.ToServer)]
    public sealed class InventoryRequestDeleteItem : ZoneMessage
    {
        /// <summary>The stack.</summary>
        public ulong Guid { get; set; }
        /// <summary>How many to destroy.</summary>
        public uint Count { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 12)
                Truncated = true;
            else
            {
                Guid = reader.ReadU64();
                Count = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Guid);
                writer.WriteU32(Count);
            }
            writer.WriteBytes(Tail);
        }
    }
}
