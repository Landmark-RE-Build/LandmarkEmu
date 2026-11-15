// PropBase 0xED sub 0x15 (S→C): a sign's text for its editor (Phase 4 lane L3; written by hand in
// Game/Fixtures/Props.Text.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EditPropTextReply, PropBase 0xED sub 0x15 (u8), S→C (reader FUN_142f097d0) [P]. Layout: <c>{u64 player, u64 prop,
    /// str text, u32, bool}</c>. The answer to <see cref="PropEditPropTextRequest"/>; it always opens the editor
    /// (HudStateManager:OnOpenTextEdit).
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.EditPropTextReply, Direction.ToClient)]
    public sealed class PropEditPropTextReply : ZoneMessage
    {
        public ulong Player { get; set; }
        public ulong Prop { get; set; }
        public string Text { get; set; } = "";
        /// <summary>A u32 the server sends 0 [?].</summary>
        public uint Unknown0 { get; set; }
        /// <summary>A bool the server sends true [?].</summary>
        public bool Unknown1 { get; set; } = true;

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            Prop = reader.ReadU64();
            Text = reader.ReadStr();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            writer.WriteU64(Prop);
            writer.WriteStr(Text ?? "");
            writer.WriteU32(Unknown0);
            writer.WriteBool(Unknown1);
        }
    }
}
