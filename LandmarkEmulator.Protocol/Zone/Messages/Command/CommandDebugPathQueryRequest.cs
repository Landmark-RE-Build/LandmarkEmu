// Command 0x1E sub 0x4A7 (C→S): the PathFindVisualize tool's path query (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Monitor.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketDebugPathQueryRequest, Command 0x1E sub 0x4A7, C→S [P]: the "PathFindVisualize" build tool's cursor
    /// VoxelPathFindVisualizeCursor (vtable 0x1447e9400; click handler FUN_14379b600): the first click stores the start
    /// (+0x230 ← cursor point +0x1B0), the second the end (+0x240) and sends, writer FUN_14379adb0. Layout: <c>{vec4 start,
    /// vec4 end, u8 flag, tail}</c> (+0x20, +0x30, +0x40 ← cursor +0x268, toggled by FUN_14379b790; its meaning is not
    /// found yet). The reply 0x4A8 DebugPathQueryResponse has no reader in 0.695. Read leniently, never throwing: a body
    /// under the 33 bytes is all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set (the server logs it and
    /// answers nothing, as before).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.DebugPathQueryRequest, Direction.ToServer)]
    public sealed class CommandDebugPathQueryRequest : ZoneMessage
    {
        public float StartX { get; set; }
        public float StartY { get; set; }
        public float StartZ { get; set; }

        /// <summary>The start's fourth component (the cursor point's w); never read.</summary>
        public float StartW { get; set; }

        public float EndX { get; set; }
        public float EndY { get; set; }
        public float EndZ { get; set; }

        /// <summary>The end's fourth component; never read.</summary>
        public float EndW { get; set; }

        /// <summary>The cursor's flag (+0x268); its meaning is not found yet.</summary>
        public byte Flag { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it was under 33 bytes.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = reader.BytesRemaining < 33;
            if (!Truncated)
            {
                StartX = reader.ReadF32();
                StartY = reader.ReadF32();
                StartZ = reader.ReadF32();
                StartW = reader.ReadF32();
                EndX = reader.ReadF32();
                EndY = reader.ReadF32();
                EndZ = reader.ReadF32();
                EndW = reader.ReadF32();
                Flag = reader.ReadU8();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteF32(StartX);
                writer.WriteF32(StartY);
                writer.WriteF32(StartZ);
                writer.WriteF32(StartW);
                writer.WriteF32(EndX);
                writer.WriteF32(EndY);
                writer.WriteF32(EndZ);
                writer.WriteF32(EndW);
                writer.WriteU8(Flag);
            }
            writer.WriteBytes(Tail);
        }
    }
}
