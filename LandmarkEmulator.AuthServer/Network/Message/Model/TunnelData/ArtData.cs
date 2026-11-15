// ArtData: login tunnel type 10, the tint definitions. Since rewrite step W3.2 the layout and the field evidence are the
// zone model's (LandmarkEmulator.Protocol ArtDataTintDefinitionManagerData, ArtData 0x116), which this class is.
namespace LandmarkEmulator.AuthServer.Network.Message.Model.TunnelData
{
    /// <summary>
    /// Login tunnel type 10: the tint definitions (the client's <c>TintDefinitionManagerData</c>). The zone sends the same
    /// body as ArtData 0x116 (Game/Characters/ArtTints in the world server), so the eight lists, their records and every
    /// field's 0.695 client evidence live in the zone model this class derives from,
    /// <see cref="LandmarkEmulator.Protocol.Zone.Messages.ArtDataTintDefinitionManagerData"/> (one layout for both processes). Login path:
    /// login tunnel switch FUN_1430b5370 case 10 → FUN_1430acd60 → reader FUN_1430af1e0. Loaded from Resources/ArtTints.json
    /// (AuthAssetManager); <see cref="LandmarkEmulator.Protocol.Zone.Messages.ArtDataTintDefinitionManagerData.GetSize"/> is the tunnel's
    /// size.
    /// </summary>
    [TunnelData(TunnelDataType.ArtData)]
    public class ArtData : LandmarkEmulator.Protocol.Zone.Messages.ArtDataTintDefinitionManagerData, ITunnelData
    {
    }
}
