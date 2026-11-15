// Claims 0xF9 sub 0x46 (C→S): the Site Management window's "Place this build site" (rewrite Phase 4 lane L2; the
// switch of Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimsPacketStartClaimPlacement, ClaimsBase 0xF9 sub 0x46 (u8, 0.695 only), C→S, no body [P] (Lua
    /// Claims.StartClaimPlacement from the Place row; id table cClaimsPacketIdStartClaimPlacement 0x46, packets-695.md
    /// §7). The same start as using a Build Site Flag.
    /// <para>The server reads no field: the whole body is the <see cref="Tail"/>, so any body reads.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.StartClaimPlacement, Direction.ToServer)]
    public sealed class ClaimsStartClaimPlacement : ZoneMessage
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
