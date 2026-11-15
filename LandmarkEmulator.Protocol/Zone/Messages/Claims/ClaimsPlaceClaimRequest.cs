// Claims 0xF9 sub 0x1A (C→S): where the player wants a site (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlaceClaimRequest, ClaimsBase 0xF9 sub 0x1A (u8), C→S [P]: <c>{f64 x, f64 y, f64 z (the global centre, the
    /// cursor box's midpoint), ...}</c>. Answered with PlaceClaimResponse (sub 6).
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.PlaceClaimRequest, Direction.ToServer)]
    public sealed class ClaimsPlaceClaimRequest : ZoneMessage
    {
        /// <summary>The site's centre, global decimetres.</summary>
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            X = reader.ReadF64();
            Y = reader.ReadF64();
            Z = reader.ReadF64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteF64(X);
            writer.WriteF64(Y);
            writer.WriteF64(Z);
            writer.WriteBytes(Tail);
        }
    }
}
