namespace LandmarkEmulator.Shared.Network.Message.Model
{
    /// <summary>
    /// SOE SessionRequest, client to server: u32 protocol version, u32 session id, u32 UDP length, then the protocol name
    /// null-terminated (all big endian). Write is the mirror of Read since rewrite step W3.8 (it threw before: the server
    /// never sends one); for the parser and the tests.
    /// </summary>
    [ProtocolMessage(ProtocolMessageOpcode.SessionRequest, useEncryption: false)]
    public class SessionRequest : IProtocol
    {
        /// <summary>Wire u32be protocol version (Live: 3). Historically misnamed CRCLength.</summary>
        public uint ProtocolVersion { get; set; }
        public uint SessionId { get; set; }
        public uint UdpLength { get; set; }
        public string Protocol { get; set; } = "";

        public void Read(ProtocolPacketReader reader, PacketOptions options)
        {
            ProtocolVersion = reader.ReadUInt();
            SessionId       = reader.ReadUInt();
            UdpLength       = reader.ReadUInt();
            Protocol        = reader.ReadNullTerminatedString();
        }

        public void Write(ProtocolPacketWriter writer, PacketOptions options)
        {
            writer.Write(ProtocolVersion);
            writer.Write(SessionId);
            writer.Write(UdpLength);
            writer.WriteNullTerminatedString(Protocol);
        }
    }
}
