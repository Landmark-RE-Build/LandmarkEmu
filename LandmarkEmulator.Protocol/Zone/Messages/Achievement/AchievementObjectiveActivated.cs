// AchievementBase 0x92 sub 6 (S→C): an objective starts (rewrite Phase 4 lane L4; the layout
// Game/Progression/Achievements wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectiveActivated, 0x92 sub 6, S→C [P] (rejected by the client when bytes are left over). Layout:
    /// <c>{u32 achievement, u32 objective, u32 current, u32 required, f32 progress, bool}</c>. The server sends it when an
    /// objective becomes active: the first count towards a goal not started yet, the next Getting Started goal, the next
    /// tutorial step, an NPC quest given. It always sends current 0, the objective's count (at least 1), progress 0 and
    /// false.
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.ObjectiveActivated, Direction.ToClient)]
    public sealed class AchievementObjectiveActivated : ZoneMessage
    {
        public uint AchievementId { get; set; }
        public uint ObjectiveId { get; set; }
        public uint Current { get; set; }
        public uint Required { get; set; }
        /// <summary>The goal's completion (achievement +0x20).</summary>
        public float Progress { get; set; }
        /// <summary>[?] The trailing flag; always false from the server (its meaning is not traced).</summary>
        public bool Unknown { get; set; }

        public override void Read(GamePacketReader reader)
        {
            AchievementId = reader.ReadU32();
            ObjectiveId = reader.ReadU32();
            Current = reader.ReadU32();
            Required = reader.ReadU32();
            Progress = reader.ReadF32();
            Unknown = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(AchievementId);
            writer.WriteU32(ObjectiveId);
            writer.WriteU32(Current);
            writer.WriteU32(Required);
            writer.WriteF32(Progress);
            writer.WriteBool(Unknown);
        }
    }
}
