using LandmarkEmulator.Shared.Network.Packets;

namespace LandmarkEmulator.Shared.Network.Message.Model
{
    /// <summary>
    /// SOE MultiPacket: length-prefixed sub-packets (each a whole SOE packet, opcode included; <see cref="ReadLength"/>
    /// has the length forms), behind the compression flag on a compression-enabled session. Write is the mirror of Read
    /// since rewrite step W3.8 (it threw before: the server builds its own multi-packets in the output stream); it writes
    /// the flag 0 (uncompressed body, which the client also takes) where Read accepts either, so a compressed packet
    /// reads back to the same sub-packets but not to the same bytes. For the parser and the tests.
    /// </summary>
    [ProtocolMessage(ProtocolMessageOpcode.MultiPacket, useEncryption: true)]
    public class MultiPacket : IProtocol
    {
        protected static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public List<ProtocolPacket> Packets { get; } = new();

        public void Read(ProtocolPacketReader reader, PacketOptions options)
        {
            byte[] raw = reader.GetRemainingData();
            if (raw.Length > 0)
                reader.ReadBytes((uint)raw.Length);

            // Method-1 wire: flag + (raw | zlib). Inflate before length-prefixed subpackets.
            // Subpackets never carry their own SOE compression flag.
            byte[] body = options.Compression && !options.IsSubpacket
                ? SoeCompression.UnwrapBody(raw, compressionEnabled: true)
                : raw;

            var inner = new ProtocolPacketReader(body);
            while (inner.BytesRemaining > 2)
            {
                int before = inner.BytesRemaining;
                if (!TryReadPacket(inner, options))
                    break;
                if (inner.BytesRemaining >= before)
                {
                    log.Warn($"MultiPacket made no progress ({inner.BytesRemaining} bytes left); stopping");
                    break;
                }
            }
        }

        private bool TryReadPacket(ProtocolPacketReader reader, PacketOptions options)
        {
            uint nextLength = ReadLength(reader);
            if (nextLength == 0 || nextLength > reader.BytesRemaining)
                return false;

            Packets.Add(new ProtocolPacket(reader.ReadBytes(nextLength),
                new PacketOptions
                {
                    IsSubpacket = true,
                    Compression = false
                }));
            return true;
        }

        /// <summary>
        /// A sub-packet length: one byte below 0xFF; 0xFF + u16 big-endian; 0xFF 0xFF 0xFF + u32 big-endian (client
        /// reader FUN_142ad35e0). The client also sends a 255-byte sub-packet with the single byte 0xFF (seen
        /// 2026-10-13: "FF 00 09 02 3F …" = 255 bytes of Data seq 0x023F). Misreading it as 0xFF + u16 0x0009 cut
        /// the packet apart, the reliable stream never got that sequence and the client timed out 90 s later. The
        /// long forms are only used from 0xFE up (writer FUN_142ad3650), and every SOE packet starts 00 01..00 1D, so
        /// 0xFF followed by a u16 below 0xFE is the single-byte form.
        /// </summary>
        internal static uint ReadLength(ProtocolPacketReader reader)
        {
            var data = reader.GetRemainingData();
            uint dataLength = reader.ReadByte();
            if (dataLength != 0xFF || data.Length < 3)
                return dataLength;
            if (data[1] == 0xFF && data[2] == 0xFF)
            {
                if (data.Length < 7)
                    return 0;
                reader.ReadUShort();
                return reader.ReadUInt();
            }
            uint longForm = (uint)(data[1] << 8 | data[2]);
            if (longForm < 0xFE)
                return 0xFF;
            reader.ReadUShort();
            return longForm;
        }

        public void Write(ProtocolPacketWriter writer, PacketOptions options)
        {
            if (options.Compression && !options.IsSubpacket)
                writer.Write((byte)0);
            foreach (ProtocolPacket packet in Packets)
            {
                uint length = (uint)packet.Data.Length + 2u;
                WriteLength(writer, length);
                writer.Write((ushort)packet.Opcode);
                writer.WriteBytes(packet.Data);
            }
        }

        /// <summary>
        /// A sub-packet length the way <see cref="ReadLength"/> reads it back (the client's writer FUN_142ad3650): one byte
        /// below 0xFE, 0xFF + u16 big-endian below 0xFFFF, else 0xFF 0xFF 0xFF + u32 big-endian.
        /// </summary>
        internal static void WriteLength(ProtocolPacketWriter writer, uint length)
        {
            if (length < 0xFE)
                writer.Write((byte)length);
            else if (length < 0xFFFF)
            {
                writer.Write((byte)0xFF);
                writer.Write((ushort)length);
            }
            else
            {
                writer.Write((byte)0xFF);
                writer.Write((ushort)0xFFFF);
                writer.Write(length);
            }
        }
    }
}
