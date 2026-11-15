// RatingBase 0xA7 sub 0x12 (S→C): the answer to a vote (rewrite Phase 4 lane L8; written by hand in Ratings.cs,
// LocalCommerceService.cs, the commerce service's ClientPackets and the world channel's RatingBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RatingVoteReply (RatingPacketVoteReply), 0xA7 sub 0x12, S→C (reader 0.589 FUN_142d02880) [P]. Layout:
    /// <c>{u64 voter, str item id, bool counted, u64 total}</c>: the item id as the <see cref="RatingAddVote"/> sent it,
    /// whether the vote counted, and the item's vote total (the client stores it on its list entry for that item). Sent
    /// for a "Claims" like by the world's Game/Economy/Ratings or the world-channel service's RatingBroker (the site's
    /// likes), for a "Contests" vote by the commerce back end (the site's contest votes).
    /// </summary>
    [ZoneMessage(ZoneBase.Rating, RatingSub.VoteReply, Direction.ToClient)]
    public sealed class RatingVoteReply : ZoneMessage
    {
        public ulong Voter { get; set; }
        public string ItemId { get; set; } = "";
        public bool Counted { get; set; }
        public ulong Total { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Voter = reader.ReadU64();
            ItemId = reader.ReadStr();
            Counted = reader.ReadBool();
            Total = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Voter);
            writer.WriteStr(ItemId);
            writer.WriteBool(Counted);
            writer.WriteU64(Total);
        }
    }
}
