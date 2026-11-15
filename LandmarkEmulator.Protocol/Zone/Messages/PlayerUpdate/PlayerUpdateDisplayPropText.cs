// PlayerUpdate 0x26 sub 0x79 (S→C): a prop or a story creature shows text (Phase 4 lane L3; written by hand in
// Game/Fixtures/Props.Text.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// DisplayPropText, PlayerUpdate 0x26 sub 0x79, S→C (0.695 reader FUN_142c27f40, dispatcher case 0x78 →
    /// FUN_142f859b0; 0.589 reader FUN_142b8e6c0, handler FUN_142ee6ce0) [P]. Layout: <c>{u64 question id, u64 speaker,
    /// str text, u32 mode, u32 seconds, bool question}</c>.
    /// <list type="bullet">
    ///   <item><see cref="QuestionId"/> / <see cref="Question"/>: new in 0.695, handed to the speech bubble
    ///     (FUN_142ebfcb0): a question (modes 4 / 5 only) shows Yes / No, answered by Prop 0xED sub 0x1D
    ///     NpcDialogResponse with the id. Plain text: 0 and false.</item>
    ///   <item><see cref="Speaker"/>: the prop (0.589's only u64), or any entity the client knows (FUN_142f859b0 looks it
    ///     up in the client's actor table: a story creature speaks itself).</item>
    ///   <item><see cref="Mode"/>: 1 the text window (HudStateManager:OnOpenTextDisplay), 2 on screen (FFF6AA), 3 chat
    ///     "[prop name] says: text", 4 a bubble over the speaker, 5 bubble and chat.</item>
    ///   <item><see cref="Seconds"/>: how long; 0 or less uses the client's default.</item>
    /// </list>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.DisplayPropText, Direction.ToClient)]
    public sealed class PlayerUpdateDisplayPropText : ZoneMessage
    {
        public ulong QuestionId { get; set; }
        public ulong Speaker { get; set; }
        public string Text { get; set; } = "";
        public uint Mode { get; set; }
        public uint Seconds { get; set; }
        public bool Question { get; set; }

        public override void Read(GamePacketReader reader)
        {
            QuestionId = reader.ReadU64();
            Speaker = reader.ReadU64();
            Text = reader.ReadStr();
            Mode = reader.ReadU32();
            Seconds = reader.ReadU32();
            Question = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(QuestionId);
            writer.WriteU64(Speaker);
            writer.WriteStr(Text);
            writer.WriteU32(Mode);
            writer.WriteU32(Seconds);
            writer.WriteBool(Question);
        }
    }
}
