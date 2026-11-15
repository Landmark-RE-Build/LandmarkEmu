namespace LandmarkEmulator.AuthServer.Network.Message.Model
{
    /// <summary>
    /// CharacterDeleteReply: {u64 character, u32 status, string payload}. Read is its mirror (it skipped the payload before
    /// W3.8, when nothing called it); the server sends this reply and never takes one (<see cref="AuthMessageAttribute.ServerOnly"/>).
    /// </summary>
    [AuthMessage(AuthMessageOpcode.CharacterDeleteReply, ProtocolVersion.LOGIN_ALL, ServerOnly = true)]
    public class CharacterDeleteReply : IWritable, IReadable
    {
        public ulong CharacterId { get; set; }
        public uint Status { get; set; }
        public string Payload { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            CharacterId = reader.ReadULong();
            Status = reader.ReadUInt();
            Payload = reader.ReadString();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(CharacterId);
            writer.Write(Status);
            writer.Write(Payload);
        }
    }
}
