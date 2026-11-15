// Claims 0xF9 sub 0x1E (C→S): the record of the site selected in Site Management (rewrite Phase 4 lane L2; the
// switch of Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestEditClaimItemData, ClaimsBase 0xF9 sub 0x1E (u8), C→S [P]: <c>{u64 claim}</c>. Answered with
    /// EditClaimItemData (9) for that site, or the player's own when the id is unknown.
    /// <para>Lenient, as the server always read it: a body shorter than 8 bytes reads with <see
    /// cref="ZoneMessage.Truncated"/> set (the claim reads as 0, and the player's own site is sent); bytes after the
    /// fields are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.RequestEditClaimItemData, Direction.ToServer)]
    public sealed class ClaimsRequestEditClaimItemData : ZoneMessage
    {
        public ulong Claim { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            // Lenient, as the server always read it: a body shorter than 8 bytes is not acted on (Truncated) and
            // kept whole in the Tail.
            if (reader.BytesRemaining < 8)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Claim = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Claim);
            }
            writer.WriteBytes(Tail);
        }
    }
}
