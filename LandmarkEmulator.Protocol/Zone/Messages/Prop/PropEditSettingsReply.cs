// PropBase 0xED sub 0x1C (S→C): a prop's settings window (Phase 4 lane L3; written by hand in
// Game/Fixtures/PropSettings.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EditSettingsReply, PropBase 0xED sub 0x1C (u8), S→C (reader FUN_142f098a0, handler FUN_142f1b980 case 0x1c) [P].
    /// Layout: <c>{u64 player, u64 prop, bool success, u32 n × PropSettingEntry, u32 n × PropDropDownEntry, str name, str
    /// text}</c>. The answer to <see cref="PropEditSettingsRequest"/>; a refusal sends success false and no settings.
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.EditSettingsReply, Direction.ToClient)]
    public sealed class PropEditSettingsReply : ZoneMessage
    {
        public ulong Player { get; set; }
        public ulong Prop { get; set; }
        public bool Success { get; set; }
        public List<PropSettingEntry> Settings { get; set; } = new();
        public List<PropDropDownEntry> DropDowns { get; set; } = new();
        /// <summary>The prop's own name (empty: none).</summary>
        public string Name { get; set; } = "";
        /// <summary>The prop's text (empty: none).</summary>
        public string Text { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            Prop = reader.ReadU64();
            Success = reader.ReadBool();
            Settings = reader.ReadRecords<PropSettingEntry>(PropSettingEntry.MinimumSize);
            DropDowns = reader.ReadRecords<PropDropDownEntry>(PropDropDownEntry.MinimumSize);
            Name = reader.ReadStr();
            Text = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            writer.WriteU64(Prop);
            writer.WriteBool(Success);
            writer.WriteRecords(Settings);
            writer.WriteRecords(DropDowns);
            writer.WriteStr(Name ?? "");
            writer.WriteStr(Text ?? "");
        }
    }
}
