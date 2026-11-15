// AchievementBase 0x92 sub 4 (S→C): a goal is complete (rewrite Phase 4 lane L4; the layout
// Game/Progression/Achievements wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AchievementComplete, 0x92 sub 4, S→C [P] (client handler 0.695 FUN_142e2e390; rejected when bytes are left over).
    /// Layout: <c>{u32 achievement}</c>. The client marks the goal done and drops it from its tracked set (player
    /// +0x1e600) whether or not it may be watched again. Sent when a character's last objective of a goal completes.
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.Complete, Direction.ToClient)]
    public sealed class AchievementComplete : ZoneMessage
    {
        public uint AchievementId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            AchievementId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(AchievementId);
        }
    }
}
