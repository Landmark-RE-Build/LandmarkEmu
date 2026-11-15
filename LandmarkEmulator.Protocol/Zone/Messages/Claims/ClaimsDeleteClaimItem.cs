// Claims 0xF9 sub 0x2F (C→S): the owner deletes a site (rewrite Phase 4 lane L2; the switch of Game/Sites/Claims.cs
// read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// DeleteClaimItem, ClaimsBase 0xF9 sub 0x2F (u8), C→S [P] from the Site Management window: <c>{u64 claim id, bool,
    /// bool}</c>. Answered with DeleteClaimItemReply (0x30) and fresh management data.
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.DeleteClaimItem, Direction.ToServer)]
    public sealed class ClaimsDeleteClaimItem : ZoneMessage
    {
        public ulong Claim { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteBytes(Tail);
        }
    }
}
