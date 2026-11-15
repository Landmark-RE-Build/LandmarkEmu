// Command 0x1E sub 0x4B (S→C): the item definition list at world entry (rewrite Phase 5, lane L13; Game/Inventory/ItemDefinitionManager.cs sent the bodies it cached).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketItemDefinitions, Command 0x1E sub 0x4B, S→C [P]: the item definitions the client caches, sent at world
    /// entry as one packet (as the live dump has it) or cut into several (setting ItemDefinitionChunkSize). Layout:
    /// <c>{u32 size (the bytes after it), u32 count, count entries}</c>, each entry <c>{u16 compressed size, u16
    /// decompressed size, LZ4 block}</c>. The entries stay one block of bytes (<see cref="Entries"/>): the server builds
    /// them once (the Definitions project's ItemDefinitionList) and never takes them apart here.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ItemDefinitions, Direction.ToClient)]
    public sealed class CommandItemDefinitions : ZoneMessage
    {
        public uint Count { get; set; }
        /// <summary>The <see cref="Count"/> entries back to back; the size field is their length plus the count's 4 bytes.</summary>
        public byte[] Entries { get; set; } = Array.Empty<byte>();
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint size = reader.ReadU32();
            if (size < 4 || size > reader.BytesRemaining)
                throw new System.IO.InvalidDataException($"ItemDefinitions: size {size}, {reader.BytesRemaining} bytes left.");
            Count = reader.ReadU32();
            Entries = reader.ReadBytes(size - 4);
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32((uint)Entries.Length + 4);
            writer.WriteU32(Count);
            writer.WriteBytes(Entries);
            writer.WriteBytes(Tail);
        }
    }
}
