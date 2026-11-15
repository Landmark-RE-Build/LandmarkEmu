// Claims 0xF9 sub 7 (S→C): the result of a confirmed placement (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlaceClaimComplete, ClaimsBase 0xF9 sub 7 (u8), S→C [P] (reader FUN_142d08a50): <c>{u32 result (2 = placed),
    /// claim record}</c>.
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.PlaceClaimComplete, Direction.ToClient)]
    public sealed class ClaimsPlaceClaimComplete : ZoneMessage
    {
        /// <summary>2 placed; a refusal shows its text.</summary>
        public uint Result { get; set; }
        public ClaimsRecord Claim { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Claim = reader.ReadRecord<ClaimsRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            writer.WriteRecord(Claim);
        }
    }
}
