// Claims 0xF9 sub 0x60 (C→S): an admin adds an item to a site's inventory (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// DebugAddItemClaim, ClaimsBase 0xF9 sub 0x60 (u8), C→S [P layout] (the client's "/item claimAddItem &lt;item&gt;
    /// &lt;quantity&gt; &lt;tint&gt; &lt;claim guid&gt; [targetGuid]", builder FUN_1433c73a0, writer FUN_143380850):
    /// <c>{u32 item definition, u32 tint, u32 count (the client makes it at least 1), u64 target (the admin target or
    /// the given guid), u64 claim, u32 0, u32 0, u8 0}</c>. Admins only; answered with the site's inventory (0x0D).
    /// <para>Lenient, as the server always read it: a body shorter than 28 bytes reads with <see
    /// cref="ZoneMessage.Truncated"/> set (after the admin check, nothing is done); bytes after the fields are the <see
    /// cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.DebugAddItemClaim, Direction.ToServer)]
    public sealed class ClaimsDebugAddItemClaim : ZoneMessage
    {
        public uint Item { get; set; }
        public uint Tint { get; set; }
        public uint Count { get; set; }
        public ulong Target { get; set; }
        public ulong Claim { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            // Lenient, as the server always read it: a body shorter than 28 bytes is not acted on (Truncated) and
            // kept whole in the Tail.
            if (reader.BytesRemaining < 28)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Item = reader.ReadU32();
            Tint = reader.ReadU32();
            Count = reader.ReadU32();
            Target = reader.ReadU64();
            Claim = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU32(Item);
                writer.WriteU32(Tint);
                writer.WriteU32(Count);
                writer.WriteU64(Target);
                writer.WriteU64(Claim);
            }
            writer.WriteBytes(Tail);
        }
    }
}
