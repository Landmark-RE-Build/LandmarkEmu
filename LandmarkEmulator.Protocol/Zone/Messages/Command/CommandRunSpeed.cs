// Command 0x1E sub 0x4D8 (C→S): the admin /runspeed (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketRunspeed, Command 0x1E sub 0x4D8, C→S (command FUN_1433b2a20, writer FUN_14338ba60) [P].
    /// Layout: <c>{f32 speed, tail}</c>: the run speed in metres per second the client worked out (+0x20); 0 means the
    /// client's default. The client can read this sub back (FUN_143391910, same layout); the server never sends it.
    /// Read leniently, never throwing (CommandAdminReads): a body that ends before the last field is all <see
    /// cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure path
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.RunSpeed, Direction.ToServer)]
    public sealed class CommandRunSpeed : ZoneMessage
    {
        /// <summary>Metres per second; 0 = the default.</summary>
        public float Speed { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadF32(out float speed)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Speed = speed;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteF32(Speed);
            }
            writer.WriteBytes(Tail);
        }
    }
}
