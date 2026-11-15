// Command 0x1E sub 0x433 (C→S): delete an item by its id (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Items.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketDeleteItemById, Command 0x1E sub 0x433, C→S (writer FUN_143390200) [P layout]; no 0.695 command builds it
    /// (the builder FUN_1433c7690 has no caller). Layout: <c>{u32, u32, u64 target, tail}</c>, read as {item, count}
    /// [I]. Read leniently, never throwing (CommandAdminReads): a body that ends before the last field is all <see
    /// cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure path
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.DeleteItemById, Direction.ToServer)]
    public sealed class CommandDeleteItemById : ZoneMessage
    {
        /// <summary>The item definition [I].</summary>
        public uint Item { get; set; }
        /// <summary>0 is taken as 1 [I].</summary>
        public uint Count { get; set; }
        public ulong Target { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU32(out uint item)
                && reader.TryReadU32(out uint count)
                && reader.TryReadU64(out ulong target)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Item = item;
            Count = count;
            Target = target;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(Item);
                writer.WriteU32(Count);
                writer.WriteU64(Target);
            }
            writer.WriteBytes(Tail);
        }
    }
}
