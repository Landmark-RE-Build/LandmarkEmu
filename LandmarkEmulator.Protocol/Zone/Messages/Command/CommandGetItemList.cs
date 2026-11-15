// Command 0x1E sub 0x434 (C→S): the admin /item list (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Items.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketGetItemList, Command 0x1E sub 0x434, C→S (writer FUN_143390590) [P]. Layout: <c>{u64 target, u32}</c>; the
    /// u32 was never read and is part of the <see cref="Tail"/>. Read leniently, never throwing (CommandAdminReads): a
    /// body that ends before the last field is all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set,
    /// and the admin gate runs before the old failure path (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.GetItemList, Direction.ToServer)]
    public sealed class CommandGetItemList : ZoneMessage
    {
        public ulong Target { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU64(out ulong target)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Target = target;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Target);
            }
            writer.WriteBytes(Tail);
        }
    }
}
