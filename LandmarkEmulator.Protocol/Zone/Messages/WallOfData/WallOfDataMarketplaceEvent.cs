// WallOfData 0xCE sub 8 (C->S): a marketplace event (rewrite Phase 5 wave D1, lane L12; the layout
// Game/Operations/Telemetry.cs decodes by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WallOfDataBasePacket::cMarketplaceEvent, 0xCE sub 8, C→S [P] (0.695 writer FUN_1435d4f90). Layout:
    /// <c>{str name, u32, u32, u32, str text}</c> (the three numbers are not read yet). No reply. Recorded by the telemetry intercept before any model is read
    /// (Network/Handlers/Core/TelemetryHandler, the BeforeModel stage; Game.Operations.Telemetry), so this model and
    /// its handler are not reached while the family is in Telemetry.IsTelemetry (docs/packets/recipe.md "Telemetry
    /// families").
    /// </summary>
    [ZoneMessage(ZoneBase.WallOfData, WallOfDataSub.MarketplaceEvent, Direction.ToServer)]
    public sealed class WallOfDataMarketplaceEvent : ZoneMessage
    {
        public string Name { get; set; } = "";
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public string Text { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Text = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteStr(Text);
        }
    }
}
