// Claims 0xF9 sub 0x35 (C→S): the prop exclusion areas (rewrite Phase 4 lane L2; the switch of Game/Sites/Claims.cs
// read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestPropExclusionArea, ClaimsBase 0xF9 sub 0x35 (u8), C→S [P]: answered with RecievePropExclusionArea (0x11).
    /// <para>The server reads no field: the whole body is the <see cref="Tail"/>, so any body reads.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.RequestPropExclusionArea, Direction.ToServer)]
    public sealed class ClaimsRequestPropExclusionArea : ZoneMessage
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
