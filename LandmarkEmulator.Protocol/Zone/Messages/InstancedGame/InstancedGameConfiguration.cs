// InstancedGame 0x10D: the settings block and the rule triggers that GetConfigurationResponse (sub 0xE) and
// SetConfigurationRequest (sub 0xF) share (rewrite Phase 4 lane L6; written and read by hand in
// Game/Games/InstancedGames.Editor.cs until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One settings block (0.695 §B7, response reader FUN_1434dbb20, request writer FUN_1434d6620 → FUN_1434d5d60):
    /// <c>{name {u32 text id, str} (the editor's "Game Name" row, FUN_1434f39a0), u32, str, u32 n ×
    /// <see cref="InstancedGameSetting"/>, u32 n × str}</c>.
    /// </summary>
    public sealed class InstancedGameConfiguration : IZoneRecord
    {
        public uint NameId { get; set; }
        public string Name { get; set; } = "";
        public uint Unknown8 { get; set; }
        public string UnknownString { get; set; } = "";
        public List<InstancedGameSetting> Settings { get; set; } = new();
        public List<string> Strings { get; set; } = new();

        public void Read(GamePacketReader reader) => Read(reader, uint.MaxValue);

        /// <summary>
        /// Reads at most <paramref name="cap"/> items of each list, as the old request reader did (64): a longer count
        /// leaves the rest of its items to the next read.
        /// </summary>
        internal void Read(GamePacketReader reader, uint cap)
        {
            NameId = reader.ReadU32();
            Name = reader.ReadStr();
            Unknown8 = reader.ReadU32();
            UnknownString = reader.ReadStr();
            Settings = InstancedGameLists.Read(reader, cap, r => r.ReadRecord<InstancedGameSetting>());
            Strings = InstancedGameLists.Read(reader, cap, r => r.ReadStr());
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(NameId);
            writer.WriteStr(Name ?? "");
            writer.WriteU32(Unknown8);
            writer.WriteStr(UnknownString ?? "");
            writer.WriteRecords(Settings);
            writer.WriteList(Strings, (w, s) => w.WriteStr(s ?? ""));
        }
    }

    /// <summary>
    /// One general setting (IgGeneralSetting): <c>{u32 key (0.695: SettingKeyHash of the code; 0.589 sent the code
    /// string), u32 row id, str code, str, str value, u32, u32}</c>.
    /// </summary>
    public sealed class InstancedGameSetting : IZoneRecord
    {
        public uint KeyHash { get; set; }
        public uint RowId { get; set; }
        public string Code { get; set; } = "";
        public string UnknownString { get; set; } = "";
        public string Value { get; set; } = "";
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }

        public void Read(GamePacketReader reader)
        {
            KeyHash = reader.ReadU32();
            RowId = reader.ReadU32();
            Code = reader.ReadStr();
            UnknownString = reader.ReadStr();
            Value = reader.ReadStr();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(KeyHash);
            writer.WriteU32(RowId);
            writer.WriteStr(Code ?? "");
            writer.WriteStr(UnknownString ?? "");
            writer.WriteStr(Value ?? "");
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
        }
    }

    /// <summary>
    /// One active rule (a trigger; 0.695 sends each trigger's definitions before its values, FUN_1434d6870): <c>{u64
    /// trigger (the map key), u32 n × <see cref="InstancedGameParameterDefinition"/>, u32 n ×
    /// <see cref="InstancedGameParameterValue"/>, u32 rule type (TriggerData +0x30: the IgRuleTypes id), u64 trigger
    /// (TriggerData +0x38)}</c>.
    /// </summary>
    public sealed class InstancedGameTrigger : IZoneRecord
    {
        public ulong Key { get; set; }
        public List<InstancedGameParameterDefinition> Definitions { get; set; } = new();
        public List<InstancedGameParameterValue> Values { get; set; } = new();
        public uint RuleType { get; set; }
        public ulong Trigger { get; set; }

        public void Read(GamePacketReader reader) => Read(reader, uint.MaxValue);

        /// <summary>Reads at most <paramref name="cap"/> items of each list (see <see cref="InstancedGameConfiguration"/>).</summary>
        internal void Read(GamePacketReader reader, uint cap)
        {
            Key = reader.ReadU64();
            Definitions = InstancedGameLists.Read(reader, cap, r => r.ReadRecord<InstancedGameParameterDefinition>());
            Values = InstancedGameLists.Read(reader, cap, r => r.ReadRecord<InstancedGameParameterValue>());
            RuleType = reader.ReadU32();
            Trigger = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Key);
            writer.WriteRecords(Definitions);
            writer.WriteRecords(Values);
            writer.WriteU32(RuleType);
            writer.WriteU64(Trigger);
        }
    }

    /// <summary>
    /// A rule parameter's definition (IgRuleTypeParameters): <c>{u32 parameter type (4 = a bool), str, u32 name text id,
    /// str, str min, str max}</c>.
    /// </summary>
    public sealed class InstancedGameParameterDefinition : IZoneRecord
    {
        public uint ParamType { get; set; }
        public string UnknownString1 { get; set; } = "";
        public uint NameId { get; set; }
        public string UnknownString2 { get; set; } = "";
        public string Min { get; set; } = "";
        public string Max { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            ParamType = reader.ReadU32();
            UnknownString1 = reader.ReadStr();
            NameId = reader.ReadU32();
            UnknownString2 = reader.ReadStr();
            Min = reader.ReadStr();
            Max = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(ParamType);
            writer.WriteStr(UnknownString1 ?? "");
            writer.WriteU32(NameId);
            writer.WriteStr(UnknownString2 ?? "");
            writer.WriteStr(Min ?? "");
            writer.WriteStr(Max ?? "");
        }
    }

    /// <summary>A rule parameter's value: <c>{str value ("True" / "False" for a bool), u32 rule type, u32 parameter index}</c>.</summary>
    public sealed class InstancedGameParameterValue : IZoneRecord
    {
        public string Value { get; set; } = "";
        public uint RuleType { get; set; }
        public uint Index { get; set; }

        public void Read(GamePacketReader reader)
        {
            Value = reader.ReadStr();
            RuleType = reader.ReadU32();
            Index = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Value ?? "");
            writer.WriteU32(RuleType);
            writer.WriteU32(Index);
        }
    }

    /// <summary>The capped list read of the configuration packets.</summary>
    internal static class InstancedGameLists
    {
        /// <summary>u32 count, then min(count, cap) items (no count check against the bytes left: the old reader had none).</summary>
        internal static List<T> Read<T>(GamePacketReader reader, uint cap, Func<GamePacketReader, T> read)
        {
            uint count = reader.ReadU32();
            var items = new List<T>();
            for (uint i = 0; i < count && i < cap; i++)
                items.Add(read(reader));
            return items;
        }
    }
}
