// CanonicalJson.cs: the canonical form of a JSON value (sorted keys, no whitespace) and SHA-256 hashes over it, for
// the manifest's per-kind hashes and the per-entry hashes the world database keeps.

using System.Text.Encodings.Web;

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// One spelling per JSON value, so equal content hashes equally whatever the file layout: object properties sorted
    /// by ordinal key, arrays in order, no whitespace, strings re-escaped the one way <see cref="DefinitionJson"/>
    /// writes them, numbers as their text. Numbers are not renormalised: every number in a definition file is written
    /// by the converters of <see cref="DefinitionJson"/>, which already give one spelling per value (a hand-edited
    /// <c>1.50</c> hashes differently from <c>1.5</c> until the file is rewritten).
    /// </summary>
    public static class CanonicalJson
    {
        private static readonly JsonWriterOptions WriterOptions = new()
        {
            Indented = false,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            SkipValidation = false,
        };

        /// <summary>The canonical UTF-8 bytes of a value.</summary>
        public static byte[] ToBytes(JsonElement value)
        {
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, WriterOptions))
                Write(writer, value);
            return stream.ToArray();
        }

        /// <summary>The canonical text of a value.</summary>
        public static string ToText(JsonElement value) => Encoding.UTF8.GetString(ToBytes(value));

        /// <summary>Writes a value in canonical form.</summary>
        public static void Write(Utf8JsonWriter writer, JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Object:
                    writer.WriteStartObject();
                    foreach (JsonProperty property in value.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
                    {
                        writer.WritePropertyName(property.Name);
                        Write(writer, property.Value);
                    }
                    writer.WriteEndObject();
                    break;
                case JsonValueKind.Array:
                    writer.WriteStartArray();
                    foreach (JsonElement item in value.EnumerateArray())
                        Write(writer, item);
                    writer.WriteEndArray();
                    break;
                case JsonValueKind.String:
                    writer.WriteStringValue(value.GetString());
                    break;
                case JsonValueKind.Number:
                    writer.WriteRawValue(value.GetRawText(), skipInputValidation: true);
                    break;
                case JsonValueKind.True:
                    writer.WriteBooleanValue(true);
                    break;
                case JsonValueKind.False:
                    writer.WriteBooleanValue(false);
                    break;
                case JsonValueKind.Null:
                    writer.WriteNullValue();
                    break;
                default:
                    throw new DefinitionException($"A JSON value of kind {value.ValueKind} has no canonical form.");
            }
        }

        /// <summary>Lower-case hex SHA-256 of the canonical bytes of a value.</summary>
        public static string Sha256(JsonElement value) => Hex(SHA256.HashData(ToBytes(value)));

        /// <summary>Lower-case hex of a hash.</summary>
        internal static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();
    }
}
