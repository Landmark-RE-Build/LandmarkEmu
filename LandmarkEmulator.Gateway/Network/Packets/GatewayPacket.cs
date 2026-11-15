namespace LandmarkEmulator.Gateway.Network.Packets
{
    public class GatewayPacket
    {
        /// <summary>
        /// Total size including the header and payload.
        /// </summary>
        public uint Size { get; protected set; }
        public GatewayMessageOpcode Opcode { get; protected set; }
        public Channel Channel { get; protected set; }

        public byte[] Data { get; protected set; }

        public GatewayPacket(byte[] data)
        {
            var reader = new GamePacketReader(data);

            byte firstByte = reader.ReadByte();
            Opcode = (GatewayMessageOpcode)(firstByte & 0x1F);
            Channel = (Channel)(firstByte >> 5);
            Data = reader.ReadBytes(reader.BytesRemaining);
            Size = (uint)Data.Length;
        }

        /// <param name="channel">Written in the top three bits of the first byte (tunnel packets and ChannelIsRoutable;
        /// 0 for the rest). It used to be left 0 for every packet.</param>
        public GatewayPacket(GatewayMessageOpcode opcode, IWritable message, Channel channel = Channel.Zone)
        {
            Opcode = opcode;
            Channel = channel;

            var writer = new GamePacketWriter();
            message.Write(writer);

            Data = writer.ToArray();
            Size = (uint)Data.Length;
        }
    }
}
