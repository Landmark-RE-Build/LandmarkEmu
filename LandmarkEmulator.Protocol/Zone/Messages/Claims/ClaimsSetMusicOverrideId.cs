// Claims 0xF9 sub 0x42 (C→S): the owner picks a site's music (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetMusicOverrideId, ClaimsBase 0xF9 sub 0x42 (u8), C→S [P] (Lua Claims.SetClaimMusicOverrideId, FUN_142d334c0):
    /// <c>{u64 claim, u32 music, u8 1}</c>.
    /// <para>Lenient, as the server always read it: a body shorter than 12 bytes reads with <see
    /// cref="ZoneMessage.Truncated"/> set (nothing is done); bytes after the fields are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SetMusicOverrideId, Direction.ToServer)]
    public sealed class ClaimsSetMusicOverrideId : ZoneMessage
    {
        public ulong Claim { get; set; }
        public uint Music { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            // Lenient, as the server always read it: a body shorter than 12 bytes is not acted on (Truncated) and
            // kept whole in the Tail.
            if (reader.BytesRemaining < 12)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Claim = reader.ReadU64();
            Music = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Claim);
                writer.WriteU32(Music);
            }
            writer.WriteBytes(Tail);
        }
    }
}
