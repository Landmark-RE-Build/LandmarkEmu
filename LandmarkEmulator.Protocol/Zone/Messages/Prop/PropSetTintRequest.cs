// PropBase 0xED sub 0x16 (C→S): the build tray's tint tab tints props (Phase 4 lane L3; read by hand in
// Game/Fixtures/Props.Edit.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetTintRequest, PropBase 0xED sub 0x16 (u8), C→S [P]. Layout: <c>{u32 count, count × u64 prop, u64 player, u32
    /// tint alias hash}</c>; hash 0 (or one the palette does not have) clears the tint. The server tints the player's own
    /// props and shows everyone on the landscape (PlayerUpdate 0x7A SetPropTint).
    /// <para>Strict for the count: a body shorter than it does not read (the old reader threw on it). Lenient after it:
    /// a count over <see cref="MaxProps"/>, or a body too short for the count's guids, the player and the hash, reads as
    /// <see cref="ZoneMessage.Truncated"/> (the bytes after the count in <see cref="Tail"/>, no guid read) and is
    /// ignored, as the old reader returned. Bytes after the hash were never read (<see cref="Tail"/>).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.SetTintRequest, Direction.ToServer)]
    public sealed class PropSetTintRequest : ZoneMessage
    {
        /// <summary>The most props one request may tint (more: the request is ignored).</summary>
        public const uint MaxProps = 256;

        public List<ulong> Props { get; set; } = new();
        /// <summary>The player's guid as the client sends it (never read).</summary>
        public ulong Player { get; set; }
        public uint AliasHash { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The count the client sent, kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private uint sentCount;

        public override void Read(GamePacketReader reader)
        {
            uint count = reader.ReadU32();
            sentCount = count;
            if (count > MaxProps || reader.BytesRemaining < count * 8 + 12)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Props = new List<ulong>((int)count);
            for (uint i = 0; i < count; i++)
                Props.Add(reader.ReadU64());
            Player = reader.ReadU64();
            AliasHash = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed the count and the Tail; Write gives back the same (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (Truncated)
            {
                writer.WriteU32(sentCount);
                writer.WriteBytes(Tail);
                return;
            }
            writer.WriteU32((uint)Props.Count);
            foreach (ulong prop in Props)
                writer.WriteU64(prop);
            writer.WriteU64(Player);
            writer.WriteU32(AliasHash);
            writer.WriteBytes(Tail);
        }
    }
}
