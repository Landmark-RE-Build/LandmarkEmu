// InstancedGame 0x10D sub 3 (S→C): the scoreboard (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameScoreboardPacket, 0x10D sub 3, S→C [P] (reader 0.589 FUN_143427ea0, 0.695 the same body; handler
    /// 0.589 FUN_143434580, 0.695 FUN_1434e4a40 → GameData.InstancedGameScoreboard, the PvPScoreboard window Tab opens
    /// and the end-of-game banner). Layout: <c>{u32 n × <see cref="InstancedGameScoreboardTeam"/>, u32 n ×
    /// <see cref="InstancedGameScoreboardPlayer"/>, u32 n × u64, three string lists (unused, team column names, player
    /// column names: the header), i32 result (+0xc0), bool rebuild (+0xc4)}</c>. Result: -1 none (round on), the winning
    /// team's index, 0 = a draw in team games, game over / the best "Score" player in free for all. Rebuild false only
    /// updates rows the client already has; true clears and rebuilds the header, banner, team and player rows.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.Scoreboard, Direction.ToClient)]
    public sealed class InstancedGameScoreboard : ZoneMessage
    {
        public List<InstancedGameScoreboardTeam> Teams { get; set; } = new();
        public List<InstancedGameScoreboardPlayer> Players { get; set; } = new();
        public List<ulong> Guids { get; set; } = new();
        public List<string> Unused { get; set; } = new();
        public List<string> TeamColumns { get; set; } = new();
        public List<string> PlayerColumns { get; set; } = new();
        public int Result { get; set; }
        public bool Rebuild { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Teams = reader.ReadRecords<InstancedGameScoreboardTeam>(InstancedGameScoreboardTeam.MinimumSize);
            Players = reader.ReadRecords<InstancedGameScoreboardPlayer>(InstancedGameScoreboardPlayer.MinimumSize);
            Guids = reader.ReadList(r => r.ReadU64(), 8);
            Unused = reader.ReadList(r => r.ReadStr(), 4);
            TeamColumns = reader.ReadList(r => r.ReadStr(), 4);
            PlayerColumns = reader.ReadList(r => r.ReadStr(), 4);
            Result = reader.ReadI32();
            Rebuild = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Teams);
            writer.WriteRecords(Players);
            writer.WriteList(Guids, (w, v) => w.WriteU64(v));
            writer.WriteList(Unused, (w, v) => w.WriteStr(v ?? ""));
            writer.WriteList(TeamColumns, (w, v) => w.WriteStr(v ?? ""));
            writer.WriteList(PlayerColumns, (w, v) => w.WriteStr(v ?? ""));
            writer.WriteI32(Result);
            writer.WriteBool(Rebuild);
        }
    }
}
