// Command 0x1E sub 0x3EB (C→S): the admin /item delete and undelete (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Items.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketDeleteItem, Command 0x1E sub 0x3EB, C→S (writer FUN_143390000) [P]: /item delete and /item undelete.
    /// Layout: <c>{u64 item guid, u64 target, u8 undelete, tail}</c>. Read leniently, never throwing
    /// (CommandAdminReads): a body that ends before the last field is all <see cref="Tail"/>, with <see
    /// cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure path
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.DeleteItem, Direction.ToServer)]
    public sealed class CommandDeleteItem : ZoneMessage
    {
        /// <summary>The stack's guid.</summary>
        public ulong ItemGuid { get; set; }
        public ulong Target { get; set; }
        /// <summary>Non-zero: undelete.</summary>
        public byte Undelete { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU64(out ulong itemGuid)
                && reader.TryReadU64(out ulong target)
                && reader.TryReadU8(out byte undelete)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            ItemGuid = itemGuid;
            Target = target;
            Undelete = undelete;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(ItemGuid);
                writer.WriteU64(Target);
                writer.WriteU8(Undelete);
            }
            writer.WriteBytes(Tail);
        }
    }
}
