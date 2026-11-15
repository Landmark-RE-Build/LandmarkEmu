// WallOfData 0xCE sub 4 (C->S): a UI event (rewrite Phase 5 wave D1, lane L12; the layout Game/Operations/Telemetry.cs
// decodes by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WallOfDataBasePacket::cUIEvent, 0xCE sub 4, C→S [P] (0.695 writer FUN_1435d5130). Layout: <c>{str, str, str}</c>
    /// (what each string holds is not read yet). No reply. Recorded by the telemetry intercept before any model is read
    /// (Network/Handlers/Core/TelemetryHandler, the BeforeModel stage; Game.Operations.Telemetry), so this model and
    /// its handler are not reached while the family is in Telemetry.IsTelemetry (docs/packets/recipe.md "Telemetry
    /// families").
    /// </summary>
    [ZoneMessage(ZoneBase.WallOfData, WallOfDataSub.UIEvent, Direction.ToServer)]
    public sealed class WallOfDataUIEvent : ZoneMessage
    {
        public string String0 { get; set; } = "";
        public string String1 { get; set; } = "";
        public string String2 { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            String0 = reader.ReadStr();
            String1 = reader.ReadStr();
            String2 = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(String0);
            writer.WriteStr(String1);
            writer.WriteStr(String2);
        }
    }
}
