// TemplateBase 0xF0 sub 6 (C→S): a design deleted in the Designs window (rewrite Phase 4 lane L7; the body
// Game/Construction/Templates.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// DeleteTemplate, 0xF0 sub 6, C→S [P]: the design's guid is one of the first u64s (<see cref="TemplateDesignBody"/>;
    /// the answer, <see cref="TemplateDeleteResponse"/>, gives the second u64 of a 16-byte body when no design matches, so
    /// the layout is probably <c>{u64, u64 guid}</c> [?]). The server deletes one of the player's designs; a Starter
    /// Castle piece "cannot be deleted" (Game/Construction/Templates.Delete).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.DeleteRequest, Direction.ToServer)]
    public sealed class TemplateDeleteRequest : TemplateDesignBody
    {
    }
}
