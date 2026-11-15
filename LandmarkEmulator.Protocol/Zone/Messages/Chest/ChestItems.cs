// The length-prefixed item block of ChestBase 0xFF's list and add packets (Phase 4 lane L3).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The u32 byte length the chest packets put in front of their items (<see cref="ChestInventoryListResponse"/>,
    /// <see cref="ChestItemAdd"/>): the block is written apart, then its length and its bytes. A length beyond the packet
    /// does not read (no allocation from a forged length).
    /// </summary>
    internal static class ChestItems
    {
        public static void WriteBlock(GamePacketWriter writer, Action<GamePacketWriter> write)
        {
            var block = new GamePacketWriter();
            write(block);
            byte[] bytes = block.ToArray();
            writer.WriteU32((uint)bytes.Length);
            writer.WriteBytes(bytes);
        }

        public static GamePacketReader ReadBlock(GamePacketReader reader)
        {
            uint length = reader.ReadU32();
            if (length > reader.BytesRemaining)
                throw new InvalidDataException($"chest item block of {length} bytes, {reader.BytesRemaining} left");
            return new GamePacketReader(reader.ReadBytes(length));
        }
    }
}
