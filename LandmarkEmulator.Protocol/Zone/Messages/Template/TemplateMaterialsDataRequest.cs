// TemplateBase 0xF0 sub 0x1D (C→S): "Get Resources Now" for a design (rewrite Phase 4 lane L7; the server read only the u64,
// Game/Construction/DesignMaterials.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The materials DataRequest, 0xF0 sub 0x1D, C→S [P] (Lua Templates.RequestPurchaseTemplateMaterialsData, builder
    /// 0.695 FUN_143113530): "Get Resources Now" in the Design Details window for the design
    /// <see cref="TemplateGuidRequest.Guid"/>; the client's copy of the design follows (the <see cref="TemplateGuidRequest.Tail"/>,
    /// which the server does not read). Answered with <see cref="TemplateMaterialsDataResponse"/>
    /// (Game/Construction/DesignMaterials.SendOffer).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.MaterialsDataRequest, Direction.ToServer)]
    public sealed class TemplateMaterialsDataRequest : TemplateGuidRequest
    {
    }
}
