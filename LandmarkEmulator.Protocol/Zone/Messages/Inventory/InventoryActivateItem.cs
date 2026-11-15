// Inventory 0x2D sub 0x15 (C→S): use an item (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketActivateItem, Inventory 0x2D sub 0x15, C→S [P: 32× in play] (Lua ClientInventory.ActivateItem →
    /// FUN_143457220 for everything but tools). Layout: <c>{u64 item guid, ...}</c>; the server reads the guid
    /// (Game/Inventory/InventoryRequests.Activate: a recipe item teaches, an item with a use is used, a prop item starts
    /// placing its prop).
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler does nothing, as the old length check did.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.ActivateItem, Direction.ToServer)]
    public sealed class InventoryActivateItem : ZoneMessage
    {
        /// <summary>The item.</summary>
        public ulong Guid { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 8)
                Truncated = true;
            else
            {
                Guid = reader.ReadU64();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Guid);
            }
            writer.WriteBytes(Tail);
        }
    }
}
