// ModelMappingGoldenTests.L5.cs: lane L5's part of ModelMappingGoldenTests (Phase 4 core-unblock): how the tooltip
// golden gets the Inventory 0x12 ItemTooltipReply body, so L5 can move InventoryTooltipReply onto its model by changing
// only this helper (docs/packets/recipe.md, commit A: "Wrap what will change"); the goldens stay as they are.
namespace LandmarkEmulator.Tests.Packets
{
    public sealed partial class ModelMappingGoldenTests
    {
        /// <summary>
        /// The ItemTooltipReply body (sub included) the goldens Packets/Inventory/ItemTooltip-* hold: the model's whole wire
        /// packet without the family's two base bytes (2D 00), i.e. the u16 sub 0x12 and the body.
        /// </summary>
        private static byte[] TooltipReplyBody(bool definitionTooltip, bool full, ItemTooltip tooltip, ulong guid, ulong fraudTimer = 0)
            => LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(InventoryTooltipReply.Of(definitionTooltip, full, tooltip, guid, fraudTimer))[2..];
    }
}
