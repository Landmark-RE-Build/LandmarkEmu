// One prop of the paste's unknown-recipe list, VoxelConstructionBase 0xF4 sub 8 (rewrite Phase 4 lane L7; a record of
// this family only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>One entry of <see cref="VoxelConstructionUnknownPropList"/>: <c>{u32 prop, u32 name id, i32 count}</c>.</summary>
    public sealed class VoxelConstructionUnknownProp : IZoneRecord
    {
        /// <summary>The fixed size of one entry (the list read's count check).</summary>
        public const uint MinimumSize = 12;

        public uint PropId { get; set; }
        /// <summary>The prop's name string id.</summary>
        public uint NameId { get; set; }
        public int Count { get; set; }

        public void Read(GamePacketReader reader)
        {
            PropId = reader.ReadU32();
            NameId = reader.ReadU32();
            Count = reader.ReadI32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(PropId);
            writer.WriteU32(NameId);
            writer.WriteI32(Count);
        }
    }
}
