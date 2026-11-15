// TerrainCell 0xEC sub 5 (S→C): the server's copy of terrain cells (rewrite Phase 4 lane L7; the body is the one the
// Environment Server builds, carried as bytes).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketCellsUpdate, 0xEC sub 5 (u32 sub), S→C [P] (0.695 reader FUN_1431464f0; the cell layout is in
    /// docs/terrain.md and Parser/TerrainCel2Packer.cs): the cells' layers as the server holds them, sent for a cell
    /// request, after an edit to the players near it, and to undo a refused local edit.
    /// <para>The model carries the body the Environment Server builds (EnvServer.Core TerrainStore / the remote
    /// service: <see cref="Body"/>, the bytes after the u32 sub), not the decoded cells, as the server always sent it.
    /// The service builds its bodies with the sub's high half first (the legacy enum form):
    /// <see cref="OfLegacyBody"/> takes those two bytes off.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.CellsUpdate, Direction.ToClient)]
    public sealed class TerrainCellCellsUpdate : ZoneMessage
    {
        /// <summary>The cells' bytes (everything after the u32 sub).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        /// <summary>The model of a body the Environment Server built with the sub's high half (2 zero bytes) first.</summary>
        public static TerrainCellCellsUpdate OfLegacyBody(byte[] legacyBody)
            => new() { Body = TerrainCellBodies.WithoutHighHalf(legacyBody) };

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();
        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}
