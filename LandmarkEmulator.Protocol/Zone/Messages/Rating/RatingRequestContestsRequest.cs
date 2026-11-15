// RatingBase 0xA7 sub 0x1D (C→S): the contest list request (rewrite Phase 4 lane L8).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RatingRequestContestsRequest (RatingPacketRequestContestsRequest), 0xA7 sub 0x1D, C→S (Lua RequestContests, sent
    /// often: the Contest window's drop-down) [P]. The server never read its body (<see cref="Tail"/>) and answers with
    /// <see cref="RatingRequestContestsReply"/> (the commerce back end: Game/Economy/Contests or the commerce service).
    /// </summary>
    [ZoneMessage(ZoneBase.Rating, RatingSub.RequestContestsRequest, Direction.ToServer)]
    public sealed class RatingRequestContestsRequest : ZoneMessage
    {
        /// <summary>The body, which the server never read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
