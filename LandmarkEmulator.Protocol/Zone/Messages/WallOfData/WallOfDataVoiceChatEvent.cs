// WallOfData 0xCE sub 6 (C->S): a voice chat event (rewrite Phase 5 wave D1, lane L12; the layout
// Game/Operations/Telemetry.cs decodes by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WallOfDataBasePacket::cVoiceChatEvent, 0xCE sub 6, C→S [P] (0.695 writer FUN_142fc5510). Layout: <c>{u32, u32}</c>
    /// (their meaning is not read yet). No reply. Recorded by the telemetry intercept before any model is read
    /// (Network/Handlers/Core/TelemetryHandler, the BeforeModel stage; Game.Operations.Telemetry), so this model and
    /// its handler are not reached while the family is in Telemetry.IsTelemetry (docs/packets/recipe.md "Telemetry
    /// families").
    /// </summary>
    [ZoneMessage(ZoneBase.WallOfData, WallOfDataSub.VoiceChatEvent, Direction.ToServer)]
    public sealed class WallOfDataVoiceChatEvent : ZoneMessage
    {
        public uint Unknown0 { get; set; }
        public uint Unknown4 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown4);
        }
    }
}
