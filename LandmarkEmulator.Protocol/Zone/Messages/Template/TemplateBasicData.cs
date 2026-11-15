// TemplateBasicData: the design record of TemplateBase 0xF0 (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs wrote by hand). A record of this family only, so it lives next to its messages.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TemplateBasicData [P] (0.695 reader FUN_143058180; Lua names from the code near "TemplateGUID"): one design as the
    /// Designs window, the paste cache and the instance details know it. Layout: <c>{u64 TemplateGUID, str name, u64,
    /// u64 AuthorPlayerGuid, u64 DateCreated, u64 DateAcquired, u32 IsOnMarketplace, u32 IsDesignerTemplate, 3 × u32
    /// dimensions, u32 n × {u16 material, u32 count} (VoxelCount), u32, u32, bool IsDefault, str AllTags, bool counts
    /// against storage, u32 name text, u32, u32 exported template id, bool own design, str AuthorName, u32 TemplateValue,
    /// bool ContestWinner, u32}</c>.
    /// <para>The reader notes list a PropData list (PropCount) and lists of 0x38- and 0x68-byte records between the
    /// material map and IsDefault; the server always wrote two u32 0 there (<see cref="Unknown1"/>,
    /// <see cref="Unknown2"/>), which the client reads as empty lists [?: which two they are, open lead U-DC1].</para>
    /// <para>The category rules: <see cref="IsDesignerTemplate"/> files the design by <see cref="ExportedTemplateId"/>
    /// (its ExportedTemplateCategoryMap row: 1119-1324 "Starter Castle", others "Collected"); otherwise
    /// <see cref="IsOnMarketplace"/> → Player Studio, <see cref="IsOwnWork"/> → Personal, else Collected. A designer
    /// design shows the text <see cref="NameId"/> (0.695 +0xe4; 0 shows "Daybreak Template (Invalid Name)").
    /// <see cref="TemplateValue"/> (+0x110) is the design's Player Studio minimum price.</para>
    /// </summary>
    public sealed class TemplateBasicData : IZoneRecord
    {
        public ulong Guid { get; set; }
        public string Name { get; set; } = "";
        /// <summary>The u64 after the name (0) [?].</summary>
        public ulong Unknown0 { get; set; }
        public ulong AuthorPlayerGuid { get; set; }
        /// <summary>Unix seconds.</summary>
        public ulong DateCreated { get; set; }
        /// <summary>Unix seconds.</summary>
        public ulong DateAcquired { get; set; }
        public uint IsOnMarketplace { get; set; }
        public uint IsDesignerTemplate { get; set; }
        public uint SizeX { get; set; }
        public uint SizeY { get; set; }
        public uint SizeZ { get; set; }
        /// <summary>The voxels per material (the window's voxel count).</summary>
        public List<(ushort Material, uint Count)> Materials { get; set; } = new();
        /// <summary>The first of the two list counts after the materials (0) [?].</summary>
        public uint Unknown1 { get; set; }
        /// <summary>The second of the two list counts after the materials (0) [?].</summary>
        public uint Unknown2 { get; set; }
        public bool IsDefault { get; set; }
        public string Tags { get; set; } = "";
        /// <summary>Counts against the design storage limit (the window's "free" column).</summary>
        public bool CountsAgainstStorage { get; set; }
        /// <summary>A designer design's shown name (text id; 0.695 +0xe4, 0.589 +0xfc).</summary>
        public uint NameId { get; set; }
        /// <summary>+0xe8 (0), meaning unknown (open lead U-DC1).</summary>
        public uint Unknown3 { get; set; }
        /// <summary>+0xec: the exported template id, read only when <see cref="IsDesignerTemplate"/> != 0.</summary>
        public uint ExportedTemplateId { get; set; }
        /// <summary>+0xf4: the player's own design (Personal category; false: Collected).</summary>
        public bool IsOwnWork { get; set; }
        public string AuthorName { get; set; } = "";
        public uint TemplateValue { get; set; }
        public bool ContestWinner { get; set; }
        /// <summary>The last u32 (0) [?].</summary>
        public uint Unknown4 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadStr();
            Unknown0 = reader.ReadU64();
            AuthorPlayerGuid = reader.ReadU64();
            DateCreated = reader.ReadU64();
            DateAcquired = reader.ReadU64();
            IsOnMarketplace = reader.ReadU32();
            IsDesignerTemplate = reader.ReadU32();
            SizeX = reader.ReadU32();
            SizeY = reader.ReadU32();
            SizeZ = reader.ReadU32();
            Materials = reader.ReadList(r => (r.ReadU16(), r.ReadU32()), 6);
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            IsDefault = reader.ReadBool();
            Tags = reader.ReadStr();
            CountsAgainstStorage = reader.ReadBool();
            NameId = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            ExportedTemplateId = reader.ReadU32();
            IsOwnWork = reader.ReadBool();
            AuthorName = reader.ReadStr();
            TemplateValue = reader.ReadU32();
            ContestWinner = reader.ReadBool();
            Unknown4 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Name);
            writer.WriteU64(Unknown0);
            writer.WriteU64(AuthorPlayerGuid);
            writer.WriteU64(DateCreated);
            writer.WriteU64(DateAcquired);
            writer.WriteU32(IsOnMarketplace);
            writer.WriteU32(IsDesignerTemplate);
            writer.WriteU32(SizeX);
            writer.WriteU32(SizeY);
            writer.WriteU32(SizeZ);
            writer.WriteList(Materials, (w, m) =>
            {
                w.WriteU16(m.Material);
                w.WriteU32(m.Count);
            });
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteBool(IsDefault);
            writer.WriteStr(Tags);
            writer.WriteBool(CountsAgainstStorage);
            writer.WriteU32(NameId);
            writer.WriteU32(Unknown3);
            writer.WriteU32(ExportedTemplateId);
            writer.WriteBool(IsOwnWork);
            writer.WriteStr(AuthorName);
            writer.WriteU32(TemplateValue);
            writer.WriteBool(ContestWinner);
            writer.WriteU32(Unknown4);
        }
    }
}
