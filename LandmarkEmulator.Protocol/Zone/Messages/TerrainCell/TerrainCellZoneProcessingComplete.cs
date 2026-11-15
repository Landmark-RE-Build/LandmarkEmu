// TerrainCell 0xEC sub 0xC (S→C): a block event's processing is done (rewrite Phase 4 lane L7; EnvServer.Core
// TerrainStore.BuildProcessingComplete writes the same layout with the sub's high half first).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketZoneProcessingComplete, 0xEC sub 0xC (u32 sub), S→C [P]. Layout: <c>{u64 transaction}</c>, the
    /// block event (<see cref="TerrainCellCellBlockDamage"/>) the zone has finished. Only the dev commands send it
    /// (Game/Operations/DevCommands.Debug "livecell", "blockdmg").
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.ZoneProcessingComplete, Direction.ToClient)]
    public sealed class TerrainCellZoneProcessingComplete : ZoneMessage
    {
        public ulong Transaction { get; set; }

        public override void Read(GamePacketReader reader) => Transaction = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Transaction);
    }
}
