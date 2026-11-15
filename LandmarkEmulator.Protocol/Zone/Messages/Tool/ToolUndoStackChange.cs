// ToolBase 0x117 sub 2 (S→C): the build undo / redo stack (rewrite Phase 4 lane L7; the layout
// Game/Construction/Building.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ToolPacketUndoStackChange, 0x117 sub 2, S→C [P] (0.695 reader FUN_1433b4760, handler in FUN_1433ba050). Layout:
    /// <c>{u32 undo count, u32 redo count, u32 n × str undo history names}</c>. The counts enable the undo / redo
    /// buttons and Ctrl+Z / Ctrl+Y; the names (newest first) fill the Tool.UndoStack list. The server sends the whole
    /// stack after every remembered edit, undo and redo (Game/Construction/Building.SendUndoStack); its undo count is
    /// the number of names.
    /// </summary>
    [ZoneMessage(ZoneBase.Tool, ToolSub.UndoStackChange, Direction.ToClient)]
    public sealed class ToolUndoStackChange : ZoneMessage
    {
        /// <summary>How many edits can be undone.</summary>
        public uint UndoCount { get; set; }
        /// <summary>How many undone edits can be redone.</summary>
        public uint RedoCount { get; set; }
        /// <summary>The undo history's names, newest first.</summary>
        public List<string> Names { get; set; } = new();

        /// <summary>The stack the server sends: one name per undoable edit (the undo count is their number).</summary>
        public static ToolUndoStackChange Of(List<string> names, uint redo)
            => new() { UndoCount = (uint)names.Count, RedoCount = redo, Names = names };

        public override void Read(GamePacketReader reader)
        {
            UndoCount = reader.ReadU32();
            RedoCount = reader.ReadU32();
            Names = reader.ReadList(r => r.ReadStr(), 4);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(UndoCount);
            writer.WriteU32(RedoCount);
            writer.WriteList(Names, (w, name) => w.WriteStr(name));
        }
    }
}
