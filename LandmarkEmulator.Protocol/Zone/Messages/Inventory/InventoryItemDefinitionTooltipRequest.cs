// Inventory 0x2D sub 0x11 (C→S): a definition's tooltip (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketItemDefinitionTooltipRequest, Inventory 0x2D sub 0x11, C→S [P: 62× in play] (RequestDetailsForItemByDefId,
    /// the mail coin pane's 914). Layout: <c>{u32 definition, u8 full}</c>; a missing full byte reads as not full (as before,
    /// which tested the body length). Answered by ItemTooltipReply 0x12 (Game/Inventory/ItemTooltips.Answer).
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler does nothing, as the old length check did.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.ItemDefinitionTooltipRequest, Direction.ToServer)]
    public sealed class InventoryItemDefinitionTooltipRequest : ZoneMessage
    {
        /// <summary>The item definition.</summary>
        public uint DefinitionId { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();
        /// <summary>The u8 after the definition: not 0 = the full tooltip (none = not full).</summary>
        public bool Full => Tail.Length > 0 && Tail[0] != 0;

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 4)
                Truncated = true;
            else
            {
                DefinitionId = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(DefinitionId);
            }
            writer.WriteBytes(Tail);
        }
    }
}
