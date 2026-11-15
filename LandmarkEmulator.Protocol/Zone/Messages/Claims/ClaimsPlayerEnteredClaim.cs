// Claims 0xF9 sub 0x63 (C→S): the client says it walked onto a site (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerEnteredClaim, ClaimsBase 0xF9 sub 0x63 (u8, 0.695 only), C→S [P] (id table
    /// cClaimsPacketIdPlayerEnteredClaim 0x63, packets-695.md §8): <c>{u64 claim}</c>, sent by the client's site-entry
    /// path after the claim music / time and Lua OnEnterClaim, through FUN_142da8230 (trace/0695/leads-L33-L35-L36.md,
    /// L33). No reply is read.
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.PlayerEnteredClaim, Direction.ToServer)]
    public sealed class ClaimsPlayerEnteredClaim : ZoneMessage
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
