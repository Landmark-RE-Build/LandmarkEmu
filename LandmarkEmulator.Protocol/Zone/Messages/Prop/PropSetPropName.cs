// PropBase 0xED sub 0x19 (C→S): the owner names a prop (Phase 4 lane L3; read by hand in
// Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetPropName, PropBase 0xED sub 0x19 (u8), C→S (writer FUN_1435fca20; 0.589 the same) [P]. Layout: <c>{str name
    /// (up to 128), u64 prop}</c>; read guid-first until 2026-10-17 (audit-wire-b.md #2). The name travels in the prop's
    /// PropData and in PlayerUpdate 0x7C, which floats it over the prop for everyone.
    /// <para>Lenient for short bodies: one under 12 bytes reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>), and so does one with fewer than 8 bytes after the name (the name read, those bytes in
    /// <see cref="Tail"/>); both are ignored, as the old reader skipped them. Strict for the name: a length past the end
    /// does not read (the old reader threw on it). Bytes after the guid were never read (<see cref="Tail"/>).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.SetPropName, Direction.ToServer)]
    public sealed class PropSetPropName : ZoneMessage
    {
        public string Name { get; set; } = "";
        public ulong Prop { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>Whether a short body still held the name (Read stopped after it), kept for <see cref="Write"/>.</summary>
        private bool nameRead = true;

        public override void Read(GamePacketReader reader)
        {
            nameRead = false;
            if (reader.BytesRemaining < 12)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Name = reader.ReadStr();
            nameRead = true;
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
            // Truncated: what Read consumed, the name when the body held it, then the Tail (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated || nameRead)
                writer.WriteStr(Name);
            if (!Truncated)
                writer.WriteU64(Prop);
            writer.WriteBytes(Tail);
        }
    }
}
