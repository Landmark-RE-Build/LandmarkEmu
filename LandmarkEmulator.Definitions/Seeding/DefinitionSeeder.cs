// DefinitionSeeder.cs: fills a world's definition tables from the shipped definition files on its first start with the
// database source, and merges a newer shipped baseline into them later without losing the server owner's edits
// (rewrite step S7; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// Brings the world's definition tables (<see cref="IDefinitionRepository"/>) in line with the shipped baseline (the
    /// definition files), one kind at a time, each kind in one transaction:
    /// <list type="bullet">
    ///   <item><b>First seed</b> (no <c>definition_kind</c> row): every entry as a <c>baseline</c> row in file order,
    ///     the kind row with the baseline's version and hash, one history entry.</item>
    ///   <item><b>Unchanged</b> (same kind hash, same schema version): nothing is written. A start with the same files is
    ///     a no-op.</item>
    ///   <item><b>Merge</b> (another hash, or a newer schema): the stored baselines and the owner's patches are first
    ///     upgraded to the code's schema version (<see cref="DefinitionUpgraders"/>), then each row is merged three-way;
    ///     only the baseline is ever replaced, never a patch, so the owner's fields keep winning and every field they did
    ///     not touch takes the upgrade:
    ///     <list type="bullet">
    ///       <item>a key new to the baseline → inserted as <c>baseline</c>;</item>
    ///       <item><c>baseline</c> → its baseline replaced;</item>
    ///       <item><c>edited</c> → its baseline replaced; <c>conflict</c> is set when the change of the baseline touches
    ///         a field the patch also sets (<see cref="JsonMergePatch.Overlaps"/>);</item>
    ///       <item><c>added</c> whose key the baseline now ships → baseline stored, the row stays the owner's (the patch is
    ///         its whole document), <c>conflict</c> set;</item>
    ///       <item><c>removed</c> → stays removed (the baseline is still replaced, for a later restore);</item>
    ///       <item><c>retired</c> whose key is back → <c>baseline</c> again;</item>
    ///       <item>a row whose key left the baseline → <c>retired</c> when it was <c>baseline</c>; an <c>edited</c> one is
    ///         kept with <c>conflict</c> set; <c>added</c> / <c>removed</c> / <c>retired</c> rows are left as they are.</item>
    ///     </list>
    ///     The shipped rows take the files' order; the rows outside the baseline follow it in their previous order. Every
    ///     change goes to <c>definition_history</c> and the merge summary to the log.</item>
    /// </list>
    /// The seeder never deletes a row and never touches a kind the files do not have.
    /// </summary>
    public sealed class DefinitionSeeder
    {
        /// <summary>The <c>updatedBy</c> / <c>changedBy</c> of the seeder's writes.</summary>
        public const string SeedActor = "seed", MergeActor = "merge", UpgradeActor = "upgrade";

        private static readonly NLog.ILogger log = NLog.LogManager.GetCurrentClassLogger();

        private readonly IDefinitionRepository repository;
        private readonly DefinitionUpgraders upgraders;
        private readonly Func<DateTime> clock;

        /// <param name="repository">The world's definition tables.</param>
        /// <param name="upgraders">The schema upgraders (default: every one of this project).</param>
        /// <param name="clock">The time written to the rows (default: the game clock), kept to whole seconds.</param>
        public DefinitionSeeder(IDefinitionRepository repository, DefinitionUpgraders upgraders = null, Func<DateTime> clock = null)
        {
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            this.upgraders = upgraders ?? DefinitionUpgraders.Default;
            this.clock = clock ?? (() => LandmarkEmulator.Shared.GameClock.UtcNow);
        }

        /// <summary>Seeds or merges every kind <paramref name="baseline"/> has (in kind-id order).</summary>
        /// <param name="baseline">The shipped definitions (the files).</param>
        /// <param name="baselineVersion">The baseline's version (the manifest's), stored with each kind.</param>
        public DefinitionSeedReport Run(IDefinitionSource baseline, string baselineVersion)
        {
            ArgumentNullException.ThrowIfNull(baseline);
            var report = new DefinitionSeedReport();
            foreach (DefinitionSet set in baseline.LoadAll())
                report.Kinds.Add(Merge(set, baselineVersion));
            return report;
        }

        /// <summary>Seeds or merges one kind from its shipped set.</summary>
        public DefinitionKindReport Merge(DefinitionSet set, string baselineVersion)
        {
            ArgumentNullException.ThrowIfNull(set);
            DefinitionKindInfo kind = set.Kind;
            DateTime now = Now();
            List<Shipped> shipped = DefinitionDocuments.Of(set).Select((d, i) => new Shipped(d.Key, i, d.Json, d.Hash)).ToList();
            string envelope = DefinitionDocuments.EnvelopeText(set);
            var report = new DefinitionKindReport { Kind = kind.Kind };
            DefinitionKindModel stored = repository.Kind(kind.Kind);

            if (stored == null)
            {
                var seed = new DefinitionKindChange
                {
                    Kind = new DefinitionKindModel
                    {
                        Kind = kind.Kind, SchemaVersion = kind.Schema, BaselineVersion = baselineVersion ?? "", BaselineHash = set.Hash,
                        Envelope = envelope, SeededAt = now, MergedAt = now, Editable = true,
                    },
                };
                foreach (Shipped s in shipped)
                    seed.Rows.Add(new DefinitionModel
                    {
                        Kind = kind.Kind, DefKey = s.Key, SortOrder = s.Order, Baseline = s.Json, BaselineHash = s.Hash,
                        State = DefinitionRowState.Baseline, SchemaVersion = kind.Schema, UpdatedBy = SeedActor, UpdatedAt = now,
                    });
                report.Action = DefinitionSeedAction.Seeded;
                report.Inserted = shipped.Count;
                seed.History.Add(History(kind.Kind, "", now, SeedActor, "seed", null, report.Summary(set.Hash, baselineVersion)));
                repository.Save(seed);
                return report;
            }

            if (stored.BaselineHash == set.Hash && stored.SchemaVersion == kind.Schema)
            {
                report.Action = DefinitionSeedAction.Unchanged;
                return report;
            }

            report.Action = DefinitionSeedAction.Merged;
            var change = new DefinitionKindChange
            {
                Kind = new DefinitionKindModel
                {
                    Kind = kind.Kind, SchemaVersion = kind.Schema, BaselineVersion = baselineVersion ?? "", BaselineHash = set.Hash,
                    Envelope = envelope, SeededAt = stored.SeededAt, MergedAt = now, Editable = stored.Editable,
                },
            };
            var byKey = shipped.ToDictionary(s => s.Key, StringComparer.Ordinal);
            var rows = new List<(DefinitionModel Before, DefinitionModel After)>();
            foreach (DefinitionModel before in repository.Rows(kind.Kind))
            {
                DefinitionModel row = Copy(before);
                Upgrade(kind, row, change, now, report);
                if (byKey.TryGetValue(row.DefKey, out Shipped s))
                    MergeShipped(kind.Kind, row, s, change, now, report);
                else
                    MergeLeft(kind.Kind, row, change, now, report);
                rows.Add((before, row));
            }

            // The rows outside the shipped baseline follow it, in their previous order.
            int next = shipped.Count;
            foreach ((DefinitionModel _, DefinitionModel row) in rows.Where(r => !byKey.ContainsKey(r.After.DefKey))
                .OrderBy(r => r.Before.SortOrder).ThenBy(r => r.Before.DefKey, StringComparer.Ordinal))
                row.SortOrder = next++;

            foreach ((DefinitionModel before, DefinitionModel row) in rows)
                if (!Same(before, row))
                {
                    row.UpdatedBy = MergeActor;
                    row.UpdatedAt = now;
                    change.Rows.Add(row);
                }

            var known = rows.Select(r => r.After.DefKey).ToHashSet(StringComparer.Ordinal);
            foreach (Shipped s in shipped.Where(s => !known.Contains(s.Key)))
            {
                change.Rows.Add(new DefinitionModel
                {
                    Kind = kind.Kind, DefKey = s.Key, SortOrder = s.Order, Baseline = s.Json, BaselineHash = s.Hash,
                    State = DefinitionRowState.Baseline, SchemaVersion = kind.Schema, UpdatedBy = MergeActor, UpdatedAt = now,
                });
                change.History.Add(History(kind.Kind, s.Key, now, MergeActor, "insert", null, s.Json));
                report.Inserted++;
            }

            change.History.Add(History(kind.Kind, "", now, MergeActor, "merge", stored.BaselineHash, report.Summary(set.Hash, baselineVersion)));
            repository.Save(change);
            log.Info($"Definitions: merged the shipped '{kind.Kind}' ({baselineVersion}) into {repository.Description}: {report}.");
            return report;
        }

        /// <summary>A stored row's documents brought to the code's schema version (patch changes are history).</summary>
        private void Upgrade(DefinitionKindInfo kind, DefinitionModel row, DefinitionKindChange change, DateTime now, DefinitionKindReport report)
        {
            if (row.SchemaVersion == kind.Schema)
                return;
            int from = row.SchemaVersion;
            if (row.Baseline != null)
            {
                JsonObject upgraded = upgraders.Upgrade(kind.Kind, from, kind.Schema, DefinitionDocuments.ParseObject(row.Baseline, kind.Kind, row.DefKey));
                row.Baseline = upgraded.ToJsonString();
                row.BaselineHash = DefinitionDocuments.Hash(row.Baseline);
            }
            if (row.Patch != null)
            {
                string patch = upgraders.Upgrade(kind.Kind, from, kind.Schema, DefinitionDocuments.ParseObject(row.Patch, kind.Kind, row.DefKey)).ToJsonString();
                if (patch != row.Patch)
                {
                    change.History.Add(History(kind.Kind, row.DefKey, now, UpgradeActor, "upgrade", row.Patch, patch));
                    report.PatchesUpgraded++;
                }
                row.Patch = patch;
            }
            row.SchemaVersion = kind.Schema;
        }

        /// <summary>A stored row whose key the shipped baseline has.</summary>
        private static void MergeShipped(string kind, DefinitionModel row, Shipped s, DefinitionKindChange change, DateTime now, DefinitionKindReport report)
        {
            bool changed = row.BaselineHash != s.Hash;
            switch (row.State)
            {
                case DefinitionRowState.Baseline:
                case DefinitionRowState.Removed:
                    if (changed)
                    {
                        change.History.Add(History(kind, row.DefKey, now, MergeActor, "baseline", row.Baseline, s.Json));
                        report.Replaced++;
                    }
                    break;

                case DefinitionRowState.Edited:
                    if (changed)
                    {
                        change.History.Add(History(kind, row.DefKey, now, MergeActor, "baseline", row.Baseline, s.Json));
                        report.Replaced++;
                        JsonNode upstream = JsonMergePatch.Diff(row.Baseline == null ? null : JsonNode.Parse(row.Baseline), JsonNode.Parse(s.Json));
                        if (row.Patch != null && JsonMergePatch.Overlaps(upstream, JsonNode.Parse(row.Patch)))
                            Flag(kind, row, change, now, report, "the shipped baseline changed a field the patch sets");
                    }
                    break;

                case DefinitionRowState.Added:
                    if (row.Baseline == null || changed)
                        Flag(kind, row, change, now, report, "the shipped baseline now has this key");
                    break;

                case DefinitionRowState.Retired:
                    row.State = row.Patch == null ? DefinitionRowState.Baseline : DefinitionRowState.Edited;
                    change.History.Add(History(kind, row.DefKey, now, MergeActor, "restore", row.Baseline, s.Json));
                    report.Restored++;
                    break;

                default:
                    throw new DefinitionException($"Kind '{kind}', row '{row.DefKey}': unknown state '{row.State}'.");
            }
            row.Baseline = s.Json;
            row.BaselineHash = s.Hash;
            row.SortOrder = s.Order;
        }

        /// <summary>A stored row whose key the shipped baseline no longer has.</summary>
        private static void MergeLeft(string kind, DefinitionModel row, DefinitionKindChange change, DateTime now, DefinitionKindReport report)
        {
            switch (row.State)
            {
                case DefinitionRowState.Baseline:
                    row.State = DefinitionRowState.Retired;
                    change.History.Add(History(kind, row.DefKey, now, MergeActor, "retire", row.Baseline, null));
                    report.Retired++;
                    break;

                case DefinitionRowState.Edited:
                    if (!row.Conflict)
                        Flag(kind, row, change, now, report, "the shipped baseline dropped this edited row");
                    break;

                case DefinitionRowState.Added:
                case DefinitionRowState.Removed:
                case DefinitionRowState.Retired:
                    break;

                default:
                    throw new DefinitionException($"Kind '{kind}', row '{row.DefKey}': unknown state '{row.State}'.");
            }
        }

        private static void Flag(string kind, DefinitionModel row, DefinitionKindChange change, DateTime now, DefinitionKindReport report, string why)
        {
            row.Conflict = true;
            change.History.Add(History(kind, row.DefKey, now, MergeActor, "conflict", null, why));
            report.Conflicts++;
            log.Warn($"Definitions: '{kind}' row '{row.DefKey}' needs an admin's look: {why} (the row keeps the owner's edit).");
        }

        private DateTime Now()
        {
            DateTime t = clock();
            return new DateTime(t.Ticks - t.Ticks % TimeSpan.TicksPerSecond, t.Kind);
        }

        private static DefinitionHistoryModel History(string kind, string key, DateTime at, string by, string action, string before, string after) => new()
        {
            Kind = kind, DefKey = key, ChangedAt = at, ChangedBy = by, Action = action, OldData = before, NewData = after,
        };

        private static DefinitionModel Copy(DefinitionModel r) => new()
        {
            Kind = r.Kind, DefKey = r.DefKey, SortOrder = r.SortOrder, Baseline = r.Baseline, BaselineHash = r.BaselineHash, Patch = r.Patch,
            State = r.State, Conflict = r.Conflict, SchemaVersion = r.SchemaVersion, UpdatedBy = r.UpdatedBy, UpdatedAt = r.UpdatedAt,
        };

        private static bool Same(DefinitionModel a, DefinitionModel b)
            => a.SortOrder == b.SortOrder && a.Baseline == b.Baseline && a.BaselineHash == b.BaselineHash && a.Patch == b.Patch
                && a.State == b.State && a.Conflict == b.Conflict && a.SchemaVersion == b.SchemaVersion;

        /// <summary>One shipped entry: key, position, document, hash.</summary>
        private sealed record Shipped(string Key, int Order, string Json, string Hash);
    }

    /// <summary>What <see cref="DefinitionSeeder.Merge"/> did with a kind.</summary>
    public enum DefinitionSeedAction
    {
        /// <summary>The kind was new to the world's tables: every entry written.</summary>
        Seeded,
        /// <summary>The shipped baseline is the one merged last: nothing written.</summary>
        Unchanged,
        /// <summary>A newer baseline (or schema) was merged.</summary>
        Merged,
    }

    /// <summary>One kind's result.</summary>
    public sealed class DefinitionKindReport
    {
        public string Kind { get; init; }
        public DefinitionSeedAction Action { get; set; }
        public int Inserted { get; set; }
        public int Replaced { get; set; }
        public int Retired { get; set; }
        public int Restored { get; set; }
        public int Conflicts { get; set; }
        public int PatchesUpgraded { get; set; }

        /// <summary>The summary written to the kind's history entry (a JSON object).</summary>
        internal string Summary(string hash, string baselineVersion) => new JsonObject
        {
            ["action"] = Action.ToString().ToLowerInvariant(),
            ["baselineVersion"] = baselineVersion ?? "",
            ["hash"] = hash,
            ["inserted"] = Inserted,
            ["replaced"] = Replaced,
            ["retired"] = Retired,
            ["restored"] = Restored,
            ["conflicts"] = Conflicts,
            ["patchesUpgraded"] = PatchesUpgraded,
        }.ToJsonString();

        public override string ToString()
            => $"{Action.ToString().ToLowerInvariant()}: {Inserted} inserted, {Replaced} replaced, {Retired} retired, {Restored} restored, "
                + $"{Conflicts} conflict(s), {PatchesUpgraded} patch(es) upgraded";
    }

    /// <summary>The result of <see cref="DefinitionSeeder.Run"/>.</summary>
    public sealed class DefinitionSeedReport
    {
        public List<DefinitionKindReport> Kinds { get; } = new();

        /// <summary>One line: how many kinds were seeded, merged and left unchanged.</summary>
        public override string ToString()
        {
            int Count(DefinitionSeedAction action) => Kinds.Count(k => k.Action == action);
            int conflicts = Kinds.Sum(k => k.Conflicts);
            return $"{Count(DefinitionSeedAction.Seeded)} kind(s) seeded, {Count(DefinitionSeedAction.Merged)} merged, "
                + $"{Count(DefinitionSeedAction.Unchanged)} unchanged" + (conflicts > 0 ? $", {conflicts} conflict(s) to look at" : "");
        }
    }
}
