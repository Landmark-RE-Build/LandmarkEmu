// TemplateBase 0xF0 sub 5 (S→C): a design's voxels, props and screenshots (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelDataResponse, 0xF0 sub 5, S→C [P] (0.695 reader FUN_1430fff20; the client fills its design cache with it and
    /// builds its paste clipboard and the preview mesh from it, FUN_1430671e0). Layout: <c>{u64 first, TemplateBasicData,
    /// cell list, u32 n × PropData, u32 n × {u32 length, JPEG}, bool screenshots asked for}</c>.
    /// <para>The cell list is the design's block list as stored, counted from the design's lowest cell (0, 0, 0):
    /// <c>u32 n × <see cref="TemplateCellEntry"/></c>. The screenshots are sent only when the request asked for them:
    /// large / small pairs in index order (Game/Construction/Templates.SendVoxelData).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.VoxelDataResponse, Direction.ToClient)]
    public sealed class TemplateVoxelDataResponse : ZoneMessage
    {
        /// <summary>The request's first u64, sent back.</summary>
        public ulong First { get; set; }
        public TemplateBasicData Design { get; set; } = new();
        public List<TemplateCellEntry> Cells { get; set; } = new();
        public List<TemplatePropData> Props { get; set; } = new();
        /// <summary>The screenshots (JPEG), large / small pairs.</summary>
        public List<byte[]> Images { get; set; } = new();
        /// <summary>The screenshots were asked for.</summary>
        public bool ImagesAskedFor { get; set; }

        public override void Read(GamePacketReader reader)
        {
            First = reader.ReadU64();
            Design = reader.ReadRecord<TemplateBasicData>();
            Cells = reader.ReadRecords<TemplateCellEntry>(TemplateCellEntry.MinimumSize);
            Props = reader.ReadRecords<TemplatePropData>(TemplatePropData.MinimumSize);
            Images = reader.ReadList(r => r.ReadBytes(r.ReadU32()), 4);
            ImagesAskedFor = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(First);
            writer.WriteRecord(Design);
            writer.WriteRecords(Cells);
            writer.WriteRecords(Props);
            writer.WriteList(Images, (w, jpeg) =>
            {
                w.WriteU32((uint)jpeg.Length);
                w.WriteBytes(jpeg);
            });
            writer.WriteBool(ImagesAskedFor);
        }
    }
}
