// Command 0x1E sub 0x51 (C→S): a teleport request (rewrite Phase 5, lane L13; Game/World/TeleportRequests.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketTeleportToLocation, Command 0x1E sub 0x51, C→S (0.695 writer FUN_14338db30, built by FUN_1433c80a0) [P].
    /// Layout: <c>{vec4 position, tail}</c>: the Escape menu's "Evac to Safety" (the point the client chose) and the admin
    /// /location and map teleport. The client stops moving until a TeleportToLocation answers it, so every request is
    /// answered (Game/World/TeleportRequests.cs). Read leniently, as before: a body shorter than the 16-byte position is
    /// all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and still answered in place.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.TeleportToLocation, Direction.ToServer)]
    public sealed class CommandTeleportToLocation : ZoneMessage
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        /// <summary>The position's fourth component; the server never read it.</summary>
        public float W { get; set; }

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
            }
            writer.WriteBytes(Tail);
        }
    }
}
