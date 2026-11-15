// PlayerUpdate 0x26 sub 0x42 (S→C): a revive channel started (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Health.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// StartRevive, PlayerUpdate 0x26 sub 0x42, S→C (reader FUN_142bb40f0) [P]. Layout: <c>{u64 dead, u64 reviver, u32
    /// duration ms}</c>. Every client near the body records the reviver, start time and duration on its copy of the dead
    /// player (FUN_142e2abe0), and the reviver's own client shows the HUD revive bar for the dead player's name
    /// (FUN_142ea2cc0 mode 2). Sent by Game/Combat/Health.ReviveBy to the players near the body.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.StartRevive, Direction.ToClient)]
    public sealed class PlayerUpdateStartRevive : ZoneMessage
    {
        public ulong Dead { get; set; }
        public ulong Reviver { get; set; }
        public uint DurationMs { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Dead = reader.ReadU64();
            Reviver = reader.ReadU64();
            DurationMs = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Dead);
            writer.WriteU64(Reviver);
            writer.WriteU32(DurationMs);
        }
    }
}
