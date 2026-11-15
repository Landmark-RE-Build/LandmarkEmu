// PacketLayoutTests.L8.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L8 lane (Economy) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        // ---- Client → server readers: a [P] body is read whole -----------------------------------------------------------

        /// <summary>PacketClientInGamePurchase 0xD0: u32, u32, u32 [P] (writer FUN_1435ebe10).</summary>
        [Fact]
        public void ClientInGamePurchase_ThreeU32()
        {
            var (msg, left) = Wire.Read<ClientInGamePurchase>(new Layout().U32(1).U32(2).U32(0).ToArray());
            Assert.Equal((1u, 2u, 0u), (msg.First, msg.Second, msg.Third));
            Assert.Equal(0u, left);
        }

        /// <summary>
        /// ClientInGamePurchase 0xD0 on a short body: the fields it is too short for read as 0 (Truncated) and the bytes
        /// left are the Tail, as the old reader (each u32 only while four bytes remain).
        /// </summary>
        [Theory]
        [InlineData("01000000020000000300000009", 1u, 2u, 3u, false, "09")]
        [InlineData("010000000200", 1u, 0u, 0u, true, "0200")]
        [InlineData("05", 0u, 0u, 0u, true, "05")]
        public void ClientInGamePurchase_LenientWhenShort(string hex, uint first, uint second, uint third, bool truncated, string tail)
        {
            var (msg, left) = Wire.Read<ClientInGamePurchase>(Convert.FromHexString(hex));
            Assert.Equal((first, second, third, truncated, tail), (msg.First, msg.Second, msg.Third, msg.Truncated, Convert.ToHexString(msg.Tail)));
            Assert.Equal(0u, left);
        }

        /// <summary>PlayerUpdate 0x4B cPlayerInGamePurchaseResult: u32, u32, u32 (reader FUN_142c25490) [P].</summary>
        [Fact]
        public void PlayerInGamePurchaseResult_ThreeU32()
            => Assert.Equal(new Layout().U32(1_004_419).U32(1).U32(7).ToArray(),
                Wire.Write(w => new PlayerUpdatePlayerInGamePurchaseResult { First = 1_004_419, Second = 1, Code = 7 }.Write(w)));

        /// <summary>AddClientPortraitCrc 0x75: u32 crc [P]; a body too short for it reads as 0 (Truncated, kept as the Tail).</summary>
        [Theory]
        [InlineData("0DF0FECA", 0xCAFEF00Du, false, "")]
        [InlineData("785634120909", 0x12345678u, false, "0909")]
        [InlineData("ABCD", 0u, true, "ABCD")]
        [InlineData("", 0u, true, "")]
        public void AddClientPortraitCrc_U32_LenientWhenShort(string hex, uint crc, bool truncated, string tail)
        {
            var (msg, left) = Wire.Read<AddClientPortraitCrc>(Convert.FromHexString(hex));
            Assert.Equal((crc, truncated, tail), (msg.Crc, msg.Truncated, Convert.ToHexString(msg.Tail)));
            Assert.Equal(0u, left);
        }
    }
}
