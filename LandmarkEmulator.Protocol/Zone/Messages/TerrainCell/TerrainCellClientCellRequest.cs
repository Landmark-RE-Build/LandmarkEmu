// TerrainCell 0xEC sub 1 (C→S): the client asks for the server's copy of terrain cells (rewrite Phase 4 lane L7: the
// new-form model; until then a legacy reader of the enum value TerrainCellClientCellRequest).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketClientCellRequest, 0xEC sub 1 (u32 sub), C→S [P] (0.695 builder FUN_143157700, a list of
    /// VoxelFarm::CellIdAndVersions; writer FUN_143149190 → FUN_143147500 / FUN_143145310): the client wants the
    /// server's copy of terrain cells (e.g. cells listed in the modified cell manifest). Layout: <c>{u64 context, u32 n ×
    /// {u64 cell, 4 × u32 layer versions}}</c>. Answered by Network/Handlers/Terrain/TerrainHandler (UpToDateCells 4 or
    /// CellsUpdate 5 per cell).
    /// <para>Strict, as the server always read it: a short body throws from the same reader calls (the list has no
    /// count check, so a count past the body reads until the body ends, as before) and the dispatcher drops it; bytes
    /// after the list are not read (the dispatcher's trailing-bytes warning, as on the legacy path).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.ClientCellRequest, Direction.ToServer)]
    public sealed class TerrainCellClientCellRequest : ZoneMessage
    {
        public class CellRequest
        {
            public ulong CellId { get; set; }
            /// <summary>
            /// The versions of the cell's four layers the client holds (0 = none; FUN_143145310 writes 4 × u32). Was read as
            /// two unnamed u64s here: the same 16 bytes.
            /// </summary>
            public uint[] LayerVersions { get; } = new uint[4];
        }

        /// <summary>
        /// The u64 every TerrainCell request header carries (packet +0x18): the client copies it from DAT_145453e88 (0.695;
        /// DAT_1453743d8 in 0.589), a .bss global no code writes, so it is always 0 [P]. Unused by the server (as
        /// <see cref="TerrainCellPendingRequestTimeout.Context"/>).
        /// </summary>
        public ulong Context { get; set; }
        public List<CellRequest> Cells { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Context = reader.ReadU64();
            Cells = new List<CellRequest>();
            uint count = reader.ReadU32();
            for (uint i = 0; i < count; i++)
            {
                var cell = new CellRequest { CellId = reader.ReadU64() };
                for (int layer = 0; layer < cell.LayerVersions.Length; layer++)
                    cell.LayerVersions[layer] = reader.ReadU32();
                Cells.Add(cell);
            }
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Context);
            writer.WriteU32((uint)Cells.Count);
            foreach (CellRequest cell in Cells)
            {
                writer.WriteU64(cell.CellId);
                for (int layer = 0; layer < cell.LayerVersions.Length; layer++)
                    writer.WriteU32(cell.LayerVersions[layer]);
            }
        }
    }
}
