// WorldDefinitionRepository.cs: IDefinitionRepository on this world's database through WorldContext
// (docs/refactor-plan.md, "Static data").
using Microsoft.EntityFrameworkCore.Storage;

namespace LandmarkEmulator.Database.World
{
    /// <summary>
    /// The definition tables of the world database (<see cref="WorldDatabase.Definitions"/>). Reads are no-tracking;
    /// <see cref="Save"/> writes one kind in one transaction (run through the context's execution strategy, so a
    /// transient failure repeats the whole unit; Tests/Database/WorldDefinitionRepositoryTests.cs). The world reads these tables once at start (and on a
    /// definitions reload), never per packet.
    /// </summary>
    public sealed class WorldDefinitionRepository : IDefinitionRepository
    {
        private readonly Func<WorldContext> newContext;

        /// <param name="newContext">Makes a context on the world database.</param>
        /// <param name="description">For log lines.</param>
        public WorldDefinitionRepository(Func<WorldContext> newContext, string description)
        {
            this.newContext = newContext ?? throw new ArgumentNullException(nameof(newContext));
            Description = description;
        }

        public string Description { get; }

        public IReadOnlyList<DefinitionKindModel> Kinds()
        {
            using WorldContext context = newContext();
            return context.DefinitionKind.AsNoTracking().ToList().OrderBy(k => k.Kind, StringComparer.Ordinal).ToList();
        }

        public DefinitionKindModel Kind(string kind)
        {
            using WorldContext context = newContext();
            return context.DefinitionKind.AsNoTracking().FirstOrDefault(k => k.Kind == kind);
        }

        public IReadOnlyList<DefinitionModel> Rows(string kind)
        {
            using WorldContext context = newContext();
            return context.Definition.AsNoTracking().Where(r => r.Kind == kind).ToList()
                .OrderBy(r => r.SortOrder).ThenBy(r => r.DefKey, StringComparer.Ordinal).ToList();
        }

        public IReadOnlyList<DefinitionHistoryModel> History(string kind, string defKey = null)
        {
            using WorldContext context = newContext();
            IQueryable<DefinitionHistoryModel> rows = context.DefinitionHistory.AsNoTracking().Where(h => h.Kind == kind);
            if (defKey != null)
                rows = rows.Where(h => h.DefKey == defKey);
            return rows.OrderBy(h => h.Id).ToList();
        }

        public void Save(DefinitionKindChange change)
        {
            ArgumentNullException.ThrowIfNull(change?.Kind);
            string kind = change.Kind.Kind;
            if (change.Rows.Any(r => r.Kind != kind) || change.History.Any(h => h.Kind != kind))
                throw new ArgumentException($"A change of kind '{kind}' holds rows or history of another kind.", nameof(change));
            using WorldContext context = newContext();
            // The server's contexts retry on failure (LandmarkEmulator.Database/Extensions.cs, EnableRetryOnFailure), and
            // that strategy refuses a transaction opened outside it: the whole unit of work runs inside the strategy, so
            // a retry repeats all of it (reads included) in a new transaction, from a clean change tracker.
            IExecutionStrategy strategy = context.Database.CreateExecutionStrategy();
            strategy.Execute(() =>
            {
                context.ChangeTracker.Clear();
                using var transaction = context.Database.BeginTransaction();
                DefinitionKindModel stored = context.DefinitionKind.FirstOrDefault(k => k.Kind == kind);
                if (stored == null)
                    context.DefinitionKind.Add(Copy(change.Kind));
                else
                    context.Entry(stored).CurrentValues.SetValues(change.Kind);
                if (change.Rows.Count > 0)
                {
                    var keys = change.Rows.Select(r => r.DefKey).ToHashSet(StringComparer.Ordinal);
                    Dictionary<string, DefinitionModel> existing = context.Definition.Where(r => r.Kind == kind).ToList()
                        .Where(r => keys.Contains(r.DefKey)).ToDictionary(r => r.DefKey, StringComparer.Ordinal);
                    foreach (DefinitionModel row in change.Rows)
                    {
                        if (existing.TryGetValue(row.DefKey, out DefinitionModel current))
                            context.Entry(current).CurrentValues.SetValues(row);
                        else
                            context.Definition.Add(Copy(row));
                    }
                }
                foreach (DefinitionHistoryModel entry in change.History)
                    context.DefinitionHistory.Add(new DefinitionHistoryModel
                    {
                        Kind = entry.Kind, DefKey = entry.DefKey ?? "", ChangedAt = entry.ChangedAt, ChangedBy = entry.ChangedBy ?? "",
                        Action = entry.Action ?? "", OldData = entry.OldData, NewData = entry.NewData,
                    });
                context.SaveChanges();
                transaction.Commit();
            });
        }

        private static DefinitionKindModel Copy(DefinitionKindModel k) => new()
        {
            Kind = k.Kind, SchemaVersion = k.SchemaVersion, BaselineVersion = k.BaselineVersion ?? "", BaselineHash = k.BaselineHash ?? "",
            Envelope = k.Envelope ?? "{}", SeededAt = k.SeededAt, MergedAt = k.MergedAt, Editable = k.Editable,
        };

        private static DefinitionModel Copy(DefinitionModel r) => new()
        {
            Kind = r.Kind, DefKey = r.DefKey, SortOrder = r.SortOrder, Baseline = r.Baseline, BaselineHash = r.BaselineHash,
            Patch = r.Patch, State = r.State, Conflict = r.Conflict, SchemaVersion = r.SchemaVersion, UpdatedBy = r.UpdatedBy ?? "",
            UpdatedAt = r.UpdatedAt,
        };
    }
}
