// PacketLayoutTests.L4.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L4 lane (Progression) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        /// <summary>PlayerUpdate 0x35 MemberStatus: u64 guid, bool member, consumed exactly (FUN_142c25ad0).</summary>
        [Fact]
        public void MemberStatus_GuidThenBool()
            => Assert.Equal(new Layout().U64(0x10).Bool(true).ToArray(), Wire.Write(Membership.MemberStatus(0x10, true)));
    }
}
