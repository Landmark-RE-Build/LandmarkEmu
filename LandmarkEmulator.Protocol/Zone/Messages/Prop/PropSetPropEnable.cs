// PropBase 0xED sub 0x1A (C→S): a light or effect prop switched on or off from the prop menu (Phase 4 lane L3; read by hand in Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetPropEnable, PropBase 0xED sub 0x1A (u8), C→S [P]. Layout: <c>{u64 prop, bool enabled}</c>. The server switches the prop for everyone in the landscape and remembers it.
    /// <para>Lenient: a body shorter than the nine bytes reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>) and is ignored without a warning, as the old reader skipped it; <see cref="Write"/> always
    /// writes both.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.SetPropEnable, Direction.ToServer)]
    public sealed class PropSetPropEnable : ZoneMessage
    {
        public ulong Prop { get; set; }
        public bool Enabled { get; set; }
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
            Prop = reader.ReadU64();
            Enabled = reader.ReadBool();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Prop);
                writer.WriteBool(Enabled);
            }
            writer.WriteBytes(Tail);
        }
    }
}
