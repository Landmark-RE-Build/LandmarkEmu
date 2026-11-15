// InstancedGame 0x10D sub 6 (S→C): the game state (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameStatePacket, 0x10D sub 6, S→C [P] (reader 0.589 FUN_143427fe0, and the 0.695 client's, handler
    /// FUN_143438fe0). Layout: <c>{u32 state, u32 next state, u32 duration ms, u64 game}</c>: state → manager +0x28, next
    /// → +0x2c, duration → +0x48. State 4 with next 6 starts the client's countdown clock (+0x98, +0x90). The states are
    /// InstancedGames.StateNone ... StateRestarting.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.State, Direction.ToClient)]
    public sealed class InstancedGameState : ZoneMessage
    {
        public uint State { get; set; }
        public uint NextState { get; set; }
        public uint DurationMs { get; set; }
        public ulong Game { get; set; }

        public override void Read(GamePacketReader reader)
        {
            State = reader.ReadU32();
            NextState = reader.ReadU32();
            DurationMs = reader.ReadU32();
            Game = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(State);
            writer.WriteU32(NextState);
            writer.WriteU32(DurationMs);
            writer.WriteU64(Game);
        }
    }
}
