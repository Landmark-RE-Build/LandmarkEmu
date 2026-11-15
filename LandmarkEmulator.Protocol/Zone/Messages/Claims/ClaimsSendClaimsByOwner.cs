// Claims 0xF9 sub 0xF (S→C): the player's own sites (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SendClaimsByOwner, ClaimsBase 0xF9 sub 0xF (u8), S→C [P] (reader FUN_142d08870; handled in FUN_142d1ff50):
    /// <c>{u64 owner, u32 n, n records}</c>. The client keeps these as the player's own sites (claim manager +0x380),
    /// which the Travel window's My Sites lists, so sites on other landscapes (not in the AOI list) show up too.
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SendClaimsByOwner, Direction.ToClient)]
    public sealed class ClaimsSendClaimsByOwner : ZoneMessage
    {
        public ulong Owner { get; set; }
        public List<ClaimsOwnerRecord> Sites { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Owner = reader.ReadU64();
            Sites = reader.ReadRecords<ClaimsOwnerRecord>(ClaimsOwnerRecord.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Owner);
            writer.WriteRecords(Sites);
        }
    }
}
