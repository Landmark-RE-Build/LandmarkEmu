namespace LandmarkEmulator.AuthServer.Network.Message.Model
{
    /// <summary>ForceDisconnect {u32 reason}, server to client (<see cref="AuthMessageAttribute.ServerOnly"/>: Read is for the parser and the tests).</summary>
    [AuthMessage(AuthMessageOpcode.ForceDisconnect, ProtocolVersion.LOGIN_ALL, ServerOnly = true)]
    public class ForceDisconnect : IWritable, IReadable
    {
        public uint Reason { get; set; }

        public void Read(GamePacketReader reader) => Reason = reader.ReadUInt();

        public void Write(GamePacketWriter writer) => writer.Write(Reason);
    }
}
