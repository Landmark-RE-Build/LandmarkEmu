namespace LandmarkEmulator.AuthServer.Network.Message.Model.TunnelData
{
    /// <summary>
    /// Tunnel type 2, server to client: the answer to a <see cref="NameValidationRequest"/>, {string first name, string
    /// last name, u32 result}. Read is the mirror of Write since rewrite step W3.8 (it read nothing before: the server
    /// never takes one). GetSize is as it was (characters, not UTF-8 bytes).
    /// </summary>
    [TunnelData(TunnelDataType.NameValidationReply)]
    public class NameValidationReply : ITunnelData
    {
        public NameValidationResult Result { get; set; }
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";

        public uint GetSize() => (uint)(4u + 4u + FirstName.Length + 4u + LastName.Length);

        public void Read(GamePacketReader reader)
        {
            FirstName = reader.ReadString();
            LastName = reader.ReadString();
            Result = (NameValidationResult)reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(FirstName);
            writer.Write(LastName);
            writer.Write((uint)Result);
        }
    }
}
