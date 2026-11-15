// Claims 0xF9 sub 1 (S→C): the light list of every site on the landscape (rewrite Phase 4 lane L2; written by hand
// in Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SendAllClaimBasicInfo, ClaimsBase 0xF9 sub 1 (u8), S→C [P] (reader FUN_142d08ce0, handler FUN_142d34900):
    /// <c>{u64, u32 n, n × ClientClaimBasicData}</c>. The client keeps the sites in its site index (claims manager
    /// +0x1c0, FUN_142d134f0) and shows them on the map (FUN_142cd78a0). The answer to RequestAllClaimBasicInfo (0x19).
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SendAllClaimBasicInfo, Direction.ToClient)]
    public sealed class ClaimsSendAllClaimBasicInfo : ZoneMessage
    {
        public ulong Unknown0 { get; set; }
        public List<ClaimsBasicData> Sites { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU64();
            Sites = reader.ReadRecords<ClaimsBasicData>(ClaimsBasicData.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Unknown0);
            writer.WriteRecords(Sites);
        }
    }
}
