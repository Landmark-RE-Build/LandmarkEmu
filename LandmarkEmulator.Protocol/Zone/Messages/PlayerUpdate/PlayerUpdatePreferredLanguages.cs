// PlayerUpdate 0x26 sub 0x1A (C→S): PreferredLanguages (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a raw-body model whose handler read the flags by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PreferredLanguages, PlayerUpdate 0x26 sub 0x1A, C→S (Lua SetPreferredLanguage FUN_143518e50 → FUN_142f344b0): the
    /// chat languages the player prefers. Layout: <c>{u64, u32 language flags}</c>; the u64 is not read by the server
    /// (<see cref="Unknown0"/>). Kept on the player (chat language) and logged.
    /// <para>Lenient, as the server always took it: a body shorter than the twelve bytes is
    /// <see cref="ZoneMessage.Truncated"/> (kept whole as the <see cref="Tail"/>; the player keeps the flags they had);
    /// bytes after the flags are the Tail.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.PreferredLanguages, Direction.ToServer)]
    public sealed class PlayerUpdatePreferredLanguages : ZoneMessage
    {
        /// <summary>The first u64 (not read by the server).</summary>
        public ulong Unknown0 { get; set; }
        /// <summary>The language flags.</summary>
        public uint Languages { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 12)
                Truncated = true;
            else
            {
                Unknown0 = reader.ReadU64();
                Languages = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Unknown0);
                writer.WriteU32(Languages);
            }
            writer.WriteBytes(Tail);
        }
    }
}
