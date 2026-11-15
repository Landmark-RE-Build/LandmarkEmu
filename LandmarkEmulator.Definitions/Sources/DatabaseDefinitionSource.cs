// DatabaseDefinitionSource.cs: definition sets read from the world's definition tables, the shipped baseline with the
// server owner's patches applied (rewrite step S7; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// Reads definitions from an <see cref="IDefinitionRepository"/> (the world database with
    /// <c>Definitions:Source = Database</c>): each kind's loaded rows (<see cref="DefinitionRowState.IsLoaded"/>) in
    /// <c>sortOrder</c>, as their effective documents (<see cref="DefinitionDocuments.Effective"/>), with the kind's
    /// stored envelope. While no row is edited the sets equal the files' (the seeder wrote the files' entries), hash
    /// included. A kind whose rows are not at the code's schema version is refused (the seeder upgrades them first).
    /// Every call reads the tables again; a load returns complete, validated sets or throws <see cref="DefinitionException"/>.
    /// </summary>
    public sealed class DatabaseDefinitionSource : IDefinitionSource
    {
        private readonly IDefinitionRepository repository;
        private readonly string note;

        /// <param name="repository">The world's definition tables.</param>
        /// <param name="kinds">The kinds to read (default: every kind of this project).</param>
        /// <param name="note">Added to <see cref="Description"/> (the seeder's summary at start).</param>
        public DatabaseDefinitionSource(IDefinitionRepository repository, DefinitionKinds kinds = null, string note = null)
        {
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            Kinds = kinds ?? DefinitionKinds.Default;
            this.note = note;
        }

        public DefinitionKinds Kinds { get; }

        public string Description => string.IsNullOrEmpty(note) ? repository.Description : $"{repository.Description} ({note})";

        public bool Has(string kind) => repository.Kind(kind) != null;

        public DefinitionSet Load(DefinitionKindInfo kind)
        {
            ArgumentNullException.ThrowIfNull(kind);
            DefinitionKindModel stored = repository.Kind(kind.Kind)
                ?? throw new DefinitionException($"No definitions of kind '{kind.Kind}' in {repository.Description} (not seeded).");
            if (stored.SchemaVersion != kind.Schema)
                throw new DefinitionException($"Kind '{kind.Kind}' in {repository.Description} has schema {stored.SchemaVersion}, the code reads "
                    + $"{kind.Schema}: the definition seeder upgrades it at start.");
            var entries = new List<object>();
            foreach (DefinitionModel row in repository.Rows(kind.Kind))
            {
                if (row.SchemaVersion != kind.Schema)
                    throw new DefinitionException($"Kind '{kind.Kind}', row '{row.DefKey}': schema {row.SchemaVersion}, the code reads {kind.Schema}.");
                string json = DefinitionDocuments.Effective(row);
                if (json == null)
                    continue;
                object entry = DefinitionDocuments.Entry(kind, row.DefKey, json);
                string key = kind.KeyOf(entry);
                if (key != row.DefKey)
                    throw new DefinitionException($"Kind '{kind.Kind}', row '{row.DefKey}': the document's key is '{key}'.");
                entries.Add(entry);
            }
            JsonElement envelope;
            try
            {
                using JsonDocument document = JsonDocument.Parse(string.IsNullOrEmpty(stored.Envelope) ? "{}" : stored.Envelope);
                envelope = document.RootElement.Clone();
            }
            catch (JsonException e)
            {
                throw new DefinitionException($"Kind '{kind.Kind}': the stored envelope is not valid JSON: {e.Message}", e);
            }
            try
            {
                return DefinitionSet.Create(kind, entries, envelope);
            }
            catch (DefinitionException e)
            {
                throw new DefinitionException($"{e.Message} ({repository.Description})", e);
            }
        }

        public IReadOnlyList<DefinitionSet> LoadAll()
        {
            var present = repository.Kinds().Select(k => k.Kind).ToHashSet(StringComparer.Ordinal);
            return Kinds.Where(k => present.Contains(k.Kind)).Select(Load).ToList();
        }
    }
}
