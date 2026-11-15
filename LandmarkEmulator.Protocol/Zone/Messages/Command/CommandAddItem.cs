// Command 0x1E sub 0x3EA (C→S): the admin /item add (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Items.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketAddItem, Command 0x1E sub 0x3EA, C→S (writer FUN_14338f8c0) [P]; the id table has no name at 0x3EA, the
    /// model is named after the client class. Layout: <c>{u32 item, u32 tint, u32 count, u64 target, u32, u32, u8}</c>;
    /// the last three (0 from the command) were never read and are part of the <see cref="Tail"/>. Read leniently,
    /// never throwing (CommandAdminReads): a body that ends before the last field is all <see cref="Tail"/>, with <see
    /// cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure path
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, 0x3EA, Direction.ToServer)]
    public sealed class CommandAddItem : ZoneMessage
    {
        /// <summary>The item definition.</summary>
        public uint Item { get; set; }
        public uint Tint { get; set; }
        /// <summary>0 is taken as 1.</summary>
        public uint Count { get; set; }
        /// <summary>The target's guid; the no-guid value or the admin's own guid = the admin.</summary>
        public ulong Target { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU32(out uint item)
                && reader.TryReadU32(out uint tint)
                && reader.TryReadU32(out uint count)
                && reader.TryReadU64(out ulong target)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Item = item;
            Tint = tint;
            Count = count;
            Target = target;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(Item);
                writer.WriteU32(Tint);
                writer.WriteU32(Count);
                writer.WriteU64(Target);
            }
            writer.WriteBytes(Tail);
        }
    }
}
