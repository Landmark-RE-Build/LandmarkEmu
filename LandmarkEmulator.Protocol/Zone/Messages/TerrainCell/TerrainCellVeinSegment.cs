// One segment of the ore vein overlay, TerrainCell 0xEC sub 0x10 (rewrite Phase 4 lane L7; a record of this family
// only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One vein segment of <see cref="TerrainCellDetectVeins"/>: <c>{u32 vein id, 3 Ã— f64 from, 3 Ã— f64 to, u32}</c>
    /// (the last u32 is always 0 [?]).
    /// </summary>
    public sealed class TerrainCellVeinSegment : IZoneRecord
    {
        /// <summary>The fixed size of one segment (the list read's count check).</summary>
        public const uint MinimumSize = 56;

        public uint VeinId { get; set; }
        public double FromX { get; set; }
        public double FromY { get; set; }
        public double FromZ { get; set; }
        public double ToX { get; set; }
        public double ToY { get; set; }
        public double ToZ { get; set; }
        /// <summary>Always 0 [?].</summary>
        public uint Unknown1 { get; set; }

        public void Read(GamePacketReader reader)
        {
            VeinId = reader.ReadU32();
            FromX = reader.ReadF64();
            FromY = reader.ReadF64();
            FromZ = reader.ReadF64();
            ToX = reader.ReadF64();
            ToY = reader.ReadF64();
            ToZ = reader.ReadF64();
            Unknown1 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(VeinId);
            writer.WriteF64(FromX);
            writer.WriteF64(FromY);
            writer.WriteF64(FromZ);
            writer.WriteF64(ToX);
            writer.WriteF64(ToY);
            writer.WriteF64(ToZ);
            writer.WriteU32(Unknown1);
        }
    }
}
