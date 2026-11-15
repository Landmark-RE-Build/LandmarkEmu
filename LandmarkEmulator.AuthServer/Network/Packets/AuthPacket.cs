namespace LandmarkEmulator.AuthServer.Network.Packets
{
    public class AuthPacket
    {
        /// <summary>
        /// Total size including the header and payload.
        /// </summary>
        public uint Size { get; protected set; }
        public AuthMessageOpcode Opcode { get; protected set; }

        public byte[] Data { get; protected set; }

        public AuthPacket(byte[] data)
        {
            var reader = new GamePacketReader(data);

            Opcode = (AuthMessageOpcode)reader.ReadByte();
            Data = reader.ReadBytes(reader.BytesRemaining);
            Size = (uint)Data.Length;
        }

        public AuthPacket(AuthMessageOpcode opcode, IWritable message)
        {
            Opcode = opcode;

            var writer = new GamePacketWriter();
            message.Write(writer);

            Data = writer.ToArray();
            Size = (uint)Data.Length;
        }
    }
}
