// Inventory 0x2D sub 0x1C (C→S): take items back from the overflow (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketRequestOverflowAbsorb, Inventory 0x2D sub 0x1C, C→S [P: 1× in play]. No fields the server reads (any body
    /// is accepted, as before): the overflow's items move into the bag where they fit (Game/Inventory/InventoryRequests.AbsorbOverflow).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.RequestOverflowAbsorb, Direction.ToServer)]
    public sealed class InventoryRequestOverflowAbsorb : ZoneMessage
    {
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
