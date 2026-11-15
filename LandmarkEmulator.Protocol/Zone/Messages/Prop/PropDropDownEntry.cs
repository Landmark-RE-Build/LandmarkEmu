// A drop-down setting of PropBase 0xED sub 0x1C EditSettingsReply and its choices (Phase 4 lane L3).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A drop-down setting of <see cref="PropEditSettingsReply"/> (0.589 FUN_142b9d440) [P]: <c>{i32 key hash,
    /// PropSettingRecord, u32 n, n × PropDropDownOption}</c>.
    /// </summary>
    public sealed class PropDropDownEntry : IZoneRecord
    {
        public const uint MinimumSize = 4 + PropSettingRecord.MinimumSize + 4;

        public int KeyHash { get; set; }
        public PropSettingRecord Record { get; set; } = new();
        public List<PropDropDownOption> Options { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            KeyHash = reader.ReadI32();
            Record = reader.ReadRecord<PropSettingRecord>();
            Options = reader.ReadRecords<PropDropDownOption>(PropDropDownOption.MinimumSize);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteI32(KeyHash);
            writer.WriteRecord(Record);
            writer.WriteRecords(Options);
        }
    }

    /// <summary>
    /// One choice of a <see cref="PropDropDownEntry"/> [P]: <c>{u32 label text id, u32 value, bool default, str
    /// label}</c>; the string is new in 0.695 (FUN_142c391d0 → FUN_142c1eae0).
    /// </summary>
    public sealed class PropDropDownOption : IZoneRecord
    {
        public const uint MinimumSize = 4 + 4 + 1 + 4;

        public uint LabelTextId { get; set; }
        public uint Value { get; set; }
        public bool IsDefault { get; set; }
        public string Label { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            LabelTextId = reader.ReadU32();
            Value = reader.ReadU32();
            IsDefault = reader.ReadBool();
            Label = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(LabelTextId);
            writer.WriteU32(Value);
            writer.WriteBool(IsDefault);
            writer.WriteStr(Label ?? "");
        }
    }
}
