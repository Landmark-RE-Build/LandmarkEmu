// Inventory 0x2D sub 0x10 (C→S): an item tooltip request (rewrite Phase 4 lane L5; read with
// TooltipRequest.TryReadFull in Game/Inventory/ItemTooltips before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketItemInstanceFullTooltipRequest, Inventory 0x2D sub 0x10, C→S. [P: 11× in play] A mail attachment's whole item record (the layout of <see cref="InventoryItem"/>). The body is kept whole (<see cref="Tail"/>) and read by
    /// <see cref="TooltipRequest.TryReadFull"/>, the reader that knows how each sender fills it (docs/request-variants.md);
    /// one it cannot read gets no reply, as before. Answered by ItemTooltipReply 0x12 (Game/Inventory/ItemTooltips.Answer).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.ItemInstanceFullTooltipRequest, Direction.ToServer)]
    public sealed class InventoryItemInstanceFullTooltipRequest : ZoneMessage
    {
        /// <summary>The whole body (see <see cref="TooltipRequest"/>).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The request, or false when the body does not read.</summary>
        public bool TryGet(out TooltipRequest request) => TooltipRequest.TryReadFull(Tail, out request);

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
