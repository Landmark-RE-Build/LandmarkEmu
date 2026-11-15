// PacketLayoutTests.L13.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L13 lane (Command 0x1E) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        /// <summary>
        /// Command 0x1E is u16 sub, then the body: a sub without a model reaches the family's fallback (CommandHandler.Other)
        /// with the sub and the body after it, as the retired legacy CommandRequest read them (Phase 5, lane L13).
        /// </summary>
        [Fact]
        public void Command_U16SubThenBody()
        {
            FakeWorld.EnsureMessageTable();
            byte[] packet = Wire.Hex("1E 00 ED 03 01 02 03");
            ZoneDispatch<WorldSession> result = ZoneMessageManager.Instance.Dispatcher.Decode(null, packet, Direction.ToServer);
            Assert.Equal(ZoneDispatchOutcome.Fallback, result.Outcome);
            SubMessage message = Assert.IsType<SubMessage>(result.Message);
            Assert.Equal(0x3EDu, message.Sub);
            Assert.Equal(new byte[] { 1, 2, 3 }, message.Body.ToArray());
        }
    }
}
