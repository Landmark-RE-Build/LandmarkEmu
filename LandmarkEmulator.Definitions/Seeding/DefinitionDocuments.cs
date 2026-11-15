// DefinitionDocuments.cs: definitions as the JSON text the world's definition tables hold, and back (rewrite step S7;
// docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// The one way definitions become table text and table text becomes definitions, so the seeder and the database
    /// source agree byte for byte:
    /// <list type="bullet">
    ///   <item>a document is the entry written with its kind's options (<see cref="DefinitionKindInfo.JsonOptions"/>:
    ///     compact, properties in declaration order, every field written), the same values a definition file holds;</item>
    ///   <item>its hash is <see cref="DefinitionJson.EntryHash"/> (canonical JSON, so the layout of a hand-edited
    ///     document does not matter);</item>
    ///   <item>an effective document (<see cref="Effective"/>) is read back with the same options, which refuse unknown
    ///     fields, as a file load does.</item>
    /// </list>
    /// </summary>
    public static class DefinitionDocuments
    {
        /// <summary>A set's entries as (key, document, hash), in order.</summary>
        public static IEnumerable<(string Key, string Json, string Hash)> Of(DefinitionSet set)
        {
            DefinitionKindInfo kind = set.Kind;
            foreach (object entry in set.UntypedEntries)
                yield return (kind.KeyOf(entry), JsonSerializer.Serialize(entry, kind.EntryType, kind.JsonOptions), DefinitionJson.EntryHash(entry, kind));
        }

        /// <summary>A set's envelope as compact JSON text (<c>{}</c> when the kind has none).</summary>
        public static string EnvelopeText(DefinitionSet set) => JsonSerializer.Serialize(set.Envelope);

        /// <summary>The hash of a stored document (lower-case hex SHA-256 of its canonical JSON).</summary>
        public static string Hash(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return CanonicalJson.Sha256(document.RootElement);
        }

        /// <summary>A stored document or patch as a JSON object; anything else is refused, naming the row.</summary>
        public static JsonObject ParseObject(string json, string kind, string key)
        {
            JsonNode node;
            try
            {
                node = JsonNode.Parse(json);
            }
            catch (JsonException e)
            {
                throw new DefinitionException($"Kind '{kind}', row '{key}': not valid JSON: {e.Message}", e);
            }
            return node as JsonObject ?? throw new DefinitionException($"Kind '{kind}', row '{key}': a stored document is a JSON object.");
        }

        /// <summary>
        /// A row's effective document as JSON text, or null for a row left out of the world's definitions
        /// (<see cref="DefinitionRowState.IsLoaded"/>): an added row's patch, else its baseline with the patch applied.
        /// </summary>
        public static string Effective(DefinitionModel row)
        {
            if (!DefinitionRowState.IsLoaded(row.State))
                return null;
            if (row.State == DefinitionRowState.Added)
                return row.Patch ?? throw new DefinitionException($"Kind '{row.Kind}', row '{row.DefKey}': an added row has no document.");
            if (row.Baseline == null)
                throw new DefinitionException($"Kind '{row.Kind}', row '{row.DefKey}': a {row.State} row has no baseline.");
            if (row.Patch == null)
                return row.Baseline;
            return JsonMergePatch.Apply(ParseObject(row.Baseline, row.Kind, row.DefKey), ParseObject(row.Patch, row.Kind, row.DefKey)).ToJsonString();
        }

        /// <summary>The entry of a document, read with its kind's options; a document that does not read is refused, naming the row.</summary>
        public static object Entry(DefinitionKindInfo kind, string key, string json)
        {
            try
            {
                return JsonSerializer.Deserialize(json, kind.EntryType, kind.JsonOptions)
                    ?? throw new DefinitionException($"Kind '{kind.Kind}', row '{key}': the document is null.");
            }
            catch (Exception e) when (e is JsonException or NotSupportedException or InvalidOperationException or FormatException)
            {
                throw new DefinitionException($"Kind '{kind.Kind}', row '{key}': {e.Message}", e);
            }
        }
    }
}
