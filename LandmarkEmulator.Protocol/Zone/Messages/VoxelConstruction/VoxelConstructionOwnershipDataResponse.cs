// VoxelConstructionBase 0xF4 sub 0x17 (S→C): one cell's voxel ownership for Voxel Vision (rewrite Phase 4 lane L7;
// the layout Game/Terrain/ZoneTerrain.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelConstructionPacketOwnershipDataResponse (EnvOwnershipDataResponse), 0xF4 sub 0x17, S→C [P]. Layout:
    /// <c>{u64, u64 cell, u32 length + packed owner grid, u32 n × str builder name, u32 n × u64 builder, i32,
    /// u32 version}</c>. The grid (TerrainStore.Pack of the cell's per-voxel owner indexes) is empty for a cell nobody
    /// built in; the name and guid lists start with index 0, nobody (an empty name and guid 0). The first u64 and the
    /// i32 are always 0 [?] (Game/Terrain/ZoneTerrain.BuildOwnershipData).
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.OwnershipDataResponse, Direction.ToClient)]
    public sealed class VoxelConstructionOwnershipDataResponse : ZoneMessage
    {
        /// <summary>Always 0 [?].</summary>
        public ulong Unknown1 { get; set; }
        public ulong CellId { get; set; }
        /// <summary>The packed per-voxel owner grid (empty: nobody built in the cell).</summary>
        public byte[] Grid { get; set; } = Array.Empty<byte>();
        /// <summary>The builders' names by owner index; index 0 is nobody (empty).</summary>
        public List<string> Names { get; set; } = new();
        /// <summary>The builders' guids by owner index; index 0 is nobody (0).</summary>
        public List<ulong> Owners { get; set; } = new();
        /// <summary>Always 0 [?].</summary>
        public int Unknown2 { get; set; }
        /// <summary>The cell's ownership version (what the client sends back in its next request).</summary>
        public uint Version { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Unknown1 = reader.ReadU64();
            CellId = reader.ReadU64();
            Grid = reader.ReadBytes(reader.ReadU32());
            Names = reader.ReadList(r => r.ReadStr(), 4);
            Owners = reader.ReadList(r => r.ReadU64(), 8);
            Unknown2 = reader.ReadI32();
            Version = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Unknown1);
            writer.WriteU64(CellId);
            writer.WriteU32((uint)Grid.Length);
            writer.WriteBytes(Grid);
            writer.WriteList(Names, (w, name) => w.WriteStr(name));
            writer.WriteList(Owners, (w, owner) => w.WriteU64(owner));
            writer.WriteI32(Unknown2);
            writer.WriteU32(Version);
        }
    }
}
