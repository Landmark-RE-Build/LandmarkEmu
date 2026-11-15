// RatingBase 0xA7 sub 0x19 (S→C): may the player vote for this site (rewrite Phase 4 lane L8; written by hand in
// Ratings.cs and the world channel's RatingBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RatingCanVoteReply (RatingPacketCanVoteReply), 0xA7 sub 0x19, S→C (reader 0.589 FUN_142d024b0, handler
    /// FUN_142d1f470 → FUN_142d32fc0: the claim entry's +0x360 / +0x368, the walk-on window's CanVote / TimeCanVote) [P].
    /// Layout: <c>{u64 site, str key, bool may vote, u64 time}</c>: the build site's key as the request sent it (parsed back
    /// to the u64 the client's site map is keyed by), and a u64 the client keeps when voting is refused (the server
    /// sends 0). Without the string the client's reader ran past the end and dropped the whole reply (found by the
    /// s2cprobe reader check, 2026-10-12). Sent by Game/Economy/Ratings or the world-channel service's RatingBroker.
    /// </summary>
    [ZoneMessage(ZoneBase.Rating, RatingSub.CanVoteReply, Direction.ToClient)]
    public sealed class RatingCanVoteReply : ZoneMessage
    {
        public ulong ClaimId { get; set; }
        public string Key { get; set; } = "";
        public bool MayVote { get; set; }

        /// <summary>The time until a vote is possible [?]; the server always sent 0.</summary>
        public ulong TimeCanVote { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ClaimId = reader.ReadU64();
            Key = reader.ReadStr();
            MayVote = reader.ReadBool();
            TimeCanVote = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(ClaimId);
            writer.WriteStr(Key);
            writer.WriteBool(MayVote);
            writer.WriteU64(TimeCanVote);
        }
    }
}
