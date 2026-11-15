// DefinitionImports.cs: bringing a server owner's older edits into the world's definition tables as patches, at the
// first start with the database source (rewrite step S8; docs/refactor-plan.md, "Static data"): the world's content
// override files (content/loot) are the first such import.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// An import the definition store runs right after the seeder, before it reads the tables
    /// (<see cref="DefinitionStore.Load(DefinitionsConfig, IDefinitionRepository, IDefinitionImport[])"/>), with the
    /// seeder's report (so an import can run only when its kinds were seeded now).
    /// </summary>
    public interface IDefinitionImport
    {
        /// <summary>Writes the import into the tables; a short line for the log, or null when there was nothing to do.</summary>
        string Import(IDefinitionRepository repository, DefinitionSeedReport report);
    }

    /// <summary>
    /// Writes wanted documents over a kind's rows as the owner's edits: for each key, the patch that turns the row's
    /// baseline into the wanted document (<see cref="JsonMergePatch.Diff"/>; nothing when they are equal), a key the
    /// baseline lacks as an added row (its document whole), and, with <c>wholeKind</c>, every loaded row the wanted set
    /// lacks as removed. Each changed row gets a history entry; the kind is written in one transaction.
    /// </summary>
    public static class DefinitionPatches
    {
        /// <summary>The number of rows changed.</summary>
        public static int Import(IDefinitionRepository repository, string kind, IReadOnlyList<(string Key, JsonObject Document)> wanted,
            bool wholeKind, string actor, DateTime at)
        {
            DefinitionKindModel stored = repository.Kind(kind) ?? throw new DefinitionException($"Kind '{kind}' is not seeded; nothing to import into.");
            List<DefinitionModel> rows = repository.Rows(kind).ToList();
            var byKey = rows.ToDictionary(r => r.DefKey, StringComparer.Ordinal);
            var change = new DefinitionKindChange { Kind = stored };
            int next = rows.Count == 0 ? 0 : rows.Max(r => r.SortOrder) + 1;
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach ((string key, JsonObject document) in wanted)
            {
                keys.Add(key);
                string json = document.ToJsonString();
                if (!byKey.TryGetValue(key, out DefinitionModel row))
                {
                    change.Rows.Add(new DefinitionModel
                    {
                        Kind = kind, DefKey = key, SortOrder = next++, Patch = json, State = DefinitionRowState.Added,
                        SchemaVersion = stored.SchemaVersion, UpdatedBy = actor, UpdatedAt = at,
                    });
                    change.History.Add(History(kind, key, at, actor, "import-add", null, json));
                    continue;
                }
                if (row.Baseline == null)
                    continue;   // an admin's own added row stays the admin's
                JsonNode patch = JsonMergePatch.Diff(DefinitionDocuments.ParseObject(row.Baseline, kind, key), document);
                string before = DefinitionDocuments.Effective(row);
                bool unchanged = JsonMergePatch.IsEmpty(patch) && row.State == DefinitionRowState.Baseline;
                if (unchanged)
                    continue;
                row.Patch = JsonMergePatch.IsEmpty(patch) ? null : patch.ToJsonString();
                row.State = row.Patch == null ? DefinitionRowState.Baseline : DefinitionRowState.Edited;
                row.UpdatedBy = actor;
                row.UpdatedAt = at;
                change.Rows.Add(row);
                change.History.Add(History(kind, key, at, actor, "import", before, DefinitionDocuments.Effective(row)));
            }
            if (wholeKind)
                foreach (DefinitionModel row in rows.Where(r => !keys.Contains(r.DefKey) && DefinitionRowState.IsLoaded(r.State)))
                {
                    string before = DefinitionDocuments.Effective(row);
                    row.State = DefinitionRowState.Removed;
                    row.UpdatedBy = actor;
                    row.UpdatedAt = at;
                    change.Rows.Add(row);
                    change.History.Add(History(kind, row.DefKey, at, actor, "import-remove", before, null));
                }
            if (change.Rows.Count > 0)
                repository.Save(change);
            return change.Rows.Count;
        }

        private static DefinitionHistoryModel History(string kind, string key, DateTime at, string by, string action, string before, string after) => new()
        {
            Kind = kind, DefKey = key, ChangedAt = at, ChangedBy = by, Action = action, OldData = before, NewData = after,
        };
    }
}
