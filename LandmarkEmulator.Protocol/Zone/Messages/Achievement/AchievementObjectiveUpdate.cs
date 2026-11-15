// AchievementBase 0x92 sub 7 (S→C): an objective counts up (rewrite Phase 4 lane L4; the layout
// Game/Progression/Achievements wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectiveUpdate, 0x92 sub 7, S→C [P] (rejected by the client when bytes are left over). Layout:
    /// <c>{u32 achievement, u32 objective, u32 current, f32 progress}</c>: the objective's new count and the goal's
    /// completion (counts done over counts required, every objective). Sent for a count that does not complete the
    /// objective.
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.ObjectiveUpdate, Direction.ToClient)]
    public sealed class AchievementObjectiveUpdate : ZoneMessage
    {
        public uint AchievementId { get; set; }
        public uint ObjectiveId { get; set; }
        public uint Current { get; set; }
        /// <summary>The goal's completion (achievement +0x20).</summary>
        public float Progress { get; set; }

        public override void Read(GamePacketReader reader)
        {
            AchievementId = reader.ReadU32();
            ObjectiveId = reader.ReadU32();
            Current = reader.ReadU32();
            Progress = reader.ReadF32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(AchievementId);
            writer.WriteU32(ObjectiveId);
            writer.WriteU32(Current);
            writer.WriteF32(Progress);
        }
    }
}
