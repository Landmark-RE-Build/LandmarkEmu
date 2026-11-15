// InstancedGame 0x10D sub 0x14 (S→C): out of the game (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGamePlayerRemovalPacket, 0x10D sub 0x14 (0.589 0x13; 0.695 dispatcher case 0x12, reader FUN_1434dbfb0,
    /// consumed exactly), S→C [P]. Layout: <c>{u64 game}</c> (the handler does not read it). Handler FUN_1434e8cd0: the full
    /// reset FUN_1434e2330 (state 0, closing the end-of-game scoreboard when it was 7, game +0x38 and observed game +0x40
    /// cleared, team members / scoreboard lists emptied; the reset Membership value 0 runs too), then, if the camera is in
    /// mode 0x20 (the observer camera of Lua InstancedGame.EnterObserverMode, FUN_143604470), back to the previous camera
    /// (FUN_142d4eaa0(client, 0)). Its last block (leave chat channel 0x11, GameEvents:OnCloseGameInProgressDialog when
    /// +0x40 was set) never runs, as the reset has already cleared +0x40; ObserverRegistration flag 0 (FUN_1434ea130) is
    /// what does that.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.PlayerRemoval, Direction.ToClient)]
    public sealed class InstancedGamePlayerRemoval : ZoneMessage
    {
        public ulong Game { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Game = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Game);
        }
    }
}
