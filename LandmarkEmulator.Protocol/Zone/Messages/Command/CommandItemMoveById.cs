// Command 0x1E subs 0x4F2 / 0x4F4 / 0x4FA / 0x4FF / 0x500 (C→S): the admin /item container moves (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Items.cs read them by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The shared layout of the admin /item container moves, C→S [P]: vault / unvault (PacketVaultItemById 0x4F2, writer
    /// FUN_1433910c0), collect / uncollect (PacketCollectionItemById 0x4F4, FUN_14338fe00), vaultcollect / vaultuncollect
    /// (PacketVaultCollectionItemById 0x4FA, FUN_143390ec0), overflow / unoverflow (PacketOverflowItemById 0x4FF,
    /// FUN_143390930), buyback / unbuyback (PacketBuybackItemById 0x500, FUN_14338fa60). Layout: <c>{u64 item (0 = all), u64
    /// target, u8 into, tail}</c>; the item is a stack guid or an item id (the client prints "item id %d"). Read leniently,
    /// never throwing: a body that ends before <see cref="Into"/> is all <see cref="Tail"/>, with
    /// <see cref="ZoneMessage.Truncated"/> set (Game/Operations/AdminCommands.Run).
    /// </summary>
    public abstract class CommandItemMoveById : ZoneMessage
    {
        /// <summary>A stack guid or an item id; 0 = every stack.</summary>
        public ulong Item { get; set; }

        /// <summary>The target's guid; the no-guid value or the admin's own guid = the admin.</summary>
        public ulong Target { get; set; }

        /// <summary>Non-zero: from the bag into the container; 0: back to the bag.</summary>
        public byte Into { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU64(out ulong item) && reader.TryReadU64(out ulong target) && reader.TryReadU8(out byte into)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Item = item;
            Target = target;
            Into = into;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Item);
                writer.WriteU64(Target);
                writer.WriteU8(Into);
            }
            writer.WriteBytes(Tail);
        }
    }
}
