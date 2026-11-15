// DefinitionJson.cs: the one JSON setup of the definitions (docs/refactor-plan.md, "Static data"): the serializer
// options, reading and writing a definition file, and the hashes the manifest and the world database use.

using System.Text.Encodings.Web;
using System.Text.Json.Serialization.Metadata;

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// How definitions are written as JSON, in one place, so a value survives a round trip exactly (an entry read from
    /// a file and written back gives the same file; a wire record put through JSON writes the same bytes):
    /// <list type="bullet">
    ///   <item>properties in camelCase, in declaration order; every public read/write property is written, nulls
    ///     included; get-only properties are not (a computed value is not data). Fields are not serialized: entry
    ///     types use properties;</item>
    ///   <item>u64 / i64 as decimal strings (exact in any editor); other integers as numbers;</item>
    ///   <item>f32 / f64 as the shortest number that parses back to the same bits; NaN / infinity refused unless the
    ///     kind allows them (<see cref="DefinitionKindAttribute.AllowNonFinite"/>, then <c>{"$f32": "hex bits"}</c>);
    ///     vectors and quaternions as arrays of such numbers;</item>
    ///   <item><c>byte[]</c> (an opaque blob) as <c>{"$bytes": "base64"}</c>; a <c>WireString</c> as a plain string,
    ///     or <c>$bytes</c> when its bytes are not valid UTF-8;</item>
    ///   <item>enums by name (an undefined value as its number, so a wire value nobody named yet survives);</item>
    ///   <item>strict reading: no comments, no trailing commas, no duplicate properties, and an unknown property is an
    ///     error (a typo in an admin's file must not silently drop a field); non-ASCII text is written as is.</item>
    /// </list>
    /// </summary>
    public static class DefinitionJson
    {
        private static readonly JsonSerializerOptions strict = Create(allowNonFinite: false);
        private static readonly JsonSerializerOptions allowingNonFinite = Create(allowNonFinite: true);

        /// <summary>The empty JSON object (the envelope of a file without one).</summary>
        public static readonly JsonElement EmptyObject = JsonDocument.Parse("{}").RootElement.Clone();

        private static readonly JsonDocumentOptions DocumentOptions = new()
        {
            AllowTrailingCommas = false,
            CommentHandling = JsonCommentHandling.Disallow,
            AllowDuplicateProperties = false,
            MaxDepth = 64,
        };

        private static readonly HashSet<string> FileProperties = new(StringComparer.Ordinal)
        {
            "$schema", "kind", "schemaVersion", "meta", "envelope", "entries",
        };

        private static JsonSerializerOptions Create(bool allowNonFinite)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DictionaryKeyPolicy = null,
                WriteIndented = false,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                NumberHandling = JsonNumberHandling.Strict,
                ReadCommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
                AllowDuplicateProperties = false,
                IncludeFields = false,
                IgnoreReadOnlyProperties = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.Never,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
                PropertyNameCaseInsensitive = false,
                MaxDepth = 64,
                TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            };
            options.Converters.Add(new UInt64AsStringConverter());
            options.Converters.Add(new Int64AsStringConverter());
            options.Converters.Add(new SingleConverter(allowNonFinite));
            options.Converters.Add(new DoubleConverter(allowNonFinite));
            options.Converters.Add(new BytesConverter());
            options.Converters.Add(new WireStringConverter());
            foreach (JsonConverter converter in VectorConverters.Create(allowNonFinite))
                options.Converters.Add(converter);
            options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: true));
            options.MakeReadOnly();
            return options;
        }

        /// <summary>The serializer options (non-finite floats refused). Read-only.</summary>
        public static JsonSerializerOptions Options => strict;

        /// <summary>The options for a kind that does / does not allow non-finite floats.</summary>
        public static JsonSerializerOptions OptionsFor(bool allowNonFinite) => allowNonFinite ? allowingNonFinite : strict;

        /// <summary>The options for a kind's entries.</summary>
        public static JsonSerializerOptions OptionsFor(DefinitionKindInfo kind) => OptionsFor(kind.AllowNonFinite);

        // ---- values ---------------------------------------------------------------------------------------------

        /// <summary>A value as compact JSON text.</summary>
        public static string Serialize<T>(T value, JsonSerializerOptions options = null)
            => JsonSerializer.Serialize(value, options ?? strict);

        /// <summary>A value from JSON text.</summary>
        public static T Deserialize<T>(string json, JsonSerializerOptions options = null)
            => JsonSerializer.Deserialize<T>(json, options ?? strict);

        /// <summary>
        /// A value written to JSON and read back: what a load of a saved file gives. A codec test checks that the
        /// round-tripped record still writes the captured bytes.
        /// </summary>
        public static T RoundTrip<T>(T value, JsonSerializerOptions options = null) => Deserialize<T>(Serialize(value, options), options);

        /// <summary>An entry as a JSON element (its kind's options).</summary>
        public static JsonElement ToElement(object entry, DefinitionKindInfo kind)
            => JsonSerializer.SerializeToElement(entry, kind.EntryType, OptionsFor(kind));

        /// <summary>Lower-case hex SHA-256 of an entry's canonical JSON (the per-row hash of the world database).</summary>
        public static string EntryHash(object entry, DefinitionKindInfo kind) => CanonicalJson.Sha256(ToElement(entry, kind));

        /// <summary>An envelope read as a typed value.</summary>
        public static T Envelope<T>(JsonElement envelope, JsonSerializerOptions options = null)
            => envelope.ValueKind == JsonValueKind.Undefined ? default : envelope.Deserialize<T>(options ?? strict);

        /// <summary>A typed value as an envelope (it must serialize to a JSON object).</summary>
        public static JsonElement EnvelopeOf<T>(T value, JsonSerializerOptions options = null)
        {
            JsonElement element = JsonSerializer.SerializeToElement(value, options ?? strict);
            if (element.ValueKind != JsonValueKind.Object)
                throw new DefinitionException($"An envelope is a JSON object; {typeof(T).Name} serializes to {element.ValueKind}.");
            return element;
        }

        // ---- the kind hash --------------------------------------------------------------------------------------

        /// <summary>
        /// The hash of a kind's content: lower-case hex SHA-256 of the canonical JSON of
        /// <c>{"entries": [...], "envelope": {...}, "kind": "...", "schemaVersion": n}</c>, entries in order. The
        /// file split, the file layout, <c>"$schema"</c> and <c>"meta"</c> do not count: the same data in other files
        /// or with other remarks hashes the same; any change of a value or of the order does not.
        /// </summary>
        public static string KindHash(DefinitionKindInfo kind, int schemaVersion, JsonElement envelope, IEnumerable<object> entries)
        {
            JsonSerializerOptions options = OptionsFor(kind);
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            {
                writer.WriteStartObject();
                writer.WritePropertyName("entries");
                writer.WriteStartArray();
                foreach (object entry in entries)
                    CanonicalJson.Write(writer, JsonSerializer.SerializeToElement(entry, kind.EntryType, options));
                writer.WriteEndArray();
                writer.WritePropertyName("envelope");
                CanonicalJson.Write(writer, envelope.ValueKind == JsonValueKind.Undefined ? EmptyObject : envelope);
                writer.WriteString("kind", kind.Kind);
                writer.WriteNumber("schemaVersion", schemaVersion);
                writer.WriteEndObject();
            }
            return CanonicalJson.Hex(SHA256.HashData(stream.ToArray()));
        }

        // ---- files ----------------------------------------------------------------------------------------------

        /// <summary>The <c>"kind"</c> of a definition file (null when the text is not a definition file).</summary>
        public static string PeekKind(ReadOnlyMemory<byte> utf8)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(utf8, DocumentOptions);
                return document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("kind", out JsonElement kind) && kind.ValueKind == JsonValueKind.String
                    ? kind.GetString() : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Reads a definition file of a known kind. Checks: a JSON object with only the envelope properties; the
        /// <c>"kind"</c> is this kind; <c>"schemaVersion"</c> is the one the code reads; <c>"entries"</c> is an array of
        /// entries that deserialize strictly. Throws <see cref="DefinitionException"/> naming the file and entry.
        /// </summary>
        public static DefinitionFile ReadFile(ReadOnlyMemory<byte> utf8, DefinitionKindInfo kind, string path = null)
        {
            string where = path ?? $"a '{kind.Kind}' file";
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(utf8, DocumentOptions);
            }
            catch (JsonException e)
            {
                throw new DefinitionException($"{where}: not valid JSON: {e.Message}", e);
            }
            using (document)
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                    throw new DefinitionException($"{where}: a definition file is a JSON object.");
                foreach (JsonProperty property in root.EnumerateObject())
                    if (!FileProperties.Contains(property.Name))
                        throw new DefinitionException($"{where}: unknown top-level property '{property.Name}' (allowed: {string.Join(", ", FileProperties)}).");

                string fileKind = root.TryGetProperty("kind", out JsonElement k) && k.ValueKind == JsonValueKind.String ? k.GetString() : null;
                if (fileKind != kind.Kind)
                    throw new DefinitionException($"{where}: \"kind\" is '{fileKind ?? "(missing)"}', expected '{kind.Kind}'.");
                if (!root.TryGetProperty("schemaVersion", out JsonElement v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out int schemaVersion))
                    throw new DefinitionException($"{where}: \"schemaVersion\" (an integer) is missing.");
                if (schemaVersion != kind.Schema)
                    throw new DefinitionException($"{where}: schema version {schemaVersion}, but the code reads version {kind.Schema} of '{kind.Kind}'"
                        + " (an older file needs the kind's upgrader; a newer one needs newer code).");

                string schemaRef = null;
                if (root.TryGetProperty("$schema", out JsonElement s))
                    schemaRef = s.ValueKind == JsonValueKind.String ? s.GetString()
                        : throw new DefinitionException($"{where}: \"$schema\" is a string.");

                DefinitionMeta meta = root.TryGetProperty("meta", out JsonElement m) ? ReadMeta(m, where) : new DefinitionMeta();

                JsonElement envelope = EmptyObject;
                if (root.TryGetProperty("envelope", out JsonElement e))
                {
                    if (e.ValueKind != JsonValueKind.Object)
                        throw new DefinitionException($"{where}: \"envelope\" is a JSON object.");
                    envelope = e.Clone();
                }

                if (!root.TryGetProperty("entries", out JsonElement list) || list.ValueKind != JsonValueKind.Array)
                    throw new DefinitionException($"{where}: \"entries\" (an array) is missing.");
                JsonSerializerOptions options = OptionsFor(kind);
                var entries = new List<object>(list.GetArrayLength());
                int index = 0;
                foreach (JsonElement item in list.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                        throw new DefinitionException($"{where}: entry {index} is not a JSON object.");
                    try
                    {
                        entries.Add(item.Deserialize(kind.EntryType, options));
                    }
                    catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException or FormatException)
                    {
                        throw new DefinitionException($"{where}: entry {index}: {ex.Message}", ex);
                    }
                    index++;
                }

                return new DefinitionFile
                {
                    SchemaRef = schemaRef,
                    Kind = fileKind,
                    SchemaVersion = schemaVersion,
                    Meta = meta,
                    Envelope = envelope,
                    Entries = entries,
                    Path = path,
                };
            }
        }

        private static DefinitionMeta ReadMeta(JsonElement element, string where)
        {
            if (element.ValueKind != JsonValueKind.Object)
                throw new DefinitionException($"{where}: \"meta\" is a JSON object.");
            var meta = new DefinitionMeta();
            foreach (JsonProperty property in element.EnumerateObject())
            {
                bool known = property.Name is "source" or "provenance" or "notes";
                if (known && property.Value.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                    throw new DefinitionException($"{where}: meta.{property.Name} is a string.");
                string text = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : null;
                switch (property.Name)
                {
                    case "source": meta.Source = text; break;
                    case "provenance": meta.Provenance = text; break;
                    case "notes": meta.Notes = text; break;
                    default:
                        (meta.Extra ??= new Dictionary<string, JsonElement>(StringComparer.Ordinal))[property.Name] = property.Value.Clone();
                        break;
                }
            }
            return meta;
        }

        /// <summary>
        /// Writes a definition file in the one layout the tools produce: two-space indented envelope, one entry per
        /// line (compact), LF line endings, a final newline; <c>"meta"</c> and <c>"envelope"</c> compact with sorted
        /// keys. Writing a file that was read gives the same bytes.
        /// </summary>
        public static byte[] WriteFile(DefinitionFile file, DefinitionKindInfo kind)
        {
            if (file.Kind != null && file.Kind != kind.Kind)
                throw new DefinitionException($"A '{file.Kind}' file cannot be written as kind '{kind.Kind}'.");
            JsonSerializerOptions options = OptionsFor(kind);
            var text = new StringBuilder();
            text.Append("{\n");
            if (file.SchemaRef != null)
                text.Append("  \"$schema\": ").Append(JsonSerializer.Serialize(file.SchemaRef, strict)).Append(",\n");
            text.Append("  \"kind\": ").Append(JsonSerializer.Serialize(kind.Kind, strict)).Append(",\n");
            text.Append("  \"schemaVersion\": ").Append(file.SchemaVersion.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            text.Append("  \"meta\": ").Append(MetaText(file.Meta ?? new DefinitionMeta())).Append(",\n");
            JsonElement envelope = file.Envelope.ValueKind == JsonValueKind.Undefined ? EmptyObject : file.Envelope;
            if (envelope.ValueKind != JsonValueKind.Object)
                throw new DefinitionException($"Kind '{kind.Kind}': the envelope is a JSON object.");
            text.Append("  \"envelope\": ").Append(CanonicalJson.ToText(envelope)).Append(",\n");
            IReadOnlyList<object> entries = file.Entries ?? Array.Empty<object>();
            if (entries.Count == 0)
                text.Append("  \"entries\": []\n");
            else
            {
                text.Append("  \"entries\": [\n");
                for (int i = 0; i < entries.Count; i++)
                {
                    object entry = entries[i] ?? throw new DefinitionException($"Kind '{kind.Kind}': entry {i} is null.");
                    if (!kind.EntryType.IsInstanceOfType(entry))
                        throw new DefinitionException($"Kind '{kind.Kind}': entry {i} is a {entry.GetType().Name}, not a {kind.EntryType.Name}.");
                    text.Append("    ").Append(JsonSerializer.Serialize(entry, kind.EntryType, options)).Append(i + 1 < entries.Count ? ",\n" : "\n");
                }
                text.Append("  ]\n");
            }
            text.Append("}\n");
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text.ToString());
        }

        private static string MetaText(DefinitionMeta meta)
        {
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            {
                writer.WriteStartObject();
                if (meta.Source != null)
                    writer.WriteString("source", meta.Source);
                if (meta.Provenance != null)
                    writer.WriteString("provenance", meta.Provenance);
                if (meta.Notes != null)
                    writer.WriteString("notes", meta.Notes);
                if (meta.Extra != null)
                    foreach (KeyValuePair<string, JsonElement> extra in meta.Extra.OrderBy(p => p.Key, StringComparer.Ordinal))
                    {
                        writer.WritePropertyName(extra.Key);
                        CanonicalJson.Write(writer, extra.Value);
                    }
                writer.WriteEndObject();
            }
            return Encoding.UTF8.GetString(stream.ToArray());
        }
    }
}
