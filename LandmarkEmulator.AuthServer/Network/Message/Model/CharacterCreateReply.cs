namespace LandmarkEmulator.AuthServer.Network.Message.Model
{
    [AuthMessage(AuthMessageOpcode.CharacterCreateReply, ProtocolVersion.LOGIN_ALL)]
    public class CharacterCreateReply : IWritable, IReadable
    {
        public CharacterCreateResult Result { get; set; }
        public ulong CharacterId { get; set; }

        public void Read(GamePacketReader reader)
        {
            Result = (CharacterCreateResult)reader.ReadUInt();
            CharacterId = reader.ReadULong();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write((uint)Result);
            writer.Write(CharacterId);
        }
    }
}
