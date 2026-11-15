// TemplateBase 0xF0 sub 0x1B (C→S): a design sent to the inventory as an item (rewrite Phase 4 lane L7; the server read only the u64,
// Game/Construction/DesignItems.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ExportToItemRequest, 0xF0 sub 0x1B, C→S [P] (Lua ExportToItem, 0.695 FUN_14352a680): the Designs window's "Send to
    /// Inventory" for the design <see cref="TemplateGuidRequest.Guid"/>; no reply packet (Game/Construction/DesignItems.Export).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.ExportToItemRequest, Direction.ToServer)]
    public sealed class TemplateExportToItemRequest : TemplateGuidRequest
    {
    }
}
