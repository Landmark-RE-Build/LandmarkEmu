// TemplateCommon::PropData: one prop of a design or a clipboard (rewrite Phase 4 lane L7; the layout
// Game/Construction/BuildingClipboard.WritePropData wrote by hand). TemplateBase 0xF0 and VoxelConstructionBase 0xF4
// both carry it; both families are this lane's, so it lives next to the design messages.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TemplateCommon::PropData [P] (0.695 writer FUN_1430afea0, reader FUN_142f09280; fields in the building system
    /// notes). Layout: <c>{u64, u32 name text, u32 prop definition, f32 × 3 offset (m), f32 × 4 rotation, f32 × 3 scale,
    /// u32 n × 16 bytes, u64, u64, u32, u32 n × 20 bytes, u32 tint (art tint id), str name, str text, u32 × 3}</c>. The
    /// server fills the prop, its place and its tint, name and text; every other field it always wrote as 0 (the lists
    /// empty) [?: their meaning is open].
    /// </summary>
    public sealed class TemplatePropData : IZoneRecord
    {
        /// <summary>The smallest entry (every list empty, both strings empty): the list reads' count check.</summary>
        public const uint MinimumSize = 8 + 4 + 4 + 10 * 4 + 4 + 8 + 8 + 4 + 4 + 4 + 4 + 4 + 3 * 4;

        public ulong Unknown0 { get; set; }
        /// <summary>The prop's name text id.</summary>
        public uint NameId { get; set; }
        /// <summary>The prop definition.</summary>
        public uint PropId { get; set; }
        /// <summary>Offset from the design's grid point 0, in metres.</summary>
        public System.Numerics.Vector3 Offset { get; set; }
        public System.Numerics.Vector4 Rotation { get; set; }
        public System.Numerics.Vector3 Scale { get; set; }
        /// <summary>The list of 16-byte records (always empty) [?], each read as two u64.</summary>
        public List<(ulong A, ulong B)> Unknown16 { get; set; } = new();
        public ulong Unknown1 { get; set; }
        public ulong Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        /// <summary>The list of 20-byte records (always empty) [?], each read as two u64 and a u32.</summary>
        public List<(ulong A, ulong B, uint C)> Unknown20 { get; set; } = new();
        /// <summary>The art tint id.</summary>
        public uint TintId { get; set; }
        public string Name { get; set; } = "";
        public string Text { get; set; } = "";
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU64();
            NameId = reader.ReadU32();
            PropId = reader.ReadU32();
            Offset = new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Rotation = new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Scale = new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Unknown16 = reader.ReadList(r => (r.ReadU64(), r.ReadU64()), 16);
            Unknown1 = reader.ReadU64();
            Unknown2 = reader.ReadU64();
            Unknown3 = reader.ReadU32();
            Unknown20 = reader.ReadList(r => (r.ReadU64(), r.ReadU64(), r.ReadU32()), 20);
            TintId = reader.ReadU32();
            Name = reader.ReadStr();
            Text = reader.ReadStr();
            Unknown4 = reader.ReadU32();
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Unknown0);
            writer.WriteU32(NameId);
            writer.WriteU32(PropId);
            foreach (float f in new[] { Offset.X, Offset.Y, Offset.Z, Rotation.X, Rotation.Y, Rotation.Z, Rotation.W, Scale.X, Scale.Y, Scale.Z })
                writer.WriteF32(f);
            writer.WriteList(Unknown16, (w, e) =>
            {
                w.WriteU64(e.A);
                w.WriteU64(e.B);
            });
            writer.WriteU64(Unknown1);
            writer.WriteU64(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteList(Unknown20, (w, e) =>
            {
                w.WriteU64(e.A);
                w.WriteU64(e.B);
                w.WriteU32(e.C);
            });
            writer.WriteU32(TintId);
            writer.WriteStr(Name);
            writer.WriteStr(Text);
            writer.WriteU32(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteU32(Unknown6);
        }
    }
}
