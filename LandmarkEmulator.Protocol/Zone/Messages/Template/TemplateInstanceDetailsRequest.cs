// TemplateBase 0xF0 sub 0x12 (C→S): Voxel Vision asks about a placed design (rewrite Phase 4 lane L7; the server read only the u64,
// Game/Construction/TemplateInstances.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GetInstanceDetailsRequest, 0xF0 sub 0x12, C→S [P]: Voxel Vision asks about a placed Player Studio design it found in
    /// a site's cells (0.695 FUN_1431138e0; <see cref="TemplateGuidRequest.Guid"/> is the instance guid). Answered with
    /// <see cref="TemplateInstanceDetailsResponse"/> when known (Game/Construction/TemplateInstances.SendDetails).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.InstanceDetailsRequest, Direction.ToServer)]
    public sealed class TemplateInstanceDetailsRequest : TemplateGuidRequest
    {
    }
}
