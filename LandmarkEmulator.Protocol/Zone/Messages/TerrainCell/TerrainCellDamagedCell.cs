// One cell of TerrainCell 0xEC sub 7 CellBlockDamage (rewrite Phase 4 lane L7; a record of this family only, so it
// lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One cell of <see cref="TerrainCellCellBlockDamage"/>: <c>{u64 cell, u32 n × (u16 block, u8 health %)}</c>, the
    /// cell's damaged blocks and the health each has left.
    /// </summary>
    public sealed class TerrainCellDamagedCell : IZoneRecord
    {
        /// <summary>A cell with no block (the list read's count check).</summary>
        public const uint MinimumSize = 12;

        public ulong Cell { get; set; }
        public List<(ushort Block, byte Health)> Blocks { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            Cell = reader.ReadU64();
            Blocks = reader.ReadList(r => (r.ReadU16(), r.ReadU8()), 3);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Cell);
            writer.WriteList(Blocks, (w, b) =>
            {
                w.WriteU16(b.Block);
                w.WriteU8(b.Health);
            });
        }
    }
}
