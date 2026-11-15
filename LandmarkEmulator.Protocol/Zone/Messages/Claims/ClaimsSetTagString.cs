// Claims 0xF9 sub 0x2C (C→S): the owner sets a site's tags (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetTagString, ClaimsBase 0xF9 sub 0x2C (u8), C→S [P] (Lua Claims.SetClaimTags, FUN_1435318e0; the packet is
    /// built in FUN_142d33950's caller): <c>{u64 claim, str tags}</c>. The client has already applied them to its own
    /// record.
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SetTagString, Direction.ToServer)]
    public sealed class ClaimsSetTagString : ZoneMessage
    {
        public ulong Claim { get; set; }
        public string Tags { get; set; } = "";
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Tags = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteStr(Tags);
            writer.WriteBytes(Tail);
        }
    }
}
