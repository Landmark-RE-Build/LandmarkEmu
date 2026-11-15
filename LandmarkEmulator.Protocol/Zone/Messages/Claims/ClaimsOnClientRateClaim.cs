// Claims 0xF9 sub 0x44 (C→S): the client reports a vote it had confirmed (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// OnClientRateClaim, ClaimsBase 0xF9 sub 0x44 (u8), C→S [P]: <c>{u64 claim}</c>, after a vote the client just had
    /// confirmed (RatingBase VoteReply, built in FUN_142d1f470). The vote itself is counted by Ratings; nothing is
    /// answered.
    /// <para>The server reads no field: the whole body is the <see cref="Tail"/>, so any body reads.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.OnClientRateClaim, Direction.ToServer)]
    public sealed class ClaimsOnClientRateClaim : ZoneMessage
    {
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBytes(Tail);
        }
    }
}
