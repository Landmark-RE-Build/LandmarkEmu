// One cell of the Voxel Vision ownership request, VoxelConstructionBase 0xF4 sub 4 (rewrite Phase 4 lane L7; a record
// of this family only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One entry of <see cref="VoxelConstructionOwnershipRequest"/>: <c>{u64 cell, u32 version}</c>, a level-2 cell and
    /// the ownership version the client has cached for it (0xFFFFFFFF = none).
    /// </summary>
    public sealed class VoxelConstructionCellVersion : IZoneRecord
    {
        /// <summary>The fixed size of one entry.</summary>
        public const uint MinimumSize = 12;

        public ulong Cell { get; set; }
        public uint Version { get; set; }

        public void Read(GamePacketReader reader)
        {
            Cell = reader.ReadU64();
            Version = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Cell);
            writer.WriteU32(Version);
        }
    }
}
