// VoxelConstructionBase 0xF4 sub 8 (S→C): pasted props the player has no recipe for (rewrite Phase 4 lane L7; the
// layout Game/Construction/BuildingClipboard.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelConstructionPacketUnknownPropList, 0xF4 sub 8, S→C [P]. Layout: <c>{u32 n × {u32 prop, u32 name id,
    /// i32 count}}</c> (<see cref="VoxelConstructionUnknownProp"/>): the props of a paste that were not placed because
    /// the player does not know their recipe, with how many of each (Game/Construction/BuildingClipboard, after a paste).
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.UnknownPropList, Direction.ToClient)]
    public sealed class VoxelConstructionUnknownPropList : ZoneMessage
    {
        public List<VoxelConstructionUnknownProp> Props { get; set; } = new();

        public override void Read(GamePacketReader reader)
            => Props = reader.ReadRecords<VoxelConstructionUnknownProp>(VoxelConstructionUnknownProp.MinimumSize);

        public override void Write(GamePacketWriter writer) => writer.WriteRecords(Props);
    }
}
