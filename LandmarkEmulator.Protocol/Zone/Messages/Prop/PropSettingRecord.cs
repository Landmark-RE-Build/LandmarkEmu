// The setting record of PropBase 0xED sub 0x1C EditSettingsReply (Phase 4 lane L3; written by hand in
// Game/Fixtures/PropSettings.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One row of a prop's settings window (0.589 FUN_142b7c740; 0.695 record reader FUN_142c15ee0) [P]. Layout:
    /// <c>{str label, u32 label text id, str key, f64 value, f64 default, f64 max, f64 min, f64 step, u32 help text
    /// id}</c>. The five numbers are f64 in 0.695 (f32 in 0.589; the reader fills +0x38 .. +0x58 with doubles,
    /// trace/0695/plan-storytools-next.md §0.1): sent as f32 to a 0.695 client every settings window was misread from the
    /// first value on. A read-only row has max 0 and min 0: the 0.695 window builder (FUN_142fb71f0) then draws a
    /// LuaPropertyEditor::PropertyTextLine (property type 7), showing <see cref="Key"/> as the row's name and
    /// <see cref="Label"/> as its value.
    /// </summary>
    public sealed class PropSettingRecord : IZoneRecord
    {
        public const uint MinimumSize = 4 + 4 + 4 + 5 * 8 + 4;

        public string Label { get; set; } = "";
        public uint LabelTextId { get; set; }
        public string Key { get; set; } = "";
        public double Value { get; set; }
        public double Default { get; set; }
        public double Max { get; set; }
        public double Min { get; set; }
        public double Step { get; set; }
        public uint HelpTextId { get; set; }

        public void Read(GamePacketReader reader)
        {
            Label = reader.ReadStr();
            LabelTextId = reader.ReadU32();
            Key = reader.ReadStr();
            Value = reader.ReadF64();
            Default = reader.ReadF64();
            Max = reader.ReadF64();
            Min = reader.ReadF64();
            Step = reader.ReadF64();
            HelpTextId = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Label ?? "");
            writer.WriteU32(LabelTextId);
            writer.WriteStr(Key ?? "");
            writer.WriteF64(Value);
            writer.WriteF64(Default);
            writer.WriteF64(Max);
            writer.WriteF64(Min);
            writer.WriteF64(Step);
            writer.WriteU32(HelpTextId);
        }
    }
}
