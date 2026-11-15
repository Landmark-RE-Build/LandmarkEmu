// Command 0x1E sub 0x4A (S→C): one item definition (rewrite Phase 5, lane L13; Game/Inventory/ItemDefinitionManager.cs built it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketItemDefinitionReply, Command 0x1E sub 0x4A, S→C [P]: the answer to <see cref="CommandItemDefinitionRequest"/>.
    /// Layout: <c>{u32 size, entry}</c>, the entry as in the login list (<see cref="CommandItemDefinitions"/>: u16
    /// compressed size, u16 decompressed size, LZ4 block). The client adds it (0.695 FUN_143356cf0 with the refresh flag)
    /// and drops its pending request.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ItemDefinitionReply, Direction.ToClient)]
    public sealed class CommandItemDefinitionReply : ZoneMessage
    {
        /// <summary>The definition's list entry; the u32 in front of it is its length.</summary>
        public byte[] Entry { get; set; } = Array.Empty<byte>();
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint size = reader.ReadU32();
            if (size > reader.BytesRemaining)
                throw new System.IO.EndOfStreamException($"ItemDefinitionReply: an entry of {size} bytes, {reader.BytesRemaining} left.");
            Entry = reader.ReadBytes(size);
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32((uint)Entry.Length);
            writer.WriteBytes(Entry);
            writer.WriteBytes(Tail);
        }
    }
}
