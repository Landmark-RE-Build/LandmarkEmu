// AddClientPortraitCrc 0x75 (C→S, no sub): the checksum of the portrait the client is about to upload (rewrite Phase 4
// lane L8, the per-family recipe in docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AddClientPortraitCrc, 0x75, C→S, no sub (ScreenshotManager::PostPortraitToHttp) [P]. Layout: <c>{u32 crc}</c>, the
    /// CRC-32 of the portrait.png the client posts next to ClientConfig [Portrait] UploadUrl. The world keeps it for that
    /// character's upload check (Game.Characters.Portraits.Announce, or the commerce service's PortraitService with the
    /// forwarded body); nothing is answered.
    /// <para>Lenient, as the server always read it: a body shorter than the checksum reads as 0 with
    /// <see cref="ZoneMessage.Truncated"/> set (and is kept as 0); bytes after it are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.AddClientPortraitCrc, Direction.ToServer)]
    public sealed class AddClientPortraitCrc : ZoneMessage
    {
        /// <summary>The CRC-32 of portrait.png (0 when the body was too short).</summary>
        public uint Crc { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU32(out uint crc))
                Truncated = true;
            Crc = crc;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (docs/packets/recipe.md).
            if (!Truncated)
                writer.WriteU32(Crc);
            writer.WriteBytes(Tail);
        }
    }
}
