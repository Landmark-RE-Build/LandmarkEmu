// TemplateBase 0xF0: the body of the delete and rename requests, whose design guid the server finds by trying the first
// u64s (rewrite Phase 4 lane L7; Game/Construction/Templates.cs read them by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The body of <see cref="TemplateDeleteRequest"/> and <see cref="TemplateRenameRequest"/>, kept whole
    /// (<see cref="Body"/>). Where the design guid stands in them is not traced [?: open lead, the 0.695 builders of subs
    /// 6 and 0xA]: the server tries the u64 at offsets 0, 8 and 16 (<see cref="Candidates"/>) and takes the first that
    /// names one of the player's designs; a rename's name is the string right after that u64
    /// (<see cref="NameAfter"/>). Read takes every byte, so nothing is ever short or left over.
    /// </summary>
    public abstract class TemplateDesignBody : ZoneMessage
    {
        /// <summary>The bytes after the sub, as sent.</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        /// <summary>The u64s that may be the design: those at offsets 0, 8 and 16 that fit in the body, with their offset.</summary>
        public IEnumerable<(int Offset, ulong Guid)> Candidates()
        {
            for (int offset = 0; offset + 8 <= Body.Length && offset <= 16; offset += 8)
                yield return (offset, BitConverter.ToUInt64(Body, offset));
        }

        /// <summary>
        /// The guid the delete answer names when no candidate is a design: the u64 at 8 when the body holds two, else the
        /// one at 0, else 0.
        /// </summary>
        public ulong FallbackGuid => Body.Length >= 8 ? BitConverter.ToUInt64(Body, Body.Length >= 16 ? 8 : 0) : 0ul;

        /// <summary>
        /// The string {i32 length, UTF-8} after the u64 at <paramref name="offset"/>, trimmed, or null when the body does
        /// not hold it (or its length is negative).
        /// </summary>
        public string NameAfter(int offset)
        {
            if (offset + 12 > Body.Length)
                return null;
            int length = BitConverter.ToInt32(Body, offset + 8);
            if (length < 0 || offset + 12 + length > Body.Length)
                return null;
            return System.Text.Encoding.UTF8.GetString(Body, offset + 12, length).Trim();
        }

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();
        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}
