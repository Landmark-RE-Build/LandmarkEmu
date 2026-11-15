namespace LandmarkEmulator.Gateway.Network.Message.Model
{
    /// <summary>The gateway's LoginReply {bool logged in}, server to client (<see cref="GatewayMessageAttribute.ServerOnly"/>).</summary>
    [GatewayMessage(GatewayMessageOpcode.LoginReply, ProtocolVersion.ExternalGatewayApi_3, ServerOnly = true)]
    public class LoginReply : IWritable, IReadable
    {
        public bool LoggedIn { get; set; }

        public void Read(GamePacketReader reader) => LoggedIn = reader.ReadBool();

        public void Write(GamePacketWriter writer) => writer.Write(LoggedIn);
    }
}
