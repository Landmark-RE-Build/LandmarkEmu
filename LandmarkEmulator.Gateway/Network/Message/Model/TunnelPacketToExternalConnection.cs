namespace LandmarkEmulator.Gateway.Network.Message.Model
{
    /// <summary>
    /// A zone packet tunnelled to the client (opcode 5; the channel is in the gateway header's top bits, not in the body):
    /// the body is the zone packet whole. Server to client (<see cref="GatewayMessageAttribute.ServerOnly"/>: Read is for
    /// the parser and the tests).
    /// </summary>
    [GatewayMessage(GatewayMessageOpcode.TunnelPacketToExternalConnection, ProtocolVersion.ExternalGatewayApi_3, ServerOnly = true)]
    public class TunnelPacketToExternalConnection : IWritable, IReadable
    {
        public byte Channel { get; set; }
        public byte[] Data { get; set; } = Array.Empty<byte>();

        public void Read(GamePacketReader reader) => Data = reader.ReadBytes(reader.BytesRemaining);

        public void Write(GamePacketWriter writer) => writer.WriteBytes(Data);
    }
}
