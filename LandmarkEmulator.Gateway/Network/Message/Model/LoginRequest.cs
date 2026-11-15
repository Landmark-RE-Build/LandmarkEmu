namespace LandmarkEmulator.Gateway.Network.Message.Model
{
    /// <summary>The gateway's LoginRequest {u64 character, string ticket, string protocol, string build}, client to server.</summary>
    [GatewayMessage(GatewayMessageOpcode.LoginRequest, ProtocolVersion.ExternalGatewayApi_3)]
    public class LoginRequest : IReadable, IWritable
    {
        public ulong CharacterId { get; set; }
        public string ServerTicket { get; set; } = "";
        public string ClientProtocol { get; set; } = "";
        public string ClientBuild { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            CharacterId    = reader.ReadULong();
            ServerTicket   = reader.ReadString();
            ClientProtocol = reader.ReadString();
            ClientBuild    = reader.ReadString();
        }

        /// <summary>The mirror of <see cref="Read"/> (for the parser and the tests).</summary>
        public void Write(GamePacketWriter writer)
        {
            writer.Write(CharacterId);
            writer.Write(ServerTicket);
            writer.Write(ClientProtocol);
            writer.Write(ClientBuild);
        }
    }
}
