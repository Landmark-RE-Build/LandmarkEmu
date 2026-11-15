// VoxelConstructionBase 0xF4 sub 6 (S→C): the player's clipboard after a copy (rewrite Phase 4 lane L7; the layout
// Game/Construction/BuildingClipboard.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClipboardData, 0xF4 sub 6, S→C [P]: the answer to a Copy (ClientSelectionAreaRequest 2 with the copy action).
    /// Layout: <c>{u32 n × PropData, u32 n × {u16 material, u32 count}, cell list (u32 n × <see cref="TemplateCellEntry"/>),
    /// u32 × 3 size, u32, bool has blocks}</c>. The client loads the props into its paste clipboard (0.695 FUN_1430b7b10 →
    /// FUN_143ad8170), shows them in the preview and sends them back with the paste. The cell list is the copy request's
    /// own block list, sent back as the client wrote it; the materials are the solid voxels of the box per material
    /// (Game/Construction/BuildingClipboard.Copy).
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.ClipboardData, Direction.ToClient)]
    public sealed class VoxelConstructionClipboardData : ZoneMessage
    {
        /// <summary>The placed props in the box (measured from the clipboard's grid point 0).</summary>
        public List<TemplatePropData> Props { get; set; } = new();
        /// <summary>The solid voxels per material.</summary>
        public List<(ushort Material, uint Count)> Materials { get; set; } = new();
        /// <summary>The request's block list.</summary>
        public List<TemplateCellEntry> Cells { get; set; } = new();
        public uint SizeX { get; set; }
        public uint SizeY { get; set; }
        public uint SizeZ { get; set; }
        /// <summary>The u32 after the size (0) [?].</summary>
        public uint Unknown0 { get; set; }
        /// <summary>The request listed at least one block.</summary>
        public bool HasBlocks { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Props = reader.ReadRecords<TemplatePropData>(TemplatePropData.MinimumSize);
            Materials = reader.ReadList(r => (r.ReadU16(), r.ReadU32()), 6);
            Cells = reader.ReadRecords<TemplateCellEntry>(TemplateCellEntry.MinimumSize);
            SizeX = reader.ReadU32();
            SizeY = reader.ReadU32();
            SizeZ = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            HasBlocks = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Props);
            writer.WriteList(Materials, (w, m) =>
            {
                w.WriteU16(m.Material);
                w.WriteU32(m.Count);
            });
            writer.WriteRecords(Cells);
            writer.WriteU32(SizeX);
            writer.WriteU32(SizeY);
            writer.WriteU32(SizeZ);
            writer.WriteU32(Unknown0);
            writer.WriteBool(HasBlocks);
        }
    }
}
