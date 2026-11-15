// DatabaseDefinitionSourceTests.cs: the shipped definitions through the world's definition tables (rewrite step S7;
// docs/refactor-plan.md, "Static data"): seeded from the files into an in-memory repository, every kind loads as the
// same set as from the files, and the definition golden byte tests pass with the store on the database source.

using System.Runtime.ExceptionServices;

namespace LandmarkEmulator.Tests.Definitions.Seeding
{
    public sealed class DatabaseDefinitionSourceTests
    {
        private static string Shipped => Path.Combine(AppContext.BaseDirectory, "data", "definitions");

        private static readonly DateTime At = new(2026, 11, 14, 10, 0, 0, DateTimeKind.Utc);

        /// <summary>The shipped files seeded into a new in-memory repository, and the source over it.</summary>
        private static (InMemoryDefinitionRepository Repository, FileDefinitionSource Files, DefinitionSeedReport Report) Seeded()
        {
            var files = new FileDefinitionSource(Shipped);
            var repository = new InMemoryDefinitionRepository();
            DefinitionSeedReport report = new DefinitionSeeder(repository, clock: () => At).Run(files, files.ReadManifest()?.BaselineVersion);
            return (repository, files, report);
        }

        /// <summary>
        /// Every kind of the shipped files, seeded and read back through <see cref="DatabaseDefinitionSource"/>, is the set
        /// the files give: the same keys in the same order and the same kind hash (which covers every entry's canonical
        /// JSON, the envelope and the schema version). The tables hold one row per entry and one kind row per kind.
        /// </summary>
        [Fact]
        public void EveryShippedKind_LoadsTheSame_FromTheSeededTables()
        {
            (InMemoryDefinitionRepository repository, FileDefinitionSource files, DefinitionSeedReport report) = Seeded();
            IReadOnlyList<DefinitionSet> fromFiles = files.LoadAll();
            Assert.True(fromFiles.Count > 10, "the shipped kinds");
            Assert.Equal(fromFiles.Count, report.Kinds.Count);
            Assert.All(report.Kinds, k => Assert.Equal(DefinitionSeedAction.Seeded, k.Action, k.Kind));
            Assert.Equal(fromFiles.Count, repository.Saves, "one transaction per kind");
            Assert.Equal(fromFiles.Sum(s => s.Count), repository.RowCount, "one row per entry");

            var source = new DatabaseDefinitionSource(repository);
            IReadOnlyList<DefinitionSet> fromTables = source.LoadAll();
            Assert.Equal(string.Join(",", fromFiles.Select(s => s.Kind.Kind)), string.Join(",", fromTables.Select(s => s.Kind.Kind)));
            for (int i = 0; i < fromFiles.Count; i++)
            {
                DefinitionSet file = fromFiles[i], table = fromTables[i];
                Assert.Equal(file.Count, table.Count, file.Kind.Kind);
                Assert.Equal(string.Join(",", file.Keys), string.Join(",", table.Keys), file.Kind.Kind + " keys in order");
                Assert.Equal(file.Hash, table.Hash, file.Kind.Kind + " kind hash");
                Assert.Equal(file.Hash, repository.Kind(file.Kind.Kind).BaselineHash, file.Kind.Kind + " stored hash");
            }
        }

        /// <summary>A second start with the same files writes nothing.</summary>
        [Fact]
        public void ASecondStart_WithTheSameFiles_WritesNothing()
        {
            (InMemoryDefinitionRepository repository, FileDefinitionSource files, DefinitionSeedReport first) = Seeded();
            int saves = repository.Saves, rows = repository.RowCount;
            DefinitionSeedReport second = new DefinitionSeeder(repository).Run(files, "another version");
            Assert.All(second.Kinds, k => Assert.Equal(DefinitionSeedAction.Unchanged, k.Action, k.Kind));
            Assert.Equal(saves, repository.Saves);
            Assert.Equal(rows, repository.RowCount);
            Assert.Contains("0 kind(s) seeded, 0 merged", second.ToString());
            Assert.Contains($"{first.Kinds.Count} kind(s) seeded", first.ToString());
        }

        /// <summary>
        /// <see cref="DefinitionStore.SourceOf"/> with <c>Source = Database</c> seeds the tables it is given and reads them;
        /// without tables it refuses (the login server and a world without a world database).
        /// </summary>
        [Fact]
        public void TheStore_WithSourceDatabase_SeedsThenReadsTheTables()
        {
            var repository = new InMemoryDefinitionRepository();
            var config = new DefinitionsConfig { Source = DefinitionSourceKind.Database };
            IDefinitionSource source = DefinitionStore.SourceOf(config, out ItemDefinitionBlockCache blocks, repository);
            Assert.True(source is DatabaseDefinitionSource, source.GetType().Name);
            Assert.Equal(2885, blocks.Count, "the captured item blocks come from the files");
            Assert.True(repository.RowCount > 6000, "seeded: " + repository.RowCount);
            Assert.Contains("in-memory definitions (from files", source.Description);
            Assert.Contains("seeded", source.Description);
            Assert.Throws<DefinitionException>(() => DefinitionStore.SourceOf(config, out _));
            Assert.True(DefinitionStore.SourceOf(new DefinitionsConfig(), out _, repository) is FileDefinitionSource, "Files ignores the tables");
        }

        /// <summary>
        /// The definition golden byte tests (the 0x4B login list, its relogin tag, the parsed records, the goal template
        /// and records, the PropBase list, the reference data bodies, the tint palette) and the static-table goldens of
        /// the moved tables, run with the store on the database source over the seeded tables: the same bytes. The store
        /// goes back to the shipped files afterwards.
        /// </summary>
        [Fact]
        public void TheDefinitionGoldens_PassWithSourceDatabase()
        {
            var (repository, _, _) = Seeded();
            try
            {
                DefinitionStore.Use(new DatabaseDefinitionSource(repository), ItemBlockCacheFile.ReadFrom(Shipped));
                Assert.Contains("in-memory definitions", DefinitionStore.Description);
                int ran = Run(typeof(DefinitionGoldenTests)) + Run(typeof(StaticTableGoldenTests));
                Assert.True(ran > 20, "golden tests run: " + ran);
            }
            finally
            {
                DefinitionStore.Open(new DefinitionsConfig());
            }
        }

        /// <summary>Every test of a class (each data row of a theory), as the runner would; the first failure is rethrown.</summary>
        private static int Run(Type type)
        {
            int ran = 0;
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance).OrderBy(m => m.Name, StringComparer.Ordinal))
            {
                FactAttribute fact = method.GetCustomAttribute<FactAttribute>();
                if (fact == null || fact.Skip != null)
                    continue;
                var rows = new List<object[]>();
                if (fact is TheoryAttribute)
                {
                    rows.AddRange(method.GetCustomAttributes<InlineDataAttribute>().Select(a => a.Data));
                    foreach (MemberDataAttribute data in method.GetCustomAttributes<MemberDataAttribute>())
                        rows.AddRange(data.GetData(method));
                }
                else
                    rows.Add(Array.Empty<object>());
                foreach (object[] row in rows)
                {
                    object instance = Activator.CreateInstance(type);
                    try
                    {
                        method.Invoke(instance, row);
                    }
                    catch (TargetInvocationException e) when (e.InnerException != null)
                    {
                        ExceptionDispatchInfo.Throw(e.InnerException);
                    }
                    finally
                    {
                        (instance as IDisposable)?.Dispose();
                    }
                    ran++;
                }
            }
            return ran;
        }
    }
}
