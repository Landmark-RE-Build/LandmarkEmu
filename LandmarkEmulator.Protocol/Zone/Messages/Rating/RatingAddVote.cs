// RatingBase 0xA7 sub 8 (C→S): a vote for a build site or a contest entry (rewrite Phase 4 lane L8; the layout
// Game/Economy/Ratings.cs and the world channel's RatingBroker read by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RatingAddVote (RatingPacketAddVote), 0xA7 sub 8, C→S [P]. Sent twice by the walk-on window's Like button (Lua
    /// Claims.RateClaim, 0.589 FUN_1435329d0 / 0.695 FUN_1435e4870; writer 0.589 FUN_143534b40): category "Claims", then
    /// "Contests", both for the site's id. Layout: <c>{str category, str item id, str, str, f32 score (1.0), u64}</c>; the
    /// item id is the claim id in decimal.
    /// <para>The server reads the category and the item id, strictly (a body too short for them throws, and the packet is
    /// dropped, as before); the rest (two strings, the score and the u64, never read) is <see cref="Tail"/>.</para>
    /// <para>"Claims": the world's Game/Economy/Ratings (or the world-channel service's RatingBroker, which reads the same
    /// model) answers with <see cref="RatingVoteReply"/>; "Contests": the commerce back end does.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Rating, RatingSub.AddVote, Direction.ToServer)]
    public sealed class RatingAddVote : ZoneMessage
    {
        /// <summary>"Claims" (a build-site like) or "Contests" (a contest vote); others are ignored.</summary>
        public string Category { get; set; } = "";

        /// <summary>The voted item: the claim id in decimal, echoed by the reply.</summary>
        public string ItemId { get; set; } = "";

        /// <summary>Two strings, the f32 score and a u64, which the server never read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Category = reader.ReadStr();
            ItemId = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Category);
            writer.WriteStr(ItemId);
            writer.WriteBytes(Tail);
        }
    }
}
