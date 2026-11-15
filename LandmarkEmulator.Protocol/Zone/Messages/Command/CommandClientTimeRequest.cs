// Command 0x1E sub 0x42A (C→S): the admin /clienttime (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketClientTime, Command 0x1E sub 0x42A, C→S (command FUN_1433b55e0, writer FUN_1433897f0 →
    /// FUN_14337f650) [P]. Layout: <c>{u32 mode, u32 a, u32 b, u32 c, tail}</c> (+0x20 .. +0x2C): mode 1 set (a, b, c =
    /// h, m, s), 2 hour (f32 a), 3 pause, 4 sync, 5 warp (f32 a), 6 advance (f32 a hours), 7 reverse (f32 a hours). The
    /// fields are kept as u32 so the echo (<see cref="CommandClientTime"/>) gives them back bit for bit. Read
    /// leniently, never throwing (CommandAdminReads): a body that ends before the last field is all <see cref="Tail"/>,
    /// with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure path
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ClientTime, Direction.ToServer)]
    public sealed class CommandClientTimeRequest : ZoneMessage
    {
        /// <summary>1-7 (see the summary).</summary>
        public uint Mode { get; set; }
        /// <summary>The first value (u32, or the f32 bits).</summary>
        public uint A { get; set; }
        /// <summary>The second value.</summary>
        public uint B { get; set; }
        /// <summary>The third value.</summary>
        public uint C { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU32(out uint mode)
                && reader.TryReadU32(out uint a)
                && reader.TryReadU32(out uint b)
                && reader.TryReadU32(out uint c)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Mode = mode;
            A = a;
            B = b;
            C = c;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(Mode);
                writer.WriteU32(A);
                writer.WriteU32(B);
                writer.WriteU32(C);
            }
            writer.WriteBytes(Tail);
        }
    }
}
