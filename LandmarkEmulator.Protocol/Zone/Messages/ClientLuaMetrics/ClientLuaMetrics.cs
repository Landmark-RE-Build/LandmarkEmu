// ClientLuaMetrics 0x8B (no sub, C->S): the client's Lua metric counters (rewrite Phase 5 wave D1, lane L12; the
// layout Game/Operations/Telemetry.cs decodes by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientLuaMetrics, 0x8B without a sub, C→S [P] (0.695 writers FUN_142c43d20 / FUN_142c32cc0). Layout:
    /// <c>{u32 count, count × <see cref="ClientLuaMetric"/>}</c>. No reply. Recorded by the telemetry intercept before any model is read
    /// (Network/Handlers/Core/TelemetryHandler, the BeforeModel stage; Game.Operations.Telemetry), so this model and
    /// its handler are not reached while the family is in Telemetry.IsTelemetry (docs/packets/recipe.md "Telemetry
    /// families").
    /// </summary>
    [ZoneMessage(ZoneBase.ClientLuaMetrics, Direction.ToServer)]
    public sealed class ClientLuaMetrics : ZoneMessage
    {
        public List<ClientLuaMetric> Metrics { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Metrics = reader.ReadRecords<ClientLuaMetric>(ClientLuaMetric.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Metrics);
        }
    }
}
