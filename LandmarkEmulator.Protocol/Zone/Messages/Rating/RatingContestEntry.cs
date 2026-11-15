// One contest of RatingBase 0xA7 sub 0x1E's list (rewrite Phase 4 lane L8; a record of this family only, so it lives
// next to its message).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One contest of <see cref="RatingRequestContestsReply"/>: <c>{str key, str name, u32 id, u32 phase, u64 submissions
    /// start, u64 voting start, u64 judging start}</c> (the times in Unix seconds; the phase as Game/Economy/Contests.Phase
    /// gives it).
    /// </summary>
    public sealed class RatingContestEntry : IZoneRecord
    {
        /// <summary>The smallest entry on the wire: two empty strings, two u32 and three u64.</summary>
        public const uint MinimumSize = 4 + 4 + 4 + 4 + 8 * 3;

        public string Key { get; set; } = "";
        public string Name { get; set; } = "";
        public uint Id { get; set; }
        public uint Phase { get; set; }
        public ulong SubmissionsStart { get; set; }
        public ulong VotingStart { get; set; }
        public ulong JudgingStart { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadStr();
            Name = reader.ReadStr();
            Id = reader.ReadU32();
            Phase = reader.ReadU32();
            SubmissionsStart = reader.ReadU64();
            VotingStart = reader.ReadU64();
            JudgingStart = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Key);
            writer.WriteStr(Name);
            writer.WriteU32(Id);
            writer.WriteU32(Phase);
            writer.WriteU64(SubmissionsStart);
            writer.WriteU64(VotingStart);
            writer.WriteU64(JudgingStart);
        }
    }
}
