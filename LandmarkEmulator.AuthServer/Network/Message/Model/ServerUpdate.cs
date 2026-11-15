namespace LandmarkEmulator.AuthServer.Network.Message.Model
{
    /// <summary>
    /// ServerUpdate (0x0F): one world's entry again, the same layout as a ServerListReply row (client
    /// PacketServerUpdate, reader FUN_14399c690 + bool AllowedAccess). The client replaces that row and character select
    /// re-checks the worlds (EVENT_ON_SERVERS_LIST_UPDATE, CharacterSelection.lua OnServersListUpdate).
    /// </summary>
    [AuthMessage(AuthMessageOpcode.ServerUpdate, ProtocolVersion.LOGIN_ALL, ServerOnly = true)]
    public class ServerUpdate : IWritable, IReadable
    {
        public Server Server { get; set; } = new();

        /// <summary>The mirror of <see cref="Write"/> (for the parser and the tests; <see cref="AuthMessageAttribute.ServerOnly"/>).</summary>
        public void Read(GamePacketReader reader)
        {
            Server = new Server();
            Server.Read(reader);
        }

        public void Write(GamePacketWriter writer) => Server.Write(writer);
    }
}
