// DefinitionSeederTests.cs: the definition seeder on an in-memory repository (rewrite step S7; docs/refactor-plan.md,
// "Static data"): the first seed, a re-seed that writes nothing, the three-way merge of a newer shipped baseline with
// unedited, edited, conflicting, added, removed and retired rows, and the schema upgrade of a stored patch.

namespace LandmarkEmulator.Tests.Definitions.Seeding
{
    /// <summary>A small definition kind for the seeder tests (made-up values).</summary>
    [DefinitionKind("seed-test", Key = nameof(Id))]
    public sealed class SeedTestEntry
    {
        public uint Id { get; set; }
        public string Name { get; set; }
        public int Power { get; set; }
        public int Range { get; set; }
    }

    /// <summary>The same kind one schema later: <c>power</c> renamed <c>strength</c> (the upgrade test).</summary>
    [DefinitionKind("seed-upgrade", Key = nameof(Id), Schema = 2)]
    public sealed class SeedUpgradeEntry
    {
        public uint Id { get; set; }
        public string Name { get; set; }
        public int Strength { get; set; }
    }

    /// <summary>seed-upgrade schema 1 → 2: <c>power</c> becomes <c>strength</c> (also in a patch).</summary>
    public sealed class SeedUpgradeRename : IDefinitionUpgrader
    {
        public string Kind => "seed-upgrade";
        public int FromSchema => 1;

        public void Upgrade(JsonObject document)
        {
            if (document.TryGetPropertyValue("power", out JsonNode value))
            {
                document.Remove("power");
                document["strength"] = value;
            }
        }
    }

    public sealed class DefinitionSeederTests
    {
        private static readonly DefinitionKinds Kinds = DefinitionKinds.Of(typeof(SeedTestEntry), typeof(SeedUpgradeEntry));
        private static readonly DefinitionKindInfo Kind = Kinds.Get<SeedTestEntry>();
        private static readonly DateTime At = new(2026, 11, 14, 9, 30, 15, DateTimeKind.Utc);

        private static SeedTestEntry E(uint id, string name, int power = 1, int range = 10) => new() { Id = id, Name = name, Power = power, Range = range };

        private static DefinitionSet<SeedTestEntry> Set(params SeedTestEntry[] entries) => new(Kind, entries);

        private static DefinitionSeeder Seeder(InMemoryDefinitionRepository repository, DefinitionUpgraders upgraders = null)
            => new(repository, upgraders ?? DefinitionUpgraders.Of(), () => At.AddTicks(1234));

        private static DefinitionSet<SeedTestEntry> Loaded(InMemoryDefinitionRepository repository)
            => (DefinitionSet<SeedTestEntry>)new DatabaseDefinitionSource(repository, Kinds).Load(Kind);

        private static string Names(DefinitionSet<SeedTestEntry> set) => string.Join(",", set.Select(e => $"{e.Id}:{e.Name}:{e.Power}:{e.Range}"));

        /// <summary>An admin's edit as the admin page will store it: the diff of the effective document as a patch.</summary>
        private static void Edit(InMemoryDefinitionRepository repository, string key, string patch)
        {
            DefinitionModel row = repository.Row("seed-test", key);
            row.Patch = patch;
            row.State = DefinitionRowState.Edited;
            row.UpdatedBy = "admin";
            repository.Put(row);
        }

        [Fact]
        public void FirstSeed_WritesEveryEntry_InFileOrder_InOneTransaction()
        {
            var repository = new InMemoryDefinitionRepository();
            DefinitionSet<SeedTestEntry> shipped = Set(E(5, "e"), E(2, "b"), E(9, "i"));
            DefinitionKindReport report = Seeder(repository).Merge(shipped, "2026-11-14.1");

            Assert.Equal(DefinitionSeedAction.Seeded, report.Action);
            Assert.Equal(3, report.Inserted);
            Assert.Equal(1, repository.Saves, "one transaction for the kind");
            DefinitionKindModel kind = repository.Kind("seed-test");
            Assert.Equal(shipped.Hash, kind.BaselineHash);
            Assert.Equal("2026-11-14.1", kind.BaselineVersion);
            Assert.Equal(1, kind.SchemaVersion);
            Assert.Equal("{}", kind.Envelope);
            Assert.Equal(At, kind.SeededAt, "whole seconds");
            List<DefinitionModel> rows = repository.Rows("seed-test").ToList();
            Assert.Equal("5,2,9", string.Join(",", rows.Select(r => r.DefKey)));
            Assert.All(rows, r => Assert.True(r.State == DefinitionRowState.Baseline && r.Patch == null && !r.Conflict && r.UpdatedBy == "seed"));
            Assert.Equal("{\"id\":5,\"name\":\"e\",\"power\":1,\"range\":10}", rows[0].Baseline);
            Assert.Equal(DefinitionJson.EntryHash(shipped[0], Kind), rows[0].BaselineHash);
            Assert.Equal("seed", Assert.Single(repository.History("seed-test")).Action);

            DefinitionSet<SeedTestEntry> loaded = Loaded(repository);
            Assert.Equal(Names(shipped), Names(loaded));
            Assert.Equal(shipped.Hash, loaded.Hash, "the database source gives the files' set");
        }

        [Fact]
        public void ReSeed_WithTheSameFiles_WritesNothing()
        {
            var repository = new InMemoryDefinitionRepository();
            DefinitionSet<SeedTestEntry> shipped = Set(E(1, "a"), E(2, "b"));
            Seeder(repository).Merge(shipped, "v1");
            Edit(repository, "2", "{\"power\":7}");
            DefinitionKindReport again = Seeder(repository).Merge(Set(E(1, "a"), E(2, "b")), "v2");

            Assert.Equal(DefinitionSeedAction.Unchanged, again.Action);
            Assert.Equal(1, repository.Saves, "nothing written the second time");
            Assert.Equal("v1", repository.Kind("seed-test").BaselineVersion, "a new version with the same data is not a merge");
            Assert.Equal("1:a:1:10,2:b:7:10", Names(Loaded(repository)), "the edit stays");
        }

        [Fact]
        public void Merge_ReplacesUneditedBaselines_AndKeepsTheOwnersFields()
        {
            var repository = new InMemoryDefinitionRepository();
            Seeder(repository).Merge(Set(E(1, "a"), E(2, "b"), E(3, "c")), "v1");
            Edit(repository, "2", "{\"power\":7}");                  // the owner tuned power
            Edit(repository, "3", "{\"range\":30}");                 // and a range

            // Upstream: 1's name, 2's range (not the owner's field), 3's range (the owner's field), and a new 4.
            DefinitionKindReport report = Seeder(repository).Merge(Set(E(1, "A"), E(2, "b", range: 20), E(3, "c", range: 15), E(4, "d")), "v2");

            Assert.Equal(DefinitionSeedAction.Merged, report.Action);
            Assert.Equal(1, report.Inserted);
            Assert.Equal(3, report.Replaced);
            Assert.Equal(1, report.Conflicts);
            Assert.Equal("1:A:1:10,2:b:7:20,3:c:1:30,4:d:1:10", Names(Loaded(repository)),
                "unedited rows take the upgrade; edited rows keep the owner's fields and take the rest");
            Assert.False(repository.Row("seed-test", "2").Conflict, "upstream changed another field than the patch");
            Assert.True(repository.Row("seed-test", "3").Conflict, "upstream changed the field the patch sets");
            Assert.Equal("{\"range\":30}", repository.Row("seed-test", "3").Patch, "the patch is never touched");
            Assert.Equal(DefinitionRowState.Edited, repository.Row("seed-test", "3").State);
            Assert.Equal("v2", repository.Kind("seed-test").BaselineVersion);
            Assert.Equal(2, repository.Saves, "one transaction per merge");
            List<string> actions = repository.History("seed-test").Select(h => $"{h.DefKey}:{h.Action}").ToList();
            Assert.Equal(":seed,1:baseline,2:baseline,3:baseline,3:conflict,4:insert,:merge", string.Join(",", actions));
        }

        [Fact]
        public void Merge_RetiresDroppedRows_KeepsDroppedEdits_AndRestoresReturningRows()
        {
            var repository = new InMemoryDefinitionRepository();
            Seeder(repository).Merge(Set(E(1, "a"), E(2, "b"), E(3, "c")), "v1");
            Edit(repository, "3", "{\"name\":\"mine\"}");

            DefinitionKindReport dropped = Seeder(repository).Merge(Set(E(1, "a")), "v2");
            Assert.Equal(1, dropped.Retired);
            Assert.Equal(1, dropped.Conflicts);
            Assert.Equal(DefinitionRowState.Retired, repository.Row("seed-test", "2").State);
            Assert.Equal(DefinitionRowState.Edited, repository.Row("seed-test", "3").State, "an edited row is never retired");
            Assert.True(repository.Row("seed-test", "3").Conflict);
            Assert.Equal("1:a:1:10,3:mine:1:10", Names(Loaded(repository)), "the retired row is left out, the edited one stays after the baseline");
            Assert.Equal(2, repository.Row("seed-test", "3").SortOrder, "rows outside the baseline follow it, in their order");

            DefinitionKindReport back = Seeder(repository).Merge(Set(E(2, "B"), E(1, "a")), "v3");
            Assert.Equal(1, back.Restored);
            Assert.Equal(DefinitionRowState.Baseline, repository.Row("seed-test", "2").State);
            Assert.Equal("2:B:1:10,1:a:1:10,3:mine:1:10", Names(Loaded(repository)), "the shipped order, then the rest");
            Assert.Equal(0, repository.Rows("seed-test").Count(r => r.State == DefinitionRowState.Retired));
        }

        [Fact]
        public void Merge_LeavesRemovedRowsRemoved_AndFlagsAnAddedRowTheBaselineNowShips()
        {
            var repository = new InMemoryDefinitionRepository();
            Seeder(repository).Merge(Set(E(1, "a"), E(2, "b")), "v1");
            DefinitionModel removed = repository.Row("seed-test", "2");
            removed.State = DefinitionRowState.Removed;
            repository.Put(removed);
            repository.Put(new DefinitionModel
            {
                Kind = "seed-test", DefKey = "7", SortOrder = 2, State = DefinitionRowState.Added, SchemaVersion = 1, UpdatedBy = "admin",
                Patch = "{\"id\":7,\"name\":\"owner's\",\"power\":9,\"range\":1}",
            });
            Assert.Equal("1:a:1:10,7:owner's:9:1", Names(Loaded(repository)));

            DefinitionKindReport report = Seeder(repository).Merge(Set(E(1, "a"), E(2, "b2"), E(7, "upstream")), "v2");
            Assert.Equal(DefinitionRowState.Removed, repository.Row("seed-test", "2").State, "removed stays removed");
            Assert.Contains("b2", repository.Row("seed-test", "2").Baseline);
            Assert.Equal(DefinitionRowState.Added, repository.Row("seed-test", "7").State);
            Assert.True(repository.Row("seed-test", "7").Conflict, "an added row met a shipped one");
            Assert.Equal(1, report.Conflicts);
            Assert.Equal("1:a:1:10,7:owner's:9:1", Names(Loaded(repository)), "the owner's added row wins");

            DefinitionKindReport again = Seeder(repository).Merge(Set(E(1, "a"), E(2, "b2"), E(7, "upstream")), "v2");
            Assert.Equal(DefinitionSeedAction.Unchanged, again.Action);
        }

        [Fact]
        public void Merge_UpgradesStoredPatches_ToTheCodesSchema()
        {
            DefinitionKindInfo kind = Kinds.Get<SeedUpgradeEntry>();
            var repository = new InMemoryDefinitionRepository();
            // As an older server (schema 1) left the tables: one unedited row, one the owner edited.
            repository.Put(new DefinitionKindModel { Kind = "seed-upgrade", SchemaVersion = 1, BaselineHash = "old", Envelope = "{}" });
            repository.Put(new DefinitionModel { Kind = "seed-upgrade", DefKey = "1", SortOrder = 0, SchemaVersion = 1, State = DefinitionRowState.Baseline,
                Baseline = "{\"id\":1,\"name\":\"a\",\"power\":2}", BaselineHash = "x" });
            repository.Put(new DefinitionModel { Kind = "seed-upgrade", DefKey = "2", SortOrder = 1, SchemaVersion = 1, State = DefinitionRowState.Edited,
                Baseline = "{\"id\":2,\"name\":\"b\",\"power\":3}", BaselineHash = "y", Patch = "{\"power\":8}" });
            Assert.Throws<DefinitionException>(() => new DatabaseDefinitionSource(repository, Kinds).Load(kind));

            var shipped = new DefinitionSet<SeedUpgradeEntry>(kind, new[]
            {
                new SeedUpgradeEntry { Id = 1, Name = "a", Strength = 2 },
                new SeedUpgradeEntry { Id = 2, Name = "b", Strength = 3 },
            });
            Assert.Throws<DefinitionException>(() => Seeder(repository).Merge(shipped, "v2"));   // no upgrader: refused, nothing written
            Assert.Equal(1, repository.Kind("seed-upgrade").SchemaVersion);

            DefinitionKindReport report = Seeder(repository, DefinitionUpgraders.Of(new SeedUpgradeRename())).Merge(shipped, "v2");
            Assert.Equal(1, report.PatchesUpgraded);
            Assert.Equal("{\"strength\":8}", repository.Row("seed-upgrade", "2").Patch);
            Assert.All(repository.Rows("seed-upgrade"), r => Assert.Equal(2, r.SchemaVersion));
            var loaded = (DefinitionSet<SeedUpgradeEntry>)new DatabaseDefinitionSource(repository, Kinds).Load(kind);
            Assert.Equal("1:a:2,2:b:8", string.Join(",", loaded.Select(e => $"{e.Id}:{e.Name}:{e.Strength}")), "the owner's edit survives the rename");
            Assert.Contains("2:upgrade", repository.History("seed-upgrade").Select(h => $"{h.DefKey}:{h.Action}"));
        }

        [Fact]
        public void Upgraders_RefuseAMissingStep_ANewerDocument_AndTwoForOneStep()
        {
            var upgraders = DefinitionUpgraders.Of(new SeedUpgradeRename());
            var document = new JsonObject { ["power"] = 1 };
            Assert.Equal("{\"strength\":1}", upgraders.Upgrade("seed-upgrade", 1, 2, document).ToJsonString());
            Assert.Equal("{\"power\":1}", document.ToJsonString(), "the stored document is not changed in place");
            Assert.Throws<DefinitionException>(() => upgraders.Upgrade("seed-upgrade", 1, 3, document));
            Assert.Throws<DefinitionException>(() => upgraders.Upgrade("seed-upgrade", 3, 2, document));
            Assert.Throws<DefinitionException>(() => DefinitionUpgraders.Of(new SeedUpgradeRename(), new SeedUpgradeRename()));
            Assert.Equal(0, DefinitionUpgraders.Default.Count, "the shipped kinds are all at their first schema");
        }

        [Fact]
        public void ABadEdit_StopsTheLoad_NamingTheRow()
        {
            var repository = new InMemoryDefinitionRepository();
            Seeder(repository).Merge(Set(E(1, "a")), "v1");
            Edit(repository, "1", "{\"powr\":3}");
            DefinitionException unknown = Assert.Throws<DefinitionException>(() => Loaded(repository));
            Assert.Contains("row '1'", unknown.Message);
            Edit(repository, "1", "{\"id\":2}");
            Assert.Contains("key is '2'", Assert.Throws<DefinitionException>(() => Loaded(repository)).Message);
            Edit(repository, "1", "not json");
            Assert.Contains("not valid JSON", Assert.Throws<DefinitionException>(() => Loaded(repository)).Message);
        }
    }
}
