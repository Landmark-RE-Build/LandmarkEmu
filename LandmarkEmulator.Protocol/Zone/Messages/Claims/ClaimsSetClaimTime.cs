// Claims 0xF9 sub 0x40 (C→S): the owner sets a site's time of day (rewrite Phase 4 lane L2; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetClaimTime (ClaimsPacketSetClaimTime), ClaimsBase 0xF9 sub 0x40 (u8), C→S [P] (built by FUN_142d33d30 /
    /// FUN_142d33f90 for Lua SetClaimTimeHour / SetClaimTimeRate): <c>{u64 claim, i32 owner hour, f32 owner rate, i32
    /// visitor hour, f32 visitor rate, u8}</c>.
    /// <para>Strict, as the server read it: a body too short for the fields does not read (the dispatcher drops it);
    /// bytes after them are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SetClaimTime, Direction.ToServer)]
    public sealed class ClaimsSetClaimTime : ZoneMessage
    {
        public ulong Claim { get; set; }
        /// <summary>The owner's hour (-1 = the world clock).</summary>
        public int Hour { get; set; }
        public float Rate { get; set; }
        public int VisitorHour { get; set; }
        public float VisitorRate { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 where it writes one), kept so a
        /// longer body still reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Hour = reader.ReadI32();
            Rate = reader.ReadF32();
            VisitorHour = reader.ReadI32();
            VisitorRate = reader.ReadF32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteI32(Hour);
            writer.WriteF32(Rate);
            writer.WriteI32(VisitorHour);
            writer.WriteF32(VisitorRate);
            writer.WriteBytes(Tail);
        }
    }
}
