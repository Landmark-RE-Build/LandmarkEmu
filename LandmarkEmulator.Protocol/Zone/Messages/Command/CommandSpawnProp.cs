// Command 0x1E sub 0x4EA (C→S): the admin /prop (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketSpawnProp, Command 0x1E sub 0x4EA, C→S (command FUN_1433b1e50, writer FUN_14338c210) [P]. Layout:
    /// <c>{u32 count, count × <see cref="CommandSpawnPropEntry"/>, tail}</c>. The client finds the ground under its look-at
    /// point first (FUN_142b7e470 ray cast: "Failed to find ground to spawn Prop.") and prints "Trying to summon prop with
    /// prop ID %d". Read leniently, never throwing: a body without the count is all <see cref="Tail"/>, with
    /// <see cref="ZoneMessage.Truncated"/> set; a body that ends inside a prop keeps the props before it, with
    /// <see cref="PropsTruncated"/> set and the cut-off bytes in the <see cref="Tail"/>: the server places those props and then
    /// fails the command, as its read prop by prop did (Game/Operations/AdminCommands.SpawnProp).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.SpawnProp, Direction.ToServer)]
    public sealed class CommandSpawnProp : ZoneMessage
    {
        /// <summary>The count the client wrote: the number of <see cref="Props"/>, unless the body ended inside the list.</summary>
        public uint Count => PropsTruncated ? readCount : (uint)Props.Count;

        public List<CommandSpawnPropEntry> Props { get; set; } = new();

        /// <summary>The body ended before the count's last prop (the props before it are in <see cref="Props"/>).</summary>
        public bool PropsTruncated { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it held no count.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        private uint readCount;

        public override void Read(GamePacketReader reader)
        {
            Truncated = !reader.TryReadU32(out readCount);
            if (!Truncated)
            {
                for (uint i = 0; i < readCount; i++)
                {
                    if (reader.BytesRemaining < CommandSpawnPropEntry.MinimumSize)
                    {
                        PropsTruncated = true;
                        break;
                    }
                    Props.Add(reader.ReadRecord<CommandSpawnPropEntry>());
                }
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(Count);
                foreach (CommandSpawnPropEntry prop in Props)
                    writer.WriteRecord(prop);
            }
            writer.WriteBytes(Tail);
        }
    }
}
