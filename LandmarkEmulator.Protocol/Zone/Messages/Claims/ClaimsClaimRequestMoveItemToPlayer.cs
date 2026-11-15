// Claims 0xF9 sub 0x23 (C→S): an admin moves a site item to a player (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimRequestMoveItemToPlayer, ClaimsBase 0xF9 sub 0x23 (u8), C→S [P layout] (the client's "/item
    /// claimItemToInventory &lt;item guid&gt; &lt;claim guid&gt;", built in FUN_1433acb90): <c>{u64 claim guid, u64
    /// player (the optional third argument, else the admin target, else the sender), u64 item guid}</c>. Admins only;
    /// answered with the site's inventory (0x0D). (The client's id table lists the sub as server to client.)
    /// <para>Lenient, as the server always read it: a body shorter than 24 bytes reads with <see
    /// cref="ZoneMessage.Truncated"/> set (after the admin check, nothing is done); bytes after the fields are the <see
    /// cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.ClaimRequestMoveItemToPlayer, Direction.ToServer)]
    public sealed class ClaimsClaimRequestMoveItemToPlayer : ZoneMessage
    {
        public ulong Claim { get; set; }
        public ulong Player { get; set; }
        public ulong Item { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            // Lenient, as the server always read it: a body shorter than 24 bytes is not acted on (Truncated) and
            // kept whole in the Tail.
            if (reader.BytesRemaining < 24)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Claim = reader.ReadU64();
            Player = reader.ReadU64();
            Item = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Claim);
                writer.WriteU64(Player);
                writer.WriteU64(Item);
            }
            writer.WriteBytes(Tail);
        }
    }
}
