// Claims 0xF9 sub 0x30 (S→C): the result of deleting a site (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Lifecycle.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// DeleteClaimItemReply, ClaimsBase 0xF9 sub 0x30 (u8), S→C [P] (reader FUN_142d00b70): <c>{u64 id, u32
    /// result}</c>; client FUN_142d29200: 2 = done, 0x12 "must be on the same Landscape", 0x14 "site has a game
    /// object", others "Unable to recover build site".
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.DeleteClaimItemReply, Direction.ToClient)]
    public sealed class ClaimsDeleteClaimItemReply : ZoneMessage
    {
        public ulong Claim { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteU32(Result);
        }
    }
}
