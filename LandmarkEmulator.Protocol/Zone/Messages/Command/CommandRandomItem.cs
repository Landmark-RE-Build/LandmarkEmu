// Command 0x1E sub 0x4F3 (C→S): the admin /item random (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Items.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketRandomItem, Command 0x1E sub 0x4F3 (the id table's Random_0x4F3; named after the client class, as <see
    /// cref="CommandRandom"/> is sub 0x5B), C→S (writer FUN_143390d20) [P]. Layout: <c>{u32 item, i32 catalyst, u32
    /// count, tail}</c>. Read leniently, never throwing (CommandAdminReads): a body that ends before the last field is
    /// all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old
    /// failure path (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.Random_0x4F3, Direction.ToServer)]
    public sealed class CommandRandomItem : ZoneMessage
    {
        /// <summary>The item definition.</summary>
        public uint Item { get; set; }
        /// <summary>-1 by default (no roll table here).</summary>
        public int Catalyst { get; set; }
        /// <summary>0 is taken as 1.</summary>
        public uint Count { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU32(out uint item)
                && reader.TryReadU32(out uint catalyst)
                && reader.TryReadU32(out uint count)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Item = item;
            Catalyst = (int)catalyst;
            Count = count;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(Item);
                writer.WriteI32(Catalyst);
                writer.WriteU32(Count);
            }
            writer.WriteBytes(Tail);
        }
    }
}
