// RatingBase 0xA7 sub 0x1E (S→C): the contest list (rewrite Phase 4 lane L8; written by hand in Contests.cs and the
// commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RatingRequestContestsReply (RatingPacketRequestContestsReply), 0xA7 sub 0x1E, S→C (reader 0.589 FUN_142d09110,
    /// which fills the Contests data source) [P]. Layout: <c>{u64 player, u32 n × RatingContestEntry}</c>. Sent by the
    /// commerce back end (Game/Economy/Contests.SendList, or the commerce service's ContestService).
    /// </summary>
    [ZoneMessage(ZoneBase.Rating, RatingSub.RequestContestsReply, Direction.ToClient)]
    public sealed class RatingRequestContestsReply : ZoneMessage
    {
        /// <summary>The player the list is for.</summary>
        public ulong Player { get; set; }

        public List<RatingContestEntry> Contests { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            Contests = reader.ReadRecords<RatingContestEntry>(RatingContestEntry.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            writer.WriteRecords(Contests);
        }
    }
}
