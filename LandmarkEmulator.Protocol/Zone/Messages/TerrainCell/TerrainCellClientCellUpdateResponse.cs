// TerrainCell 0xEC sub 3 (S→C): the answer for each cell of an edit (rewrite Phase 4 lane L7; the layout
// Game/Construction/Building.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketClientCellUpdateResponse, 0xEC sub 3 (u32 sub), S→C [P] (0.695 reader FUN_14309bcc0). Layout:
    /// <c>{u64 cell, bool ok, str error}</c>. The client keeps each edited cell pending until it hears this (VoxelFarm
    /// core +0x5a60); without it the request times out ~50 s later (PendingRequestTimeout). When ok is false the string
    /// is shown as an alert, so the server answers ok to refusals too and leaves the message to the VoxelConstruction
    /// Response (sub 7) (Game/Construction/Building.SendCellResponses).
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.ClientCellUpdateResponse, Direction.ToClient)]
    public sealed class TerrainCellClientCellUpdateResponse : ZoneMessage
    {
        public ulong CellId { get; set; }
        public bool Ok { get; set; }
        /// <summary>The alert the client shows when <see cref="Ok"/> is false.</summary>
        public string Error { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            CellId = reader.ReadU64();
            Ok = reader.ReadBool();
            Error = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(CellId);
            writer.WriteBool(Ok);
            writer.WriteStr(Error);
        }
    }
}
