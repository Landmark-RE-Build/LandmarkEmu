// Claims 0xF9 sub 0x18 (S→C): the answer to a contest entry (rewrite Phase 4 lane L2, the sub's owner). Sent by
// Game/Economy/Contests.cs, Game/WorldChannel/RemoteCommerceService.cs and the commerce service (the Economy lane's files).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SubmitContestEntryResults, ClaimsBase 0xF9 sub 0x18 (u8), S→C [P] (reader FUN_142d08640): <c>{bool ok, str
    /// site name, str contest name}</c>. The answer to SubmitContestEntry (0x41); false shows the client's contest
    /// submission failure.
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SubmitContestEntryResults, Direction.ToClient)]
    public sealed class ClaimsSubmitContestEntryResults : ZoneMessage
    {
        /// <summary>Whether the site was entered.</summary>
        public bool Success { get; set; }

        /// <summary>The site's name ("" when there is no such site).</summary>
        public string SiteName { get; set; } = "";

        /// <summary>The contest's name.</summary>
        public string ContestName { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Success = reader.ReadBool();
            SiteName = reader.ReadStr();
            ContestName = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Success);
            writer.WriteStr(SiteName);
            writer.WriteStr(ContestName);
        }
    }
}
