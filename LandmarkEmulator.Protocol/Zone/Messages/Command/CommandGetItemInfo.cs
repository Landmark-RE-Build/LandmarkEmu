// Command 0x1E sub 0x48A (C→S): the admin /item check (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Items.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketGetItemInfo, Command 0x1E sub 0x48A, C→S (writer FUN_1433903a0) [P]. Layout: <c>{u64 target, u32 item,
    /// tail}</c>. Read leniently, never throwing (CommandAdminReads): a body that ends before the last field is all
    /// <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure
    /// path (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.GetItemInfo, Direction.ToServer)]
    public sealed class CommandGetItemInfo : ZoneMessage
    {
        public ulong Target { get; set; }
        /// <summary>The item definition.</summary>
        public uint Item { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU64(out ulong target) && reader.TryReadU32(out uint item)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Target = target;
            Item = item;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Target);
                writer.WriteU32(Item);
            }
            writer.WriteBytes(Tail);
        }
    }
}
