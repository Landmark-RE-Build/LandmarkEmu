// AchievementBase 0x92 sub 2 (S→C): one goal added to the client's list (rewrite Phase 4 lane L4; the layout
// Game/Progression/Achievements wrote with the AchievementRecord codec).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AchievementAdd, 0x92 sub 2, S→C [P] (reader 0.589 FUN_142d8c370 / 0.695 FUN_142e2a340, which read the body with
    /// the same record reader as the Initialize list; handler 0.589 FUN_142d8f4a0 / 0.695 FUN_142e2d470: a new
    /// achievement object filled from the record, filed by id with its name and objective texts). Layout:
    /// <c>{one goal record}</c> (<see cref="AchievementRecord"/>; docs/protocol.md "Achievements"). The goal shows in
    /// the Journal without a new <see cref="AchievementInitialize"/>. The server sends it for a goal tier that has just
    /// unlocked, a tutorial goal that starts, an NPC quest when the NPC offers it, with that character's progress set
    /// (Game/Progression/Achievements.SendAdd).
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.Add, Direction.ToClient)]
    public sealed class AchievementAdd : ZoneMessage
    {
        /// <summary>The goal record, with the receiving character's progress.</summary>
        public AchievementRecord Record { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Record = reader.ReadRecord<AchievementRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Record);
        }
    }
}
