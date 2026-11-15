// The sub-opcodes of the Rating family 0xA7 the server reads or sends (rewrite Phase 4 lane L8, the per-family recipe
// in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of RatingBase 0xA7 (u8 sub, both directions) that the server reads or sends. Written by hand, next
    /// to the family's messages: the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py
    /// generates no <c>Zone/Subs/RatingSub.cs</c>. The client's classes are RatingPacketAddVote, RatingPacketVoteReply,
    /// RatingPacketCanVoteRequest, RatingPacketCanVoteReply, RatingPacketRequestContestsRequest and
    /// RatingPacketRequestContestsReply (the numbers the server has always used, numbered as in 0.695).
    /// </summary>
    public static class RatingSub
    {
        public const uint AddVote = 0x8;
        public const uint VoteReply = 0x12;
        public const uint CanVoteRequest = 0x18;
        public const uint CanVoteReply = 0x19;
        public const uint RequestContestsRequest = 0x1D;
        public const uint RequestContestsReply = 0x1E;
    }
}
