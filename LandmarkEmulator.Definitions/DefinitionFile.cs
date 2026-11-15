// DefinitionFile.cs: one definition file, the envelope around a kind's entries (docs/refactor-plan.md, "Static data").
//
//   {
//     "$schema": "../schemas/items.schema.json",       optional, for editors
//     "kind": "items",
//     "schemaVersion": 1,
//     "meta": { "source": "...", "provenance": "...", "notes": "..." },
//     "envelope": { ... },                              header fields of a replayed packet, kept verbatim
//     "entries": [ { ... }, ... ]                       in file order (= wire order for kinds sent to the client)
//   }

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// Where a file's data comes from and what is known about it, in prose. It replaces the comments that explain the
    /// data in code (the <c>[P]</c> / <c>[I]</c> / <c>[W]</c> provenance remarks). Not part of the kind's hash: a
    /// change of wording is not a change of data. Extra properties are kept as they are.
    /// </summary>
    public sealed class DefinitionMeta
    {
        /// <summary>Where the data comes from ("capture 44-CommandBase (live login list, 2016), sha256 ...").</summary>
        public string Source { get; set; }

        /// <summary>How sure each part is ("[P] all fields as captured; meanings in docs/definitions/items.md").</summary>
        public string Provenance { get; set; }

        /// <summary>Free text.</summary>
        public string Notes { get; set; }

        /// <summary>Any other property of <c>"meta"</c>, kept verbatim.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement> Extra { get; set; }
    }

    /// <summary>
    /// One definition file as read or about to be written: the envelope fields and the typed entries. A kind may span
    /// several files (<c>items/captured.json</c>, <c>items/server.json</c> ...); the manifest gives their order, and
    /// their entries put together in that order are the kind's entries. At most one file of a kind carries an
    /// envelope. Read and written by <see cref="DefinitionJson.ReadFile"/> / <see cref="DefinitionJson.WriteFile"/>.
    /// </summary>
    public sealed class DefinitionFile
    {
        /// <summary>The optional <c>"$schema"</c> reference (editor help; not checked).</summary>
        public string SchemaRef { get; init; }

        /// <summary>The kind id.</summary>
        public string Kind { get; init; }

        /// <summary>The schema version the entries are written in.</summary>
        public int SchemaVersion { get; init; }

        /// <summary>Source and provenance remarks.</summary>
        public DefinitionMeta Meta { get; init; } = new();

        /// <summary>
        /// The envelope: per-packet header fields of a replayed capture that belong to no single entry (PropBase's
        /// captured u64 and flag byte, ...), kept verbatim so a generated body is byte-identical. Always a JSON object
        /// (an empty one when the file has none). Read it typed with <see cref="DefinitionJson.Envelope{T}"/>.
        /// </summary>
        public JsonElement Envelope { get; init; } = DefinitionJson.EmptyObject;

        /// <summary>The entries, in file order, each of the kind's entry type.</summary>
        public IReadOnlyList<object> Entries { get; init; } = Array.Empty<object>();

        /// <summary>The file's path relative to the definitions root, with '/' separators (null for a file not read from disk).</summary>
        public string Path { get; init; }

        /// <summary>Whether <see cref="Envelope"/> has any property.</summary>
        public bool HasEnvelope => Envelope.ValueKind == JsonValueKind.Object && Envelope.EnumerateObject().Any();
    }
}
