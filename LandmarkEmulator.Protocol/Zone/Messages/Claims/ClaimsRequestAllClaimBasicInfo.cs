// Claims 0xF9 sub 0x19 (C→S): the light list of the landscape's sites (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestAllClaimBasicInfo, ClaimsBase 0xF9 sub 0x19 (u8), C→S [P]: answered with SendAllClaimBasicInfo (sub 1).
    /// (Answering with the full AOI list instead made the client re-request 0x19 / 0x27 / 0x35 in a tight loop;
    /// docs/protocol.md, section 10.)
    /// <para>The server reads no field: the whole body is the <see cref="Tail"/>, so any body reads.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.RequestAllClaimBasicInfo, Direction.ToServer)]
    public sealed class ClaimsRequestAllClaimBasicInfo : ZoneMessage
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
