// AreaDefinition 0xEA: one area, the record the family's messages carry (rewrite Phase 4 lane L6; it was part of
// AreaDefinitionMessages.cs, the family's first models).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// An area (AreaDefinition, 0x88 bytes in the client; reader FUN_1432f76a0, constructor FUN_143db7d80): an area guid,
    /// a name, its shapes and its properties. The client's data-table loader of the same struct (FUN_143db8c80,
    /// GlobalAreas.txt / Areas.txt) names most fields by their column: ID +0x08, DESCRIPTION +0x18, DATASET_ID +0x30,
    /// IS_GLOBAL +0x34, SCRIPT_EVENT_ON_ENTER_ID +0x3c, SCRIPT_EVENT_ON_EXIT_ID +0x40, SCRIPT_EVENT_ON_ENTER_NPC_ID +0x44,
    /// SCRIPT_EVENT_ON_EXIT_NPC_ID +0x48, PERIODIC_INTERVAL +0x80 (not on the wire) [P]. Areas made in play (the Area
    /// Tool's, the server's) carry 0 / false in all of them, which is what the server sends.
    /// <para>Layout: <c>{u32 definition, u64 guid, str name, u32 data set, bool global, bool, u32, u32 n ×
    /// <see cref="AreaShapeRecord"/>, u32 n × <see cref="AreaPropertyRecord"/>, u32 × 4 script events}</c>. Read strictly,
    /// as the server always read it: a name longer than <see cref="MaxStringBytes"/> or more than
    /// <see cref="MaxShapes"/> / <see cref="MaxProperties"/> entries is a malformed packet (InvalidOperationException).
    /// The same bytes are the stored area (<c>world_area.data</c>, <see cref="ToBytes"/> / <see cref="FromBytes"/>).</para>
    /// </summary>
    public sealed class AreaDefinitionRecord : IZoneRecord
    {
        /// <summary>Longest string accepted from a client (names, property strings).</summary>
        public const int MaxStringBytes = 256;
        /// <summary>Most shapes / properties accepted in one record from a client.</summary>
        public const int MaxShapes = 16, MaxProperties = 16;

        /// <summary>+0x08 static definition id (data-table areas); 0 for areas made in play.</summary>
        public uint DefinitionId { get; set; }
        /// <summary>+0x10 the area guid (0 = none).</summary>
        public ulong Guid { get; set; }
        /// <summary>+0x18 name.</summary>
        public string Name { get; set; } = "";
        /// <summary>+0x30 DATASET_ID [P]: the data set the area belongs to (the packet header's data set; 0).</summary>
        public uint DataSetId { get; set; }
        /// <summary>+0x34 IS_GLOBAL [P] (the constructor's argument; false from the tool).</summary>
        public bool IsGlobal { get; set; }
        /// <summary>
        /// +0x35 a flag the constructor sets to 1 and +0x38 a u32 it sets to 0: client stores them, never read [P within
        /// the area code: only the reader, the constructors (FUN_143db7d80, FUN_143db7e00) and the copies (FUN_143db80d0,
        /// FUN_143db8810) touch them; same scan as <see cref="AreaShapeRecord.Slot5C"/>]. Sent as the constructor's values.
        /// </summary>
        public bool Slot35 { get; set; } = true;
        public uint Slot38 { get; set; }
        public List<AreaShapeRecord> Shapes { get; set; } = new();
        public List<AreaPropertyRecord> Properties { get; set; } = new();
        /// <summary>
        /// +0x3C / +0x40 / +0x44 / +0x48 the script events run when a player enters / leaves and an NPC enters / leaves
        /// (SCRIPT_EVENT_ON_ENTER_ID, _ON_EXIT_ID, _ON_ENTER_NPC_ID, _ON_EXIT_NPC_ID) [P names]; 0 = none.
        /// </summary>
        public uint ScriptEventOnEnterId { get; set; }
        public uint ScriptEventOnExitId { get; set; }
        public uint ScriptEventOnEnterNpcId { get; set; }
        public uint ScriptEventOnExitNpcId { get; set; }

        /// <summary>A string no longer than <see cref="MaxStringBytes"/> (a longer one is a malformed packet).</summary>
        internal static string ReadBoundedString(GamePacketReader reader)
        {
            uint length = reader.ReadU32();
            if (length > MaxStringBytes)
                throw new InvalidOperationException($"Area string of {length} bytes.");
            return length == 0 ? "" : System.Text.Encoding.UTF8.GetString(reader.ReadBytes(length));
        }

        public void Read(GamePacketReader reader)
        {
            DefinitionId = reader.ReadU32();
            Guid = reader.ReadU64();
            Name = ReadBoundedString(reader);
            DataSetId = reader.ReadU32();
            IsGlobal = reader.ReadBool();
            Slot35 = reader.ReadBool();
            Slot38 = reader.ReadU32();
            Shapes = new List<AreaShapeRecord>();
            uint shapes = reader.ReadU32();
            if (shapes > MaxShapes)
                throw new InvalidOperationException($"Area with {shapes} shapes.");
            for (uint i = 0; i < shapes; i++)
                Shapes.Add(reader.ReadRecord<AreaShapeRecord>());
            Properties = new List<AreaPropertyRecord>();
            uint properties = reader.ReadU32();
            if (properties > MaxProperties)
                throw new InvalidOperationException($"Area with {properties} properties.");
            for (uint i = 0; i < properties; i++)
                Properties.Add(reader.ReadRecord<AreaPropertyRecord>());
            ScriptEventOnEnterId = reader.ReadU32();
            ScriptEventOnExitId = reader.ReadU32();
            ScriptEventOnEnterNpcId = reader.ReadU32();
            ScriptEventOnExitNpcId = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(DefinitionId);
            writer.WriteU64(Guid);
            writer.WriteStr(Name ?? "");
            writer.WriteU32(DataSetId);
            writer.WriteBool(IsGlobal);
            writer.WriteBool(Slot35);
            writer.WriteU32(Slot38);
            writer.WriteRecords(Shapes);
            writer.WriteRecords(Properties);
            writer.WriteU32(ScriptEventOnEnterId);
            writer.WriteU32(ScriptEventOnExitId);
            writer.WriteU32(ScriptEventOnEnterNpcId);
            writer.WriteU32(ScriptEventOnExitNpcId);
        }

        /// <summary>The record alone, as stored in the database (<c>world_area.data</c>).</summary>
        public byte[] ToBytes() => GamePacketWriter.Build(Write);

        public static AreaDefinitionRecord FromBytes(byte[] data) => new GamePacketReader(data).ReadRecord<AreaDefinitionRecord>();

        public AreaDefinitionRecord Clone()
        {
            var copy = (AreaDefinitionRecord)MemberwiseClone();
            copy.Shapes = Shapes.ConvertAll(s => s.Clone());
            copy.Properties = Properties.ConvertAll(p => p.Clone());
            return copy;
        }
    }
}
