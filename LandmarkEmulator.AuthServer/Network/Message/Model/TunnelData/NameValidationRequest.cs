namespace LandmarkEmulator.AuthServer.Network.Message.Model.TunnelData
{
    /// <summary>
    /// Tunnel type 1, client to server: a character name to check, {string first name, string last name}. Write is the
    /// mirror of Read since rewrite step W3.8 (it wrote nothing before: the server never sends one). GetSize is as it was
    /// (it counts characters, not UTF-8 bytes; nothing calls it).
    /// </summary>
    [TunnelData(TunnelDataType.NameValidationRequest)]
    public class NameValidationRequest : ITunnelData
    {
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";

        public uint GetSize() => (uint)(4u + FirstName.Length + 4u + LastName.Length);

        public void Read(GamePacketReader reader)
        {
            FirstName = reader.ReadString();
            LastName  = reader.ReadString();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(FirstName);
            writer.Write(LastName);
        }
    }
}
