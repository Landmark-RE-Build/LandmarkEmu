// PropBase 0xED sub 0x1B (C→S): a prop's settings window opens (Phase 4 lane L3; read by hand in Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EditSettingsRequest, PropBase 0xED sub 0x1B (u8), C→S (Lua Prop.SetupObject / SetGlowStrength) [P]. Layout: <c>{u64 prop}</c>; the server reads the prop guid only
    /// (<see cref="Tail"/> keeps the rest). Answered with <see cref="PropEditSettingsReply"/> (a Game Table hosting its site's game opens the client's game editor instead).
    /// <para>Lenient: a body shorter than the guid reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>) and is ignored without a warning, as the old reader skipped it; <see cref="Write"/> always
    /// writes the guid.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.EditSettingsRequest, Direction.ToServer)]
    public sealed class PropEditSettingsRequest : ZoneMessage
    {
        public ulong Prop { get; set; }
        /// <summary>The bytes after the prop guid.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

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
