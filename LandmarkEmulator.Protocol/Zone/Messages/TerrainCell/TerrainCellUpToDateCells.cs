// TerrainCell 0xEC sub 4 (S→C): cells whose client copy is current (rewrite Phase 4 lane L7: the new-form model; until
// then a legacy writer that put the sub's high half into the body).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketUpToDateCells, 0xEC sub 4 (u32 sub), S→C [P]: tells the client its copy of these terrain cells
    /// is current, completing any pending cell requests for them (Network/Handlers/Terrain/TerrainHandler; also the answer for
    /// a cell a remote Environment Server cannot give now). Layout: <c>{u32 n × u64 cell}</c>.
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.UpToDateCells, Direction.ToClient)]
    public sealed class TerrainCellUpToDateCells : ZoneMessage
    {
        public List<ulong> CellIds { get; set; } = new();

        public override void Read(GamePacketReader reader) => CellIds = reader.ReadList(r => r.ReadU64(), 8);

        public override void Write(GamePacketWriter writer) => writer.WriteList(CellIds, (w, cell) => w.WriteU64(cell));
    }
}
