// WireString.cs: a length-prefixed wire string kept as its exact bytes (rewrite step S1, the definitions skeleton).
// For the definition records of Zone/Records/Definitions/ (docs/refactor-plan.md, "Static data"): a field whose
// captured bytes are not valid UTF-8 must still be written back byte for byte.

using System.Text.Unicode;

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// A string field as the bytes the wire carries. <see cref="GamePacketReader.ReadString"/> decodes UTF-8 and
    /// replaces an invalid sequence with U+FFFD, so a captured string with such bytes would come back changed when
    /// written; this type keeps the bytes and decodes only for display.
    ///
    /// <para><b>When to use it.</b> A definition record uses plain <c>string</c> fields by default: its codec test
    /// (dump → Read → Write == dump) proves every captured string survives. Only a field the test shows to be lossy
    /// becomes a <see cref="WireString"/>. In the definition JSON (LandmarkEmulator.Definitions, DefinitionJson) a valid
    /// value is a plain JSON string and any other one is <c>{"$bytes": "&lt;base64&gt;"}</c>.</para>
    ///
    /// <para>There is deliberately no implicit conversion <i>to</i> <c>string</c>: <c>writer.Write(value)</c> would then
    /// compile, pick <c>Write(string)</c> and re-encode the decoded text, losing the bytes this type exists to keep.
    /// Use <see cref="Write"/> / <see cref="WriteShort"/> and <see cref="Text"/>.</para>
    /// </summary>
    public readonly struct WireString : IEquatable<WireString>
    {
        private static readonly UTF8Encoding Utf8Lossy = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

        private readonly byte[] bytes;

        /// <summary>A string of exactly these bytes (copied).</summary>
        public WireString(ReadOnlySpan<byte> utf8) => bytes = utf8.ToArray();

        /// <summary>The UTF-8 encoding of a text.</summary>
        public static WireString FromText(string text) => new(Encoding.UTF8.GetBytes(text ?? ""));

        /// <summary>The empty string (also what <c>default(WireString)</c> is).</summary>
        public static WireString Empty => default;

        /// <summary>The bytes as on the wire (without the length prefix).</summary>
        public ReadOnlySpan<byte> Bytes => bytes;

        /// <summary>The number of bytes (the value of the length prefix).</summary>
        public int ByteCount => bytes?.Length ?? 0;

        /// <summary>Whether the bytes are valid UTF-8 (then <see cref="Text"/> encodes back to exactly them).</summary>
        public bool IsValidUtf8 => Utf8.IsValid(Bytes);

        /// <summary>The text (an invalid sequence shows as U+FFFD, as <see cref="GamePacketReader.ReadString"/> gives it).</summary>
        public string Text => ByteCount == 0 ? "" : Utf8Lossy.GetString(bytes);

        /// <summary>A copy of the bytes.</summary>
        public byte[] ToArray() => Bytes.ToArray();

        /// <summary>A text as its UTF-8 bytes.</summary>
        public static implicit operator WireString(string text) => FromText(text);

        /// <summary>Reads a string with a u32 length prefix (the layout of <see cref="GamePacketReader.ReadString"/>).</summary>
        public static WireString Read(GamePacketReader reader) => new(reader.ReadBytes(reader.ReadUInt()));

        /// <summary>Reads a string with a u16 length prefix (the layout of <see cref="GamePacketReader.ReadShortLengthString"/>).</summary>
        public static WireString ReadShort(GamePacketReader reader) => new(reader.ReadBytes(reader.ReadUShort()));

        /// <summary>Writes the u32 length and the bytes (the layout of <see cref="GamePacketWriter.Write(string)"/>).</summary>
        public void Write(GamePacketWriter writer)
        {
            writer.Write((uint)ByteCount);
            writer.WriteBytes(ToArray());
        }

        /// <summary>Writes the u16 length and the bytes.</summary>
        public void WriteShort(GamePacketWriter writer)
        {
            if (ByteCount > ushort.MaxValue)
                throw new InvalidOperationException($"A u16-length string holds at most {ushort.MaxValue} bytes, not {ByteCount}.");
            writer.Write((ushort)ByteCount);
            writer.WriteBytes(ToArray());
        }

        public bool Equals(WireString other) => Bytes.SequenceEqual(other.Bytes);

        public override bool Equals(object obj) => obj is WireString other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.AddBytes(Bytes);
            return hash.ToHashCode();
        }

        public static bool operator ==(WireString left, WireString right) => left.Equals(right);

        public static bool operator !=(WireString left, WireString right) => !left.Equals(right);

        /// <summary>The <see cref="Text"/>.</summary>
        public override string ToString() => Text;
    }
}
