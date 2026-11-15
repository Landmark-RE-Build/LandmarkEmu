// Inventory 0x2D sub 0x16 (C→S): move an item (rewrite Phase 4 lane L5; read with TransferItemRequest.Read in
// InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketRequestTransferItem, Inventory 0x2D sub 0x16, C→S [P: 94× in play]: a drag, the hotbar's tool switch,
    /// the right-click equip and unequip, chest moves. Layout: <see cref="TransferItemRequest"/> <c>{ItemLocation to,
    /// ItemLocation from, u64 guid, u32 quantity, bool swap}</c>. A body too short for it does not read (the dispatcher drops
    /// it; the old handler threw on it). Always answered by <see cref="InventoryTransferItemResponse"/>, which echoes the
    /// body as it came (<see cref="ZoneMessage.Source"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.RequestTransferItem, Direction.ToServer)]
    public sealed class InventoryRequestTransferItem : ZoneMessage
    {
        /// <summary>The move.</summary>
        public TransferItemRequest Request { get; set; } = new();
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Request = TransferItemRequest.Read(reader);
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            Request.Write(writer);
            writer.WriteBytes(Tail);
        }
    }
}
