// Claims 0xF9 sub 8 (S→C): the Site Management window's rows (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Upkeep.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimManagmentData, ClaimsBase 0xF9 sub 8 (u8), S→C [P] (reader FUN_142d00990): <c>{u64 UpkeepSecondsLeftAtRate,
    /// u32 n, n × ClientClaimManagmentItem}</c>. The 0.695 window lists one row per site (claimsListDS), then the
    /// "Place this build site" rows and the Buy row from the upkeep data (sub 0xA)
    /// (ClaimManagementWindowDocumentClass.as 113-129, 281-334).
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.ClaimManagmentData, Direction.ToClient)]
    public sealed class ClaimsClaimManagmentData : ZoneMessage
    {
        /// <summary>UpkeepSecondsLeftAtRate.</summary>
        public ulong UpkeepSecondsLeft { get; set; }
        public List<ClaimsManagementItem> Sites { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            UpkeepSecondsLeft = reader.ReadU64();
            Sites = reader.ReadRecords<ClaimsManagementItem>(ClaimsManagementItem.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(UpkeepSecondsLeft);
            writer.WriteRecords(Sites);
        }
    }
}
