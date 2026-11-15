// SoeModelTests.cs: the SOE protocol models that got their Write in rewrite step W3.8 (SessionRequest, MultiPacket) read
// back what they write. The other SOE models already had both (docs/refactor-plan.md, "Packet models").
using LandmarkEmulator.Shared.Network.Message.Model;
using LandmarkEmulator.Shared.Network.Packets;

namespace LandmarkEmulator.Tests.Packets
{
    public sealed class SoeModelTests
    {
        private static byte[] Write(IProtocol message, PacketOptions options)
        {
            var bytes = new List<byte>();
            message.Write(new ProtocolPacketWriter(bytes), options);
            return bytes.ToArray();
        }

        /// <summary>SessionRequest: u32 version, u32 session, u32 UDP length (big endian), the protocol name null-terminated.</summary>
        [Fact]
        public void SessionRequest_WritesWhatItReads()
        {
            var options = new PacketOptions();
            byte[] wire = Write(new SessionRequest { ProtocolVersion = 3, SessionId = 0x01020304, UdpLength = 512, Protocol = "LoginUdp_10" }, options);
            Assert.Equal(Wire.Hex("00 00 00 03 01 02 03 04 00 00 02 00").Concat(Encoding.ASCII.GetBytes("LoginUdp_10")).Append((byte)0).ToArray(), wire);
            var read = new SessionRequest();
            read.Read(new ProtocolPacketReader(wire), options);
            Assert.Equal((3u, 0x01020304u, 512u, "LoginUdp_10"), (read.ProtocolVersion, read.SessionId, read.UdpLength, read.Protocol));
        }

        /// <summary>
        /// MultiPacket: every sub-packet length form reads back (one byte, 0xFF + u16 from 0xFE up, 0xFF 0xFF 0xFF + u32), with
        /// and without the compression flag; Write gives the bytes Read took (the flag 0 when the session compresses).
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void MultiPacket_WritesWhatItReads(bool compression)
        {
            var options = new PacketOptions { Compression = compression, IsSubpacket = false };
            var multi = new MultiPacket();
            foreach (int size in new[] { 0, 10, 251, 252, 253, 300, 70_000 })
                multi.Packets.Add(new ProtocolPacket(new byte[] { 0x00, 0x09 }.Concat(Enumerable.Range(0, size).Select(i => (byte)i)).ToArray()));
            byte[] wire = Write(multi, options);
            Assert.Equal(compression ? (byte)0 : (byte)2, wire[0]);

            var read = new MultiPacket();
            read.Read(new ProtocolPacketReader(wire), options);
            Assert.Equal(multi.Packets.Select(p => Convert.ToHexString(p.Data)), read.Packets.Select(p => Convert.ToHexString(p.Data)));
            Assert.All(read.Packets, p => Assert.Equal((ProtocolMessageOpcode)0x0009, p.Opcode));
            Assert.Equal(wire, Write(read, options));
        }
    }
}
