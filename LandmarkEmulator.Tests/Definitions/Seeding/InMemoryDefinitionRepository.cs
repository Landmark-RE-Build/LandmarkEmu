// InMemoryDefinitionRepository.cs: the world's definition tables in memory, for the seeder and database source tests
// (rewrite step S7; docs/refactor-plan.md, "Static data"). No database is opened by any test.

namespace LandmarkEmulator.Tests.Definitions.Seeding
{
    /// <summary>
    /// <see cref="IDefinitionRepository"/> over three in-memory tables with the database's semantics: rows are copied in
    /// and out (a caller never holds a stored row), <see cref="Save"/> applies one kind's change whole or not at all
    /// (a change of another kind's rows is refused before anything is written), history ids count up.
    /// </summary>
    public sealed class InMemoryDefinitionRepository : IDefinitionRepository
    {
        private readonly SortedDictionary<string, DefinitionKindModel> kinds = new(StringComparer.Ordinal);
        private readonly Dictionary<(string, string), DefinitionModel> rows = new();
        private readonly List<DefinitionHistoryModel> history = new();

        public string Description => "in-memory definitions";

        /// <summary>How many times <see cref="Save"/> wrote (one per kind change: one transaction each).</summary>
        public int Saves { get; private set; }

        /// <summary>Every row of every kind (copies).</summary>
        public int RowCount => rows.Count;

        public IReadOnlyList<DefinitionKindModel> Kinds() => kinds.Values.Select(Copy).ToList();

        public DefinitionKindModel Kind(string kind) => kinds.TryGetValue(kind, out DefinitionKindModel k) ? Copy(k) : null;

        public IReadOnlyList<DefinitionModel> Rows(string kind)
            => rows.Values.Where(r => r.Kind == kind).OrderBy(r => r.SortOrder).ThenBy(r => r.DefKey, StringComparer.Ordinal).Select(Copy).ToList();

        public IReadOnlyList<DefinitionHistoryModel> History(string kind, string defKey = null)
            => history.Where(h => h.Kind == kind && (defKey == null || h.DefKey == defKey)).Select(Copy).ToList();

        public void Save(DefinitionKindChange change)
        {
            string kind = change.Kind.Kind;
            if (change.Rows.Any(r => r.Kind != kind) || change.History.Any(h => h.Kind != kind))
                throw new ArgumentException($"A change of kind '{kind}' holds rows or history of another kind.");
            kinds[kind] = Copy(change.Kind);
            foreach (DefinitionModel row in change.Rows)
                rows[(row.Kind, row.DefKey)] = Copy(row);
            foreach (DefinitionHistoryModel entry in change.History)
            {
                DefinitionHistoryModel copy = Copy(entry);
                copy.Id = (ulong)history.Count + 1;
                history.Add(copy);
            }
            Saves++;
        }

        /// <summary>Writes a row as an admin (or an older server) left it, without the seeder.</summary>
        public void Put(DefinitionModel row) => rows[(row.Kind, row.DefKey)] = Copy(row);

        /// <summary>Writes a kind row as an older server left it.</summary>
        public void Put(DefinitionKindModel kind) => kinds[kind.Kind] = Copy(kind);

        /// <summary>A stored row (a copy), or null.</summary>
        public DefinitionModel Row(string kind, string key) => rows.TryGetValue((kind, key), out DefinitionModel r) ? Copy(r) : null;

        private static DefinitionKindModel Copy(DefinitionKindModel k) => new()
        {
            Kind = k.Kind, SchemaVersion = k.SchemaVersion, BaselineVersion = k.BaselineVersion, BaselineHash = k.BaselineHash,
            Envelope = k.Envelope, SeededAt = k.SeededAt, MergedAt = k.MergedAt, Editable = k.Editable,
        };

        private static DefinitionModel Copy(DefinitionModel r) => new()
        {
            Kind = r.Kind, DefKey = r.DefKey, SortOrder = r.SortOrder, Baseline = r.Baseline, BaselineHash = r.BaselineHash, Patch = r.Patch,
            State = r.State, Conflict = r.Conflict, SchemaVersion = r.SchemaVersion, UpdatedBy = r.UpdatedBy, UpdatedAt = r.UpdatedAt,
        };

        private static DefinitionHistoryModel Copy(DefinitionHistoryModel h) => new()
        {
            Id = h.Id, Kind = h.Kind, DefKey = h.DefKey, ChangedAt = h.ChangedAt, ChangedBy = h.ChangedBy, Action = h.Action,
            OldData = h.OldData, NewData = h.NewData,
        };
    }
}
