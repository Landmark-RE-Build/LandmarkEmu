// CellIdAndPermanentVersion: one cell a VoxelConstructionBase 0xF4 request lists with its layer-1 versions (rewrite
// Phase 4 lane L7; a record of this family only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CellIdAndPermanentVersion [P] (writer FUN_14315bea0): <c>{u64 cell, u32 version before, u32 version after}</c>, a
    /// level-2 cell a selection, paste or edit touches and its layer-1 version before and after the client's own action
    /// (FUN_143161b30 / FUN_143161530: "after" is the layer's CellBlocks +0x14 read again after the action). The client
    /// holds each listed cell as pending until the server answers it (TerrainCell ClientCellUpdateResponse).
    /// </summary>
    public sealed class VoxelConstructionCellIdAndPermanentVersion : IZoneRecord
    {
        /// <summary>The fixed size of one entry.</summary>
        public const uint MinimumSize = 16;

        public ulong Cell { get; set; }
        /// <summary>The cell's layer-1 version before the client's action.</summary>
        public uint Before { get; set; }
        /// <summary>The cell's layer-1 version after it.</summary>
        public uint After { get; set; }

        public void Read(GamePacketReader reader)
        {
            Cell = reader.ReadU64();
            Before = reader.ReadU32();
            After = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Cell);
            writer.WriteU32(Before);
            writer.WriteU32(After);
        }
    }
}
