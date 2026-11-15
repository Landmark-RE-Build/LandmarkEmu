// AchievementBase 0x92 sub 3 (S→C): the goal list at zone-in (rewrite Phase 4 lane L4; the layout
// Game/Progression/Achievements wrote with the AchievementRecord codec).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AchievementInitialize, 0x92 sub 3, S→C [P] (0.589 reader FUN_142d8bf90). Layout: <c>{u32 n, n goal records}</c>
    /// (<see cref="AchievementRecord"/>, the same body as the definition codec <see cref="AchievementList"/>; the
    /// captured list Tests/Data/PacketDumps/71-AchievementBase holds 898 records). The server sends the captured list
    /// with each character's progress set (objective state and count, start and completion times, progress, the reward
    /// bundles' recipient), without the Daily goals the character does not have today and the goal tiers it has not
    /// unlocked (those come as <see cref="AchievementAdd"/>), in the captured order
    /// (Game/Progression/Achievements.SendInitial).
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.Initialize, Direction.ToClient)]
    public sealed class AchievementInitialize : ZoneMessage
    {
        /// <summary>The goal records, in wire order (the order is kept: never re-sorted).</summary>
        public List<AchievementRecord> Achievements { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Achievements = reader.ReadRecords<AchievementRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Achievements);
        }
    }
}
