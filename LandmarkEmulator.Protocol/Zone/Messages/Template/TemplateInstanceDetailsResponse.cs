// TemplateBase 0xF0 sub 0x13 (S→C): a placed Player Studio design's details (rewrite Phase 4 lane L7; the layout
// Game/Construction/TemplateInstances.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EnvironmentInstanceDetailsResponse, 0xF0 sub 0x13, S→C [P layout] (0.695 dispatcher FUN_14310bbf0 case 0x11,
    /// consumer FUN_14310b940). Layout: <c>{u64, instance {u64 instance guid, u64 template guid, u64, region {u64 cell,
    /// u32 × 3 voxel offset, u32 × 3 size}, u32, u64, str, bool}, TemplateBasicData, u32 n × u64 cells, n × PropData}</c>.
    /// <para>The instance is FUN_1430ff920's: the template guid is the key FUN_1431109c0 finds the design by; the region
    /// (FUN_1430ff0c0) is the cells FUN_143537cc0 lists to count and light up the voxels. [I] fields the client reads but
    /// nothing shows: the third u64 is the placer, the u32 0, the next u64 when it was placed (Unix seconds), the string
    /// "" and the bool false. The u64 first (+0x18) is not read by the consumer (0). The consumer files the design in its
    /// template cache (+0x28, not the player's Designs list +0x58). The prop list is empty (its count is an i32 in the
    /// client's reader; the server writes 0).</para>
    /// <para>The answer to Voxel Vision's GetInstanceDetailsRequest for a placed design it found in a site's cells
    /// (Game/Construction/TemplateInstances.SendDetails); an unknown guid is not answered.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.InstanceDetailsResponse, Direction.ToClient)]
    public sealed class TemplateInstanceDetailsResponse : ZoneMessage
    {
        /// <summary>+0x18, not read by the consumer (0).</summary>
        public ulong Unknown0 { get; set; }
        public ulong Instance { get; set; }
        public ulong TemplateGuid { get; set; }
        public ulong PlacedBy { get; set; }
        /// <summary>The region's first cell.</summary>
        public ulong Cell { get; set; }
        public uint X { get; set; }
        public uint Y { get; set; }
        public uint Z { get; set; }
        public uint SizeX { get; set; }
        public uint SizeY { get; set; }
        public uint SizeZ { get; set; }
        /// <summary>The u32 after the region (0) [I].</summary>
        public uint Unknown1 { get; set; }
        /// <summary>When it was placed (Unix seconds) [I].</summary>
        public ulong PlacedAt { get; set; }
        /// <summary>The string (always "") [I].</summary>
        public string Unknown2 { get; set; } = "";
        /// <summary>The bool (always false) [I].</summary>
        public bool Unknown3 { get; set; }
        public TemplateBasicData Design { get; set; } = new();
        /// <summary>The cells under the design.</summary>
        public List<ulong> Cells { get; set; } = new();
        public List<TemplatePropData> Props { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU64();
            Instance = reader.ReadU64();
            TemplateGuid = reader.ReadU64();
            PlacedBy = reader.ReadU64();
            Cell = reader.ReadU64();
            X = reader.ReadU32();
            Y = reader.ReadU32();
            Z = reader.ReadU32();
            SizeX = reader.ReadU32();
            SizeY = reader.ReadU32();
            SizeZ = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            PlacedAt = reader.ReadU64();
            Unknown2 = reader.ReadStr();
            Unknown3 = reader.ReadBool();
            Design = reader.ReadRecord<TemplateBasicData>();
            Cells = reader.ReadList(r => r.ReadU64(), 8);
            Props = reader.ReadRecords<TemplatePropData>(TemplatePropData.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Unknown0);
            writer.WriteU64(Instance);
            writer.WriteU64(TemplateGuid);
            writer.WriteU64(PlacedBy);
            writer.WriteU64(Cell);
            writer.WriteU32(X);
            writer.WriteU32(Y);
            writer.WriteU32(Z);
            writer.WriteU32(SizeX);
            writer.WriteU32(SizeY);
            writer.WriteU32(SizeZ);
            writer.WriteU32(Unknown1);
            writer.WriteU64(PlacedAt);
            writer.WriteStr(Unknown2);
            writer.WriteBool(Unknown3);
            writer.WriteRecord(Design);
            writer.WriteList(Cells, (w, c) => w.WriteU64(c));
            writer.WriteRecords(Props);
        }
    }
}
