// PropBase 0xED sub 5 (C→S): a placed prop taken back from the prop menu (Phase 4 lane L3; read by hand in
// Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PickUp, PropBase 0xED sub 5 (u8), C→S [P]. Layout: <c>{u64 prop, u8 mode}</c>: mode 1 is the menu's Recycle
    /// (Prop.DisassembleObject), 0 Send to Inventory (Prop.PickUpObject); 0.695 FUN_142fb6740 modes 3 / 1, 0.589
    /// FUN_142f17890 (TASKS 6.38). The placement cancel sends it too (PropAccessReply's placement flags). Answered with
    /// <see cref="PropPickUpReply"/>.
    /// <para>Lenient: a body shorter than the guid reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>) and is ignored without a warning, as the old reader skipped it. A body without the mode byte
    /// is Send to Inventory. <see cref="Write"/> always writes the guid.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.PickUp, Direction.ToServer)]
    public sealed class PropPickUp : ZoneMessage
    {
        public ulong Prop { get; set; }
        /// <summary>The bytes after the guid: the u8 mode (and anything after it, never read).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>Recycle: the mode byte is there and not 0.</summary>
        public bool Recycle => Tail.Length > 0 && Tail[0] != 0;

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 8)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Prop = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Prop);
            }
            writer.WriteBytes(Tail);
        }
    }
}
