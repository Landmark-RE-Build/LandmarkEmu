// TerrainCell 0xEC sub 2 (C→S): a cell request the client gave up on (rewrite Phase 4 lane L7: the new-form model;
// until then a legacy reader of the enum value TerrainCellPendingRequestTimeout).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCell ClientPendingRequestTimeout, 0xEC sub 2 (u32 sub), C→S [P] (client FUN_1430aca10): a cell request
    /// got no answer within the client's 3 seconds ("VoxelClient - Removing pending cell callback for sticking around
    /// longer than 3 seconds"). Layout: <c>{u64 context (the value the cell request carries, DAT_1453743d8), u64
    /// cell}</c>. Network/Handlers/Terrain/TerrainHandler answers the cell again unless it was sent recently.
    /// <para>Strict, as the server always read it: a short body throws and the dispatcher drops it; trailing bytes are
    /// not read (the dispatcher's trailing-bytes warning, as on the legacy path).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.PendingRequestTimeout, Direction.ToServer)]
    public sealed class TerrainCellPendingRequestTimeout : ZoneMessage
    {
        public ulong Context { get; set; }
        public ulong CellId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Context = reader.ReadU64();
            CellId = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Context);
            writer.WriteU64(CellId);
        }
    }
}
