// Command 0x1E sub 0x3F6 (C→S): a teleport request from a player on a mover (rewrite Phase 5, lane L13; Game/World/TeleportRequests.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketTeleportManagedToLocation, Command 0x1E sub 0x3F6, C→S (0.695 writer FUN_14338d910, built by
    /// FUN_1433c80a0 when the player stands on a managed object, actor +0x1459 &amp; 0x10) [P]. Layout: <c>{vec4 position,
    /// u64 mover, tail}</c>. Read leniently, as before: a body shorter than the 16-byte position is all <see cref="Tail"/>,
    /// with <see cref="ZoneMessage.Truncated"/> set (still answered in place), and the mover is read only when 8 more bytes
    /// follow the position (<see cref="HasMover"/>). See <see cref="CommandTeleportToLocation"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.TeleportManagedToLocation, Direction.ToServer)]
    public sealed class CommandTeleportManagedToLocation : ZoneMessage
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        /// <summary>The position's fourth component; the server never read it.</summary>
        public float W { get; set; }

        /// <summary>The body held the mover (at least 24 bytes).</summary>
        public bool HasMover { get; set; }

        public ulong Mover { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = reader.BytesRemaining < 16;
            if (!Truncated)
            {
                X = reader.ReadF32();
                Y = reader.ReadF32();
                Z = reader.ReadF32();
                W = reader.ReadF32();
                HasMover = reader.BytesRemaining >= 8;
                if (HasMover)
                    Mover = reader.ReadU64();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteF32(X);
                writer.WriteF32(Y);
                writer.WriteF32(Z);
                writer.WriteF32(W);
                if (HasMover)
                    writer.WriteU64(Mover);
            }
            writer.WriteBytes(Tail);
        }
    }
}
