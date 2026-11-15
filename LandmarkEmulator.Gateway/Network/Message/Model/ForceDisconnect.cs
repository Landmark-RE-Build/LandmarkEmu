namespace LandmarkEmulator.Gateway.Network.Message.Model
{
    /// <summary>
    /// ForcedLogout (opcode 4): StringFixed&lt;64&gt; reason (u32 length + characters; reader FUN_143a49fc0). Was written
    /// as a u32, which only worked because 0 reads as an empty string.
    /// </summary>
    [GatewayMessage(GatewayMessageOpcode.ForceDisconnect, ProtocolVersion.ExternalGatewayApi_3, ServerOnly = true)]
    public class ForceDisconnect : IWritable, IReadable
    {
        public string Reason { get; set; } = "";

        /// <summary>The reason string (for the parser and the tests; <see cref="GatewayMessageAttribute.ServerOnly"/>).</summary>
        public void Read(GamePacketReader reader) => Reason = reader.ReadString();

        public void Write(GamePacketWriter writer) => writer.Write(Reason.Length > 64 ? Reason[..64] : Reason);
    }
}
