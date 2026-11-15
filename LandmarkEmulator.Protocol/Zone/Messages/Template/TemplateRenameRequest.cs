// TemplateBase 0xF0 sub 0xA (C→S): a design renamed in the Designs window (rewrite Phase 4 lane L7; the body
// Game/Construction/Templates.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The rename request, 0xF0 sub 0xA, C→S [P]: the design's guid is one of the first u64s and the new name the string
    /// after it (<see cref="TemplateDesignBody"/>; probably <c>{u64, u64 guid, str name}</c> [?]). The server answers
    /// <see cref="TemplateUpdateResponse"/>, or <see cref="TemplateRenameError"/> for an unknown design, a name it cannot
    /// use (empty, over 64 characters) or a game design (Game/Construction/Templates.Rename).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.RenameRequest, Direction.ToServer)]
    public sealed class TemplateRenameRequest : TemplateDesignBody
    {
    }
}
