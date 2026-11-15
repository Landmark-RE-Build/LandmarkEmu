// TerrainCell 0xEC sub 7 (S→C): block damage on terrain cells, the crack visuals of a block event (rewrite Phase 4 lane
// L7; EnvServer.Core TerrainStore.BuildBlockDamage writes the same layout with the sub's high half first).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketCellBlockDamage, 0xEC sub 7 (u32 sub), S→C [P] (0.695 reader FUN_14309bb00). Layout:
    /// <c>{u32 n × <see cref="TerrainCellDamagedCell"/>, u64 block-event transaction}</c>. The client keeps the event
    /// (FUN_143608230) until a CellsUpdate (sub 5) names the same transaction, and a ZoneProcessingComplete (sub 0xC)
    /// closes it. Only the dev commands send it (Game/Operations/DevCommands.Debug "livecell", "blockdmg").
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.CellBlockDamage, Direction.ToClient)]
    public sealed class TerrainCellCellBlockDamage : ZoneMessage
    {
        public List<TerrainCellDamagedCell> Cells { get; set; } = new();
        /// <summary>The block event's transaction (TerrainStore.NewTransaction).</summary>
        public ulong Transaction { get; set; }

        /// <summary>The model of the cells and transaction TerrainStore.BuildBlockDamage takes.</summary>
        public static TerrainCellCellBlockDamage Of(IEnumerable<(ulong Cell, IReadOnlyCollection<(ushort Block, byte Health)> Blocks)> cells,
            ulong transaction) => new()
        {
            Cells = cells.Select(c => new TerrainCellDamagedCell { Cell = c.Cell, Blocks = c.Blocks.ToList() }).ToList(),
            Transaction = transaction,
        };

        public override void Read(GamePacketReader reader)
        {
            Cells = reader.ReadRecords<TerrainCellDamagedCell>(TerrainCellDamagedCell.MinimumSize);
            Transaction = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Cells);
            writer.WriteU64(Transaction);
        }
    }
}
