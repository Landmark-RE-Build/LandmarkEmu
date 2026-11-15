namespace LandmarkEmulator.AuthServer.Network.Message.Model
{
    [AuthMessage(AuthMessageOpcode.CharacterDeleteRequest, ProtocolVersion.LOGIN_ALL)]
    public class CharacterDeleteRequest : IReadable, IWritable
    {
        public ulong CharacterId { get; set; }

        public void Read(GamePacketReader reader)
        {
            CharacterId = reader.ReadULong();
        }

        /// <summary>The mirror of <see cref="Read"/> (for the parser and the tests).</summary>
        public void Write(GamePacketWriter writer) => writer.Write(CharacterId);
    }
}
