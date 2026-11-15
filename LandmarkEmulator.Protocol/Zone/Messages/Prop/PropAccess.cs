// PropBase 0xED sub 1 (C→S): the prop tool picked a placed prop to move (Phase 4 lane L3; read by hand in Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Access, PropBase 0xED sub 1 (u8), C→S (writers FUN_142f15300 / FUN_142f15550) [P]. Layout: <c>{u64 prop, u64, u32}</c>; the server reads the prop guid only
    /// (<see cref="Tail"/> keeps the rest). The client waits (+0x159) for <see cref="PropAccessReply"/>: the prop's data, or a refusal.
    /// <para>Lenient: a body shorter than the guid reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>) and is ignored without a warning, as the old reader skipped it; <see cref="Write"/> always
    /// writes the guid.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.Access, Direction.ToServer)]
    public sealed class PropAccess : ZoneMessage
    {
        public ulong Prop { get; set; }
        /// <summary>The bytes after the prop guid (a u64 and a u32 the server never read).</summary>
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
