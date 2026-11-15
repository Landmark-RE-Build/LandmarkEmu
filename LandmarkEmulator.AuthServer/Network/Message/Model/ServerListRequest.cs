namespace LandmarkEmulator.AuthServer.Network.Message.Model
{
    [AuthMessage(AuthMessageOpcode.ServerListRequest, ProtocolVersion.LOGIN_ALL)]
    public class ServerListRequest : IReadable, IWritable
    {
        public void Read(GamePacketReader reader)
        {
        }

        /// <summary>No body (the mirror of <see cref="Read"/>, for the parser and the tests).</summary>
        public void Write(GamePacketWriter writer)
        {
        }
    }
}
