// Claims 0xF9 sub 0x20 (C→S): the upkeep data (rewrite Phase 4 lane L2; the switch of Game/Sites/Claims.cs read it
// by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestUpkeepManagmentData, ClaimsBase 0xF9 sub 0x20 (u8), C→S: answered with UpkeepManagmentData (0xA). The
    /// client's id table lists the sub without a direction.
    /// <para>The server reads no field: the whole body is the <see cref="Tail"/>, so any body reads.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.RequestUpkeepManagmentData, Direction.ToServer)]
    public sealed class ClaimsRequestUpkeepManagmentData : ZoneMessage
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
