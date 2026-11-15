// Claims 0xF9 sub 0x1C (C→S): the Site Management window opened (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestClaimManagmentData, ClaimsBase 0xF9 sub 0x1C (u8), C→S [P]: answered with ClaimManagmentData (8) and
    /// UpkeepManagmentData (0xA).
    /// <para>The server reads no field: the whole body is the <see cref="Tail"/>, so any body reads.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.RequestClaimManagmentData, Direction.ToServer)]
    public sealed class ClaimsRequestClaimManagmentData : ZoneMessage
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
