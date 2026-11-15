// PropBase 0xED sub 0x13 (C→S): a sign's / Story Node's new text (Phase 4 lane L3; read by hand in
// Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdatePropTextRequest, PropBase 0xED sub 0x13 (u8), C→S [P]. Layout: <c>{u64 prop, str text}</c>, the text as the
    /// 0.695 editor sends it (tags tokenised; the client filters profanity). No reply: EditPropTextReply always opens
    /// the editor, which the player just closed with Save.
    /// <para>Lenient for short bodies: one under 12 bytes (the guid and a string length) reads as
    /// <see cref="ZoneMessage.Truncated"/> (every byte in <see cref="Tail"/>) and is ignored, as the old reader skipped
    /// it. Strict for the text: a length past the end does not read (the old reader threw on it). Bytes after the text
    /// were never read (<see cref="Tail"/>).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.UpdatePropTextRequest, Direction.ToServer)]
    public sealed class PropUpdatePropTextRequest : ZoneMessage
    {
        public ulong Prop { get; set; }
        public string Text { get; set; } = "";
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 12)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Prop = reader.ReadU64();
            Text = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Prop);
                writer.WriteStr(Text);
            }
            writer.WriteBytes(Tail);
        }
    }
}
