// InstancedGame 0x10D: the score bars block of the game HUD (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The score bars of <see cref="InstancedGameHud"/>: <c>{u32 text id, str header label, bool type (false = "Int"),
    /// i32 total (every bar's maximum), u32 n × <see cref="InstancedGameHudEntry"/>}</c>.
    /// </summary>
    public sealed class InstancedGameHudBars : IZoneRecord
    {
        /// <summary>The fewest bytes one takes on the wire (the list read's count check).</summary>
        public const uint MinimumSize = 17;

        public uint TextId { get; set; }
        public string Label { get; set; } = "";
        public bool IsFloat { get; set; }
        public int Total { get; set; }
        public List<InstancedGameHudEntry> Bars { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            TextId = reader.ReadU32();
            Label = reader.ReadStr();
            IsFloat = reader.ReadBool();
            Total = reader.ReadI32();
            Bars = reader.ReadRecords<InstancedGameHudEntry>(InstancedGameHudEntry.MinimumSize);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(TextId);
            writer.WriteStr(Label ?? "");
            writer.WriteBool(IsFloat);
            writer.WriteI32(Total);
            writer.WriteRecords(Bars);
        }
    }
}
