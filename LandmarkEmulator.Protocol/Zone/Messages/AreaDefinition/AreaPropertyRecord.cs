// AreaDefinition 0xEA: one property of an area, a record of the area records (rewrite Phase 4 lane L6; it was part of
// AreaDefinitionMessages.cs, the family's first models).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One property of an area (AreaPropertyDefinition, 0x120 bytes; reader FUN_1432f7bb0). The columns match
    /// AreaProperties.txt (ID, AREA_DEFINITION_ID, TYPE_ID, PROPERTY_INDEX, INT / FLOAT / STRING params, EDITABLE_PROPERTY
    /// names); the client data source Design.TriggerVolumePropertyTypes.&lt;type&gt; fills "Int" params at +0x18 + 4n,
    /// "Float" at +0x50 + 4n and "String" at (n + 5) × 0x18 (FUN_1431ae820). Kept as sent so a round trip loses nothing.
    /// Layout: <c>{u32 id, u32 area definition, u32 type, u32 index, 9 × i32, 2 × u64, 9 × f32, 6 × str}</c>; a string
    /// longer than <see cref="AreaDefinitionRecord.MaxStringBytes"/> is a malformed packet (the read throws).
    /// </summary>
    public sealed class AreaPropertyRecord : IZoneRecord
    {
        /// <summary>AreaPropertyDataBlank (FUN_143db3530): the property the Area Tool gives its own local copy.</summary>
        public const uint TypeBlank = 19;

        public uint Id { get; set; }
        public uint AreaDefinitionId { get; set; }
        public uint Type { get; set; }
        public uint Index { get; set; }
        public int[] Ints { get; set; } = new int[9];
        public ulong[] Guids { get; set; } = new ulong[2];
        public float[] Floats { get; set; } = new float[9];
        /// <summary>Three string parameters, then three editable property names.</summary>
        public string[] Strings { get; set; } = { "", "", "", "", "", "" };

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            AreaDefinitionId = reader.ReadU32();
            Type = reader.ReadU32();
            Index = reader.ReadU32();
            for (int i = 0; i < Ints.Length; i++)
                Ints[i] = reader.ReadI32();
            for (int i = 0; i < Guids.Length; i++)
                Guids[i] = reader.ReadU64();
            for (int i = 0; i < Floats.Length; i++)
                Floats[i] = reader.ReadF32();
            for (int i = 0; i < Strings.Length; i++)
                Strings[i] = AreaDefinitionRecord.ReadBoundedString(reader);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteU32(AreaDefinitionId);
            writer.WriteU32(Type);
            writer.WriteU32(Index);
            foreach (int v in Ints)
                writer.WriteI32(v);
            foreach (ulong v in Guids)
                writer.WriteU64(v);
            foreach (float v in Floats)
                writer.WriteF32(v);
            foreach (string s in Strings)
                writer.WriteStr(s ?? "");
        }

        public AreaPropertyRecord Clone() => new()
        {
            Id = Id, AreaDefinitionId = AreaDefinitionId, Type = Type, Index = Index,
            Ints = (int[])Ints.Clone(), Guids = (ulong[])Guids.Clone(), Floats = (float[])Floats.Clone(),
            Strings = (string[])Strings.Clone()
        };
    }
}
