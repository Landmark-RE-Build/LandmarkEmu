// TerrainCell 0xEC subs 0x10 / 0x11 (Sâ†’C): the ore vein overlay (rewrite Phase 4 lane L7; the layouts
// Game/Terrain/VeinOverlay.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketDetectVeins, 0xEC sub 0x10 (u32 sub), Sâ†’C [P]. Layout: <c>{u32 n Ã— segment, f32 draw range,
    /// f32 fade time, f32 duration, u32 n × u32 material filter, u32 overlay}</c> (<see cref="TerrainCellVeinSegment"/>). Shows
    /// vein segments around the player (Holoseeker, prospecting); cells already shown are skipped by the client. The
    /// server sends no material filter (an empty list: every material) and one overlay id per source (Game/Terrain/VeinOverlay.Send), so each can be
    /// cleared on its own with <see cref="TerrainCellEndDetectVeins"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.DetectVeins, Direction.ToClient)]
    public sealed class TerrainCellDetectVeins : ZoneMessage
    {
        public List<TerrainCellVeinSegment> Segments { get; set; } = new();
        public float DrawRange { get; set; }
        public float FadeTime { get; set; }
        public float Duration { get; set; }
        /// <summary>The materials to show (empty: every material).</summary>
        public List<uint> MaterialFilters { get; set; } = new();
        public uint Overlay { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Segments = reader.ReadRecords<TerrainCellVeinSegment>(TerrainCellVeinSegment.MinimumSize);
            DrawRange = reader.ReadF32();
            FadeTime = reader.ReadF32();
            Duration = reader.ReadF32();
            MaterialFilters = reader.ReadList(r => r.ReadU32(), 4);
            Overlay = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Segments);
            writer.WriteF32(DrawRange);
            writer.WriteF32(FadeTime);
            writer.WriteF32(Duration);
            writer.WriteList(MaterialFilters, (w, material) => w.WriteU32(material));
            writer.WriteU32(Overlay);
        }
    }
}
