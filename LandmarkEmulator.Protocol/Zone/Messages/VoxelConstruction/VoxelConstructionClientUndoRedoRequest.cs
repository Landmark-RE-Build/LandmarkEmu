// VoxelConstructionBase 0xF4 sub 3 (C→S): undo or redo the player's last build edit (rewrite Phase 4 lane L7; the
// layout Game/Construction/Building.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelConstructionPacketClientUndoRedoRequest, 0xF4 sub 3, C→S [P]. Layout: <c>{u32 action}</c>, 0 undo, 1 redo
    /// (any other value is taken as an undo, as the server always did). Sent for Ctrl+Z / Ctrl+Y and the build top
    /// bar's undo and redo buttons. The server takes back or puts again the newest step of the player's own edit list
    /// (Game/Construction/Building, UndoRedo) and answers a refused step with Response (sub 7) and the
    /// UndoStackChange (ToolBase 0x117) that follows every step.
    /// <para>Lenient, as the server read it: a body under 4 bytes reads as <see cref="ZoneMessage.Truncated"/> (every
    /// byte in <see cref="Tail"/>), and the server counts it as unanswered; bytes after the action are
    /// <see cref="Tail"/>, which the server never read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.ClientUndoRedoRequest, Direction.ToServer)]
    public sealed class VoxelConstructionClientUndoRedoRequest : ZoneMessage
    {
        /// <summary>The <see cref="Action"/> of a redo; anything else is an undo.</summary>
        public const uint Redo = 1;

        /// <summary>0 undo, 1 redo.</summary>
        public uint Action { get; set; }
        /// <summary>Bytes after the action (the whole body when it is too short for one).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 4)
                Truncated = true;
            else
                Action = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteU32(Action);
            writer.WriteBytes(Tail);
        }
    }
}
