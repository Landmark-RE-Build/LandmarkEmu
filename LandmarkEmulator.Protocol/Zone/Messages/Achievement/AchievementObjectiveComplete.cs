// AchievementBase 0x92 sub 8 (S→C): an objective is complete (rewrite Phase 4 lane L4; the layout
// Game/Progression/Achievements wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectiveComplete, 0x92 sub 8, S→C [P] (rejected by the client when bytes are left over). Layout:
    /// <c>{u32 achievement, u32 objective, f32 progress, u32 message, bool}</c>. The server sends the goal's completion,
    /// message 0 and false.
    /// </summary>
    [ZoneMessage(ZoneBase.Achievement, AchievementSub.ObjectiveComplete, Direction.ToClient)]
    public sealed class AchievementObjectiveComplete : ZoneMessage
    {
        public uint AchievementId { get; set; }
        public uint ObjectiveId { get; set; }
        /// <summary>The goal's completion (achievement +0x20).</summary>
        public float Progress { get; set; }
        /// <summary>[?] A message text id; always 0 from the server (what live sent is not captured).</summary>
        public uint MessageId { get; set; }
        /// <summary>[?] The trailing flag; always false from the server.</summary>
        public bool Unknown { get; set; }

        public override void Read(GamePacketReader reader)
        {
            AchievementId = reader.ReadU32();
            ObjectiveId = reader.ReadU32();
            Progress = reader.ReadF32();
            MessageId = reader.ReadU32();
            Unknown = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(AchievementId);
            writer.WriteU32(ObjectiveId);
            writer.WriteF32(Progress);
            writer.WriteU32(MessageId);
            writer.WriteBool(Unknown);
        }
    }
}
