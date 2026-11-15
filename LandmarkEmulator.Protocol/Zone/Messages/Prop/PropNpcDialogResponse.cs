// PropBase 0xED sub 0x1D (C→S): a Yes / No question answered (Phase 4 lane L3; read by hand in Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// NpcDialogResponse (PropPacketDialogResponse), PropBase 0xED sub 0x1D (u8), C→S (Lua Prop.OnConfirmNpcDialog / OnDenyNpcDialog, writers FUN_1435fbf80 / FUN_1435fc030) [P]. Layout: <c>{u64 question id, bool accepted}</c>. <see cref="QuestionId"/> is the id the server sent with the question (PlayerUpdate DisplayPropText mode 4); a world NPC or the story tools asked it.
    /// <para>Lenient: a body shorter than the nine bytes reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>) and is ignored without a warning, as the old reader skipped it; <see cref="Write"/> always
    /// writes both.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.NpcDialogResponse, Direction.ToServer)]
    public sealed class PropNpcDialogResponse : ZoneMessage
    {
        public ulong QuestionId { get; set; }
        public bool Accepted { get; set; }
        /// <summary>The bytes after the bool (never read).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 9)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            QuestionId = reader.ReadU64();
            Accepted = reader.ReadBool();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(QuestionId);
                writer.WriteBool(Accepted);
            }
            writer.WriteBytes(Tail);
        }
    }
}
