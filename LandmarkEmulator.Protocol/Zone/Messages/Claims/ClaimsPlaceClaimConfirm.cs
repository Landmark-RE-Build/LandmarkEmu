// Claims 0xF9 sub 0x1B (C→S): the player confirms or cancels the placement (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlaceClaimConfirm, ClaimsBase 0xF9 sub 0x1B (u8), C→S [P]: <c>{bool accept}</c>. The server creates the site at
    /// the remembered centre and answers PlaceClaimComplete (sub 7).
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.PlaceClaimConfirm, Direction.ToServer)]
    public sealed class ClaimsPlaceClaimConfirm : ZoneMessage
    {
        public bool Accept { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Accept = reader.ReadBool();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Accept);
            writer.WriteBytes(Tail);
        }
    }
}
