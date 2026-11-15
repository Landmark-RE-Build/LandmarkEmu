// Command 0x1E sub 0x52 (C→S): a teleport request with a heading (rewrite Phase 5, lane L13; Game/World/TeleportRequests.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketTeleportToLocationEx, Command 0x1E sub 0x52, C→S (0.695 writer FUN_14338dd40, built by FUN_1433c80a0)
    /// [P]. Layout: <c>{vec4 position, vec4 rotation, vec4, tail}</c>: the admin /location x y z with a heading. The
    /// rotation is (axis · sin(h/2), cos(h/2)) about the up axis [I]; the third vec4 was never read and is part of the
    /// <see cref="Tail"/>. Read leniently, as before: a body shorter than the 16-byte position is all <see cref="Tail"/>,
    /// with <see cref="ZoneMessage.Truncated"/> set (still answered in place), and the rotation is read only when 16 more
    /// bytes follow the position (<see cref="HasRotation"/>). See <see cref="CommandTeleportToLocation"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.TeleportToLocationEx, Direction.ToServer)]
    public sealed class CommandTeleportToLocationEx : ZoneMessage
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        /// <summary>The position's fourth component; the server never read it.</summary>
        public float W { get; set; }

        /// <summary>The body held the rotation (at least 32 bytes).</summary>
        public bool HasRotation { get; set; }

        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }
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
                HasRotation = reader.BytesRemaining >= 16;
                if (HasRotation)
                {
                    RotationX = reader.ReadF32();
                    RotationY = reader.ReadF32();
                    RotationZ = reader.ReadF32();
                    RotationW = reader.ReadF32();
                }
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
                if (HasRotation)
                {
                    writer.WriteF32(RotationX);
                    writer.WriteF32(RotationY);
                    writer.WriteF32(RotationZ);
                    writer.WriteF32(RotationW);
                }
            }
            writer.WriteBytes(Tail);
        }
    }
}
