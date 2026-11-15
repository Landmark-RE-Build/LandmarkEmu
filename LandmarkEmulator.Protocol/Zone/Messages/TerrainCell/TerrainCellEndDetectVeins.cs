// TerrainCell 0xEC sub 0x11 (S→C): the end of one ore vein overlay (rewrite Phase 4 lane L7; the layout
// Game/Terrain/VeinOverlay.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketEndDetectVeins, 0xEC sub 0x11 (u32 sub), S→C [P]. Layout: <c>{u32 overlay}</c>: removes one
    /// overlay's vein effects (Game/Terrain/VeinOverlay.End).
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.EndDetectVeins, Direction.ToClient)]
    public sealed class TerrainCellEndDetectVeins : ZoneMessage
    {
        public uint Overlay { get; set; }

        public override void Read(GamePacketReader reader) => Overlay = reader.ReadU32();
        public override void Write(GamePacketWriter writer) => writer.WriteU32(Overlay);
    }
}
