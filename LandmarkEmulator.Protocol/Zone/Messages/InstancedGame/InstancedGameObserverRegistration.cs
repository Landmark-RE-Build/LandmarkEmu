// InstancedGame 0x10D sub 0x16 (S→C): watching a game (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameObserverRegistrationPacket, 0x10D sub 0x16 (0.589 0x15), S→C [P] (the 0.695 client's reader,
    /// handler FUN_1434ea130). Layout: <c>{u32 echo, u64 game, u32 flag}</c>: flag 1 = now watching the game, 0 = no longer
    /// (the handler leaves the game's chat channel and closes the game-in-progress dialog). The first u32 echoes the
    /// client's request (<see cref="InstancedGameObserverRegistrationRequest"/>); 0 when the server ends an observation.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.ObserverRegistration, Direction.ToClient)]
    public sealed class InstancedGameObserverRegistration : ZoneMessage
    {
        public uint Echo { get; set; }
        public ulong Game { get; set; }
        public uint Flag { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Echo = reader.ReadU32();
            Game = reader.ReadU64();
            Flag = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Echo);
            writer.WriteU64(Game);
            writer.WriteU32(Flag);
        }
    }
}
