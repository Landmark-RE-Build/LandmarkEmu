// Inventory 0x2D sub 0x19 (S→C): the answer to every TransferItem (rewrite Phase 4 lane L5; built by hand in
// InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketTransferItemResponse, Inventory 0x2D sub 0x19, S→C (reader 0.589 FUN_142e78a30) [P: 94× in play].
    /// Layout: <c>{the request's body, u32 result}</c>: the request echoed byte for byte, then the client's "Item Transfer:"
    /// reason (FUN_143b966c0, 42 names; 1 = success). Some show a message: 0x16 / 0x17 Chest.AccessDeniedOnItemAction,
    /// 0x20 / 0x21 no-trade, 0x12 fraud timer, 0x25 a chest holding items into a chest, 0x22 the unique-equip dialog. The
    /// client waits for it before it sends the second half of a tool switch.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.TransferItemResponse, Direction.ToClient)]
    public sealed class InventoryTransferItemResponse : ZoneMessage
    {
        /// <summary>The request's body as the client sent it.</summary>
        public byte[] Request { get; set; } = Array.Empty<byte>();
        /// <summary>The result (1 = done).</summary>
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 4)
                throw new EndOfStreamException("TransferItemResponse: no result");
            Request = reader.ReadBytes(reader.BytesRemaining - 4);
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBytes(Request);
            writer.WriteU32(Result);
        }
    }
}
