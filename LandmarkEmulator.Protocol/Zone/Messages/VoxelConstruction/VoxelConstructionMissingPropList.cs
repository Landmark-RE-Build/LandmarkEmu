// VoxelConstructionBase 0xF4 sub 9 (S→C): pasted props the player did not have (rewrite Phase 4 lane L7; the layout
// Game/Construction/BuildingClipboard.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelConstructionPacketMissingPropList, 0xF4 sub 9, S→C [P]. Layout: <c>{u32 n × u32 name id, u32 n × i32
    /// count}</c>, two lists of the same length: the props of a paste that were skipped because the player had too few,
    /// by name, and how many of each (Game/Construction/BuildingClipboard, after a paste).
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.MissingPropList, Direction.ToClient)]
    public sealed class VoxelConstructionMissingPropList : ZoneMessage
    {
        /// <summary>The skipped props' name string ids.</summary>
        public List<uint> NameIds { get; set; } = new();
        /// <summary>How many of each were skipped (same order as <see cref="NameIds"/>).</summary>
        public List<int> Counts { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            NameIds = reader.ReadList(r => r.ReadU32(), 4);
            Counts = reader.ReadList(r => r.ReadI32(), 4);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteList(NameIds, (w, name) => w.WriteU32(name));
            writer.WriteList(Counts, (w, n) => w.WriteI32(n));
        }
    }
}
