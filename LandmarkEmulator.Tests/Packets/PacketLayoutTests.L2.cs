// PacketLayoutTests.L2.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L2 lane (Sites) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        /// <summary>
        /// Claims 0x18 SubmitContestEntryResults: the model writes the base u16 0xF9, the u8 sub 0x18 and {bool ok, str
        /// site, str contest} (Game/Economy/Contests and the commerce service send the model).
        /// </summary>
        [Theory]
        [InlineData(true, "Owner's Claim", "Spring Build-Off")]
        [InlineData(false, "", "")]
        public void SubmitContestEntryResults_HasItsLayout(bool ok, string site, string contest)
            => Assert.Equal(new Layout().U16(0xF9).U8(0x18).Bool(ok).Str(site).Str(contest).ToArray(),
                LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(new ClaimsSubmitContestEntryResults { Success = ok, SiteName = site, ContestName = contest }));
    }
}
