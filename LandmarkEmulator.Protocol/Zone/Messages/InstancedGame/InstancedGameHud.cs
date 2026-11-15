// InstancedGame 0x10D sub 9 (S→C): the game HUD (rewrite Phase 4 lane L6; written by hand in Game/Games/InstancedGames
// until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameHUDPacket, 0x10D sub 9, S→C [P] (reader 0.589 FUN_14342ba40 / 0.695 FUN_1434dbe10, handler
    /// FUN_143432bd0 / FUN_1434e2f70). Layout: <c>{<see cref="InstancedGameHudEntry"/> title, u32 n × entry (timers:
    /// "Time Left", "Starts In"), u32 wave progress count (the server sends 0; its elements are not decoded), u32 n ×
    /// entry (control indicators, InstancedGameScoreHUD.ControlIndicators), u32 n × <see cref="InstancedGameHudBars"/>
    /// (0 or 1), u32 n × entry (body +0xa0 / 0.695 +0xb0, not read by the handler), u32 n × entry (+0xb8 / 0.695 +0xc8,
    /// not read), u32 state (the message line, FUN_143432bd0), u32 ms left of the finishing countdown}</c>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.Hud, Direction.ToClient)]
    public sealed class InstancedGameHud : ZoneMessage
    {
        public InstancedGameHudEntry Title { get; set; } = new();
        public List<InstancedGameHudEntry> Timers { get; set; } = new();
        public uint WaveProgressCount { get; set; }
        public List<InstancedGameHudEntry> ControlIndicators { get; set; } = new();
        public List<InstancedGameHudBars> ScoreBars { get; set; } = new();
        public List<InstancedGameHudEntry> UnknownA0 { get; set; } = new();
        public List<InstancedGameHudEntry> UnknownB8 { get; set; } = new();
        public uint State { get; set; }
        public uint FinishingMs { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Title = reader.ReadRecord<InstancedGameHudEntry>();
            Timers = reader.ReadRecords<InstancedGameHudEntry>(InstancedGameHudEntry.MinimumSize);
            WaveProgressCount = reader.ReadU32();
            ControlIndicators = reader.ReadRecords<InstancedGameHudEntry>(InstancedGameHudEntry.MinimumSize);
            ScoreBars = reader.ReadRecords<InstancedGameHudBars>(InstancedGameHudBars.MinimumSize);
            UnknownA0 = reader.ReadRecords<InstancedGameHudEntry>(InstancedGameHudEntry.MinimumSize);
            UnknownB8 = reader.ReadRecords<InstancedGameHudEntry>(InstancedGameHudEntry.MinimumSize);
            State = reader.ReadU32();
            FinishingMs = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Title);
            writer.WriteRecords(Timers);
            writer.WriteU32(WaveProgressCount);
            writer.WriteRecords(ControlIndicators);
            writer.WriteRecords(ScoreBars);
            writer.WriteRecords(UnknownA0);
            writer.WriteRecords(UnknownB8);
            writer.WriteU32(State);
            writer.WriteU32(FinishingMs);
        }
    }
}
