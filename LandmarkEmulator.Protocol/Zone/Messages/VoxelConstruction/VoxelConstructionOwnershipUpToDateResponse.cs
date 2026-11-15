// VoxelConstructionBase 0xF4 sub 0x16 (S→C): Voxel Vision cells whose ownership the client holds already (rewrite
// Phase 4 lane L7; the layout Game/Terrain/ZoneTerrain.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelConstructionPacketOwnershipUpToDateResponse, 0xF4 sub 0x16, S→C [P]. Layout: <c>{u32 n × u64 cell}</c>: the
    /// answer to the Voxel Vision ClientOwnershipRequest (sub 4) for the cells whose ownership version the client
    /// already has (Game/Terrain/ZoneTerrain, the ownership query); the others get
    /// <see cref="VoxelConstructionOwnershipDataResponse"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.OwnershipUpToDateResponse, Direction.ToClient)]
    public sealed class VoxelConstructionOwnershipUpToDateResponse : ZoneMessage
    {
        public List<ulong> CellIds { get; set; } = new();

        public override void Read(GamePacketReader reader) => CellIds = reader.ReadList(r => r.ReadU64(), 8);

        public override void Write(GamePacketWriter writer) => writer.WriteList(CellIds, (w, cell) => w.WriteU64(cell));
    }
}
