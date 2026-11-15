// Resources 0xC4: one resource record and its variables, the body of SetCharacterResource (sub 2) and the list of
// SetCharacterResources (sub 1) (rewrite Phase 5 wave D, lane L10; written by hand in Game/Characters/CharacterResources.cs
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A character resource record (0.695 reader FUN_142b7f0c0) [P layout]: <c>{u32 resource id, u32 resource type,
    /// list&lt;variable&gt;, u32 value, 9 × u32, u32, 4 × u64, 3 bools, u32}</c>. The resource id is a Resources.txt row,
    /// the type its RESOURCE_TYPE (Health 1, Mana 2, Stamina 10, Armor 11, RevivePoints 12, Shield 14). The value is the
    /// first of ten u32 slots; the server sends the other nine, the u32, the four u64, the bools and the last u32 as 0
    /// (their meaning is open). A record with no variables takes its maximum from Resources.txt MAX_VALUE; see
    /// <see cref="CharacterResourceVariable"/>. A wrong variable count crashes the client.
    /// </summary>
    public sealed class CharacterResourceRecord : IZoneRecord
    {
        /// <summary>The record with no variables (the list's count only).</summary>
        public const uint MinimumSize = 4 + 4 + 4 + 4 + 9 * 4 + 4 + 4 * 8 + 3 + 4;

        public uint ResourceId { get; set; }
        public uint ResourceType { get; set; }
        public List<CharacterResourceVariable> Variables { get; set; } = new();
        /// <summary>The resource's current value (the first of the ten u32 slots).</summary>
        public uint Value { get; set; }
        /// <summary>The other nine u32 slots after <see cref="Value"/> (sent 0; meaning open).</summary>
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        public uint Unknown7 { get; set; }
        public uint Unknown8 { get; set; }
        public uint Unknown9 { get; set; }
        /// <summary>The u32 after the ten slots (sent 0; meaning open).</summary>
        public uint Unknown10 { get; set; }
        /// <summary>The four u64 (sent 0; meaning open).</summary>
        public ulong Unknown11 { get; set; }
        public ulong Unknown12 { get; set; }
        public ulong Unknown13 { get; set; }
        public ulong Unknown14 { get; set; }
        /// <summary>The three bools (sent false; meaning open).</summary>
        public bool Flag1 { get; set; }
        public bool Flag2 { get; set; }
        public bool Flag3 { get; set; }
        /// <summary>The last u32 (sent 0; meaning open).</summary>
        public uint Unknown15 { get; set; }

        public void Read(GamePacketReader reader)
        {
            ResourceId = reader.ReadU32();
            ResourceType = reader.ReadU32();
            Variables = reader.ReadRecords<CharacterResourceVariable>(CharacterResourceVariable.MinimumSize);
            Value = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadU32();
            Unknown7 = reader.ReadU32();
            Unknown8 = reader.ReadU32();
            Unknown9 = reader.ReadU32();
            Unknown10 = reader.ReadU32();
            Unknown11 = reader.ReadU64();
            Unknown12 = reader.ReadU64();
            Unknown13 = reader.ReadU64();
            Unknown14 = reader.ReadU64();
            Flag1 = reader.ReadBool();
            Flag2 = reader.ReadBool();
            Flag3 = reader.ReadBool();
            Unknown15 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(ResourceId);
            writer.WriteU32(ResourceType);
            writer.WriteRecords(Variables);
            writer.WriteU32(Value);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU32(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteU32(Unknown6);
            writer.WriteU32(Unknown7);
            writer.WriteU32(Unknown8);
            writer.WriteU32(Unknown9);
            writer.WriteU32(Unknown10);
            writer.WriteU64(Unknown11);
            writer.WriteU64(Unknown12);
            writer.WriteU64(Unknown13);
            writer.WriteU64(Unknown14);
            writer.WriteBool(Flag1);
            writer.WriteBool(Flag2);
            writer.WriteBool(Flag3);
            writer.WriteU32(Unknown15);
        }
    }

    /// <summary>
    /// A resource variable (0.695 FUN_142c2ec50 → FUN_142c3c070, entry FUN_142c2ed20) [P]: <c>{u32 key, u32 variable id
    /// (= key), f32 base, f32 modifier}</c>; value = base + modifier. Key 0x2C7CD6E6 is the resource's maximum
    /// (Resources.txt MAX_VALUE; FUN_143217a00 returns base + modifier of that variable and falls back to the table's
    /// value without it). A Set replaces the record's whole variable list (FUN_143550610 → FUN_14354f240), so a raised
    /// maximum rides on every Set of that resource.
    /// </summary>
    public sealed class CharacterResourceVariable : IZoneRecord
    {
        public const uint MinimumSize = 16;

        public uint Key { get; set; }
        public uint VariableId { get; set; }
        public float Base { get; set; }
        public float Modifier { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadU32();
            VariableId = reader.ReadU32();
            Base = reader.ReadF32();
            Modifier = reader.ReadF32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Key);
            writer.WriteU32(VariableId);
            writer.WriteF32(Base);
            writer.WriteF32(Modifier);
        }
    }
}
