// ProceduralDataMonitorUpdateResponse 0x10A (S→C, no sub): the admin monitor's page 28 (rewrite Phase 4 lane L12, the
// per-family recipe in docs/packets/recipe.md; raw bytes sent by Game/Operations/AdminMonitor before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ProceduralDataMonitorPacketUpdateResponse, family 0x10A without a sub, server → client (reader FUN_142bb4ba0 /
    /// 0.695 FUN_142c4e3b0): the procedural spawner's state for the admin monitor's page 28, the answer to
    /// <see cref="ProceduralDataMonitorUpdateRequest"/> 0x109. The body (node counts, then nested lists of layers, biomes,
    /// entity lists and entities, then the EntityListEntities and EntityLists rows; every list <c>u32 count, count × {u32
    /// key, element}</c>) is written whole by Game.Operations.AdminMonitor.ProceduralBody, whose doc has the layout; it
    /// is carried here as <see cref="Body"/> [open: typed records for the nested lists].
    /// </summary>
    [ZoneMessage(ZoneBase.ProceduralDataMonitorUpdateResponse, Direction.ToClient)]
    public sealed class ProceduralDataMonitorUpdateResponse : ZoneMessage
    {
        /// <summary>The whole body (AdminMonitor.ProceduralBody).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}
