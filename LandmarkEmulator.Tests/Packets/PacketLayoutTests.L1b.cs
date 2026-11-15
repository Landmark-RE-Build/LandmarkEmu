// PacketLayoutTests.L1b.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L1b lane (Social II) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        /// <summary>CommandPacketSetChatBubbleColor as the server sends it (the model ChatBubbleColor.Colours makes):
        /// Command 0x1E header, u16 sub 0x15, u32 fg, u32 bg, u32 size, u64 guid.</summary>
        [Fact]
        public void ChatBubbleColor_Layout()
        {
            var colours = Private.Call<CommandSetChatBubbleColor>(typeof(ChatBubbleColor), "Colours", 0x31ul, 0xFF0000u, 0x00FF00u, 2u);
            Assert.Equal(new Layout().U16(0x1E).U16(0x15).U32(0xFF0000).U32(0x00FF00).U32(2).U64(0x31).ToArray(),
                LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(colours));
        }
    }
}
