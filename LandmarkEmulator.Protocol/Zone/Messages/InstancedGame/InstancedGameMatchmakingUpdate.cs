// InstancedGame 0x10D sub 0x1A (S→C): the Game Finder counts (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameMatchmakingUpdate, 0x10D sub 0x1A (0.695 only), S→C [P] (packets-695.md §5). Layout: <c>{u64
    /// character (unread), u32 players, u32 active games, u32 two more counts, u32 search state, u64 Game Finder flag
    /// mask}</c>. The answer to <see cref="InstancedGameMatchmakingRequest"/>; with the social service the counts come
    /// from it (the service's own MatchmakingUpdate 0x10D / 0x10102, LandmarkEmulator.Internal), this world's counts
    /// otherwise.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.MatchmakingUpdate, Direction.ToClient)]
    public sealed class InstancedGameMatchmakingUpdate : ZoneMessage
    {
        public ulong Character { get; set; }
        public uint Players { get; set; }
        public uint ActiveGames { get; set; }
        public uint Count3 { get; set; }
        public uint Count4 { get; set; }
        public uint SearchState { get; set; }
        public ulong Flags { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Character = reader.ReadU64();
            Players = reader.ReadU32();
            ActiveGames = reader.ReadU32();
            Count3 = reader.ReadU32();
            Count4 = reader.ReadU32();
            SearchState = reader.ReadU32();
            Flags = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Character);
            writer.WriteU32(Players);
            writer.WriteU32(ActiveGames);
            writer.WriteU32(Count3);
            writer.WriteU32(Count4);
            writer.WriteU32(SearchState);
            writer.WriteU64(Flags);
        }
    }
}
