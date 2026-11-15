// Inventory 0x2D sub 0xF (C→S): an item tooltip request (rewrite Phase 4 lane L5; read with
// TooltipRequest.TryReadInstance in Game/Inventory/ItemTooltips before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketItemInstanceTooltipRequest, Inventory 0x2D sub 0xF, C→S. [P: 410× in play] <c>{u32 owner type, u64 owner, u64 item, u32, str data source, u32 mode}</c>: the bag, the Inspect
    /// window's gear, a chest's items, the upgrade station. The body is kept whole (<see cref="Tail"/>) and read by
    /// <see cref="TooltipRequest.TryReadInstance"/>, the reader that knows how each sender fills it (docs/request-variants.md);
    /// one it cannot read gets no reply, as before. Answered by ItemTooltipReply 0x12 (Game/Inventory/ItemTooltips.Answer).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.ItemInstanceTooltipRequest, Direction.ToServer)]
    public sealed class InventoryItemInstanceTooltipRequest : ZoneMessage
    {
        /// <summary>The whole body (see <see cref="TooltipRequest"/>).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The request, or false when the body does not read.</summary>
        public bool TryGet(out TooltipRequest request) => TooltipRequest.TryReadInstance(Tail, out request);

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
