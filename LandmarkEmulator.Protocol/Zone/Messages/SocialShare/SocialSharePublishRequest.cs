// SocialShare 0x104 sub 3 (C->S): a social-share publish request (rewrite Phase 5 wave D1, lane L12; the layout
// Game/Operations/Telemetry.cs decodes by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SocialShare::cSocialSharePacketIdPublishRequest, 0x104 sub 3, C→S [P] (0.695 writer FUN_143181d50). Layout:
    /// <c>{u32, u32, str title, str text}</c> (the numbers are not read yet). Never answered: the reply would point the
    /// client at an outside web service. Recorded by the telemetry intercept before any model is read
    /// (Network/Handlers/Core/TelemetryHandler, the BeforeModel stage; Game.Operations.Telemetry), so this model and
    /// its handler are not reached while the family is in Telemetry.IsTelemetry (docs/packets/recipe.md "Telemetry
    /// families").
    /// </summary>
    [ZoneMessage(ZoneBase.SocialShare, SocialShareSub.PublishRequest, Direction.ToServer)]
    public sealed class SocialSharePublishRequest : ZoneMessage
    {
        public uint Unknown0 { get; set; }
        public uint Unknown4 { get; set; }
        public string Title { get; set; } = "";
        public string Text { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
            Title = reader.ReadStr();
            Text = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown4);
            writer.WriteStr(Title);
            writer.WriteStr(Text);
        }
    }
}
