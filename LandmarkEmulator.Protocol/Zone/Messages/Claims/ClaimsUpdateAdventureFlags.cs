// Claims 0xF9 sub 0x45 (C→S): the owner sets a site's Play Mode Rules (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimsPacketSetAdventureFlags (UpdateAdventureFlags), ClaimsBase 0xF9 sub 0x45 (u8, 0.695 only), C→S [P] (id
    /// table cClaimsPacketIdUpdateAdventureFlags 0x45, packets-695.md §6): the Play Mode Rules window's toggles. Lua
    /// Claims.SetClaimAdventureFlag(claim, bit, on) (FUN_1435e6470; claim 0 = the manager's current claim at +0x348,
    /// the one the player stands on, L55) → FUN_142dd08e0, which takes the claim's current mask (claim entry +0x380)
    /// with the bit set or cleared and writes <c>{u64 claim, u64 new mask, u8 1}</c> (FUN_142da6bd0). The client does
    /// not change its own entry until ClaimInfoUpdate kind 0x17.
    /// <para>Lenient, as the server always read it: a body shorter than 16 bytes reads with <see
    /// cref="ZoneMessage.Truncated"/> set (only a debug line is logged); bytes after the fields are the <see
    /// cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.UpdateAdventureFlags, Direction.ToServer)]
    public sealed class ClaimsUpdateAdventureFlags : ZoneMessage
    {
        /// <summary>0 (or all bits set): the site the player stands on.</summary>
        public ulong Claim { get; set; }
        /// <summary>The whole new mask.</summary>
        public ulong Flags { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            // Lenient, as the server always read it: a body shorter than 16 bytes is not acted on (Truncated) and
            // kept whole in the Tail.
            if (reader.BytesRemaining < 16)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Claim = reader.ReadU64();
            Flags = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Claim);
                writer.WriteU64(Flags);
            }
            writer.WriteBytes(Tail);
        }
    }
}
