namespace LandmarkEmulator.Gateway.Network.Message.Model
{
    /// <summary>
    /// ChannelIsRoutable (opcode 7, the channel in the first byte): bool isRoutable, bool (meaning not found yet, L70).
    /// The client only logs it (FUN_142d582a0, NetInfo.log "RECEIVED=OnChannelIsRoutable channel=%d isRoutable=%d"),
    /// which makes it a cheap marker in tests of back-end restarts.
    /// </summary>
    [GatewayMessage(GatewayMessageOpcode.ChannelIsRoutable, ProtocolVersion.ExternalGatewayApi_3, ServerOnly = true)]
    public class ChannelIsRoutable : IWritable, IReadable
    {
        public bool IsRoutable { get; set; }
        public bool Second { get; set; }

        /// <summary>The mirror of <see cref="Write"/> (for the parser and the tests; <see cref="GatewayMessageAttribute.ServerOnly"/>).</summary>
        public void Read(GamePacketReader reader)
        {
            IsRoutable = reader.ReadBool();
            Second = reader.ReadBool();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(IsRoutable);
            writer.Write(Second);
        }
    }

    /// <summary>ConnectionIsNotRoutable (opcode 8, no body); the client only logs it (FUN_142d58300).</summary>
    [GatewayMessage(GatewayMessageOpcode.ConnectionIsNotRoutable, ProtocolVersion.ExternalGatewayApi_3, ServerOnly = true)]
    public class ConnectionIsNotRoutable : IWritable, IReadable
    {
        public void Read(GamePacketReader reader)
        {
        }

        public void Write(GamePacketWriter writer)
        {
        }
    }

    /// <summary>
    /// A gateway slash command (opcode 9): the client's ClientCommandPacket with its zone header (1E 00 43 00, string
    /// name, u32 n, n × string). Kept whole for the gateway's command handler.
    /// </summary>
    [GatewayMessage(GatewayMessageOpcode.GatewayCommand, ProtocolVersion.ExternalGatewayApi_3)]
    public class GatewayCommand : IReadable, IWritable
    {
        public byte[] Packet { get; private set; } = Array.Empty<byte>();

        public void Read(GamePacketReader reader)
        {
            Packet = reader.ReadBytes(reader.BytesRemaining);
        }

        /// <summary>The mirror of <see cref="Read"/> (for the parser and the tests).</summary>
        public void Write(GamePacketWriter writer) => writer.WriteBytes(Packet);
    }
}
