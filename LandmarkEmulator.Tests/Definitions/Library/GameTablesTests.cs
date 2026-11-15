// GameTablesTests.cs: the shared GameTables facade (LandmarkEmulator.Definitions/ClientTables/GameTables.cs; step S10
// of docs/refactor-plan.md, "Static data"; Phase 4 core-unblock) reads what GameTableManager's typed loader reads:
// old parse = new parse on synthetic tables (Data/ClientTables/core/, never client copies).

namespace LandmarkEmulator.Tests.Definitions.Library
{
    public sealed class GameTablesTests
    {
        private static string Fixture(string file) => Path.Combine(ClientTableFixtures.Folder("core"), file);

        /// <summary>(old entry type, new row type, file, whether it has an id column) of every table the facade has.</summary>
        public static IEnumerable<object[]> Tables => new[]
        {
            new object[] { typeof(PropDefEntry), typeof(PropDefsRow), "PropDefs.txt", true },
            new object[] { typeof(RecipeEntry), typeof(RecipesRow), "Recipes.txt", true },
            new object[] { typeof(RecipeComponentEntry), typeof(RecipeComponentsRow), "RecipeComponents.txt", true },
            new object[] { typeof(RecipeRecipeComponentMapEntry), typeof(RecipeRecipeComponentMapsRow), "RecipeRecipeComponentMaps.txt", true },
            new object[] { typeof(CraftingStationEntry), typeof(CraftingStationsRow), "CraftingStations.txt", true },
            new object[] { typeof(CraftingStationRecipeMappingEntry), typeof(CraftingStationRecipeMappingsRow), "CraftingStationRecipeMappings.txt", true },
            new object[] { typeof(PropRecipeComponentMapEntry), typeof(PropRecipeComponentMapsRow), "PropRecipeComponentMaps.txt", true },
            new object[] { typeof(InventoryDefinitionEntry), typeof(InventoryDefinitionRow), "InventoryDefinition.txt", true },
            // No id column ([GameData("BlackListEntries.txt", false)]): keyed by row, 1 = the first.
            new object[] { typeof(BlackListEntry), typeof(BlackListEntriesRow), "BlackListEntries.txt", false },
        };

        /// <summary>
        /// The same file through the old loader (GameTable&lt;Entry&gt;, columns by position) and the facade's
        /// KeyedClientTable&lt;Row&gt; (columns by header name): the same entries in the same order (a repeated id keeps its
        /// first row), field by field under the same names, the same counts, highest id and lookups, under an invariant
        /// and a comma-decimal culture.
        /// </summary>
        [Theory]
        [MemberData(nameof(Tables))]
        public void TheFacade_ReadsWhatTheOldLoaderReads(Type entryType, Type rowType, string file, bool hasId)
        {
            foreach (string culture in new[] { "en-US", "de-DE" })
            {
                CultureInfo previous = CultureInfo.CurrentCulture;
                try
                {
                    CultureInfo.CurrentCulture = new CultureInfo(culture);
                    object old = Activator.CreateInstance(typeof(GameTable<>).MakeGenericType(entryType), Fixture(file), hasId);
                    object now = typeof(KeyedClientTable<>).MakeGenericType(rowType).GetMethod("Load")!
                        .Invoke(null, new object[] { ClientTableFixtures.Folder("core") });
                    Compare(old, now, entryType, rowType, hasId, $"{file} ({culture})");
                }
                finally
                {
                    CultureInfo.CurrentCulture = previous;
                }
            }
        }

        private static void Compare(object old, object now, Type entryType, Type rowType, bool hasId, string what)
        {
            object Get(object o, string name) => o.GetType().GetProperty(name)!.GetValue(o);
            List<object> oldRows = ((IEnumerable)Get(old, "Entries")).Cast<object>().ToList();
            List<object> newRows = ((IEnumerable)Get(now, "Entries")).Cast<object>().ToList();
            Assert.True(oldRows.Count >= 2, $"{what}: {oldRows.Count} rows");
            Assert.Equal(oldRows.Count, newRows.Count);
            Assert.Equal(Get(old, "RecordCount"), Get(now, "RecordCount"));
            Assert.Equal(Get(old, "MaxId"), Get(now, "MaxId"));
            PropertyInfo[] columns = rowType.GetProperties();
            Assert.Equal(entryType.GetProperties().Select(p => p.Name), columns.Select(p => p.Name));
            for (int i = 0; i < oldRows.Count; i++)
                foreach (PropertyInfo column in columns)
                    Assert.True(Equals(entryType.GetProperty(column.Name)!.GetValue(oldRows[i]), column.GetValue(newRows[i])),
                        $"{what} row {i} {column.Name}: old {entryType.GetProperty(column.Name)!.GetValue(oldRows[i])}, new {column.GetValue(newRows[i])}");
            MethodInfo oldGet = old.GetType().GetMethod("GetEntry")!, newGet = now.GetType().GetMethod("GetEntry")!;
            IEnumerable<ulong> ids = hasId ? oldRows.Select(r => Convert.ToUInt64(entryType.GetProperty("Id")!.GetValue(r)))
                : Enumerable.Range(0, oldRows.Count + 2).Select(i => (ulong)i);   // rows 1..n, and 0 and n + 1 (none)
            foreach (ulong id in ids.Append(123456789UL))
            {
                object a = oldGet.Invoke(old, new object[] { id }), b = newGet.Invoke(now, new object[] { id });
                Assert.Equal(a == null, b == null);
                if (a != null)
                    Assert.Equal(entryType.GetProperty(columns[1].Name)!.GetValue(a), columns[1].GetValue(b));
            }
        }

        /// <summary>
        /// ComponentsOf: the facade's recipe components equal the old GameTableManager.ComponentsOf for every recipe of
        /// the fixtures (direct rows, mapped rows, one listed both ways, a map to a missing component), in order.
        /// </summary>
        [Fact]
        public void ComponentsOf_IsTheOldRule()
        {
            var manager = (GameTableManager)Activator.CreateInstance(typeof(GameTableManager), nonPublic: true)!;
            manager.RecipeComponentsForTests = new GameTable<RecipeComponentEntry>(Fixture("RecipeComponents.txt"), true);
            manager.RecipeRecipeComponentMapsForTests = new GameTable<RecipeRecipeComponentMapEntry>(Fixture("RecipeRecipeComponentMaps.txt"), true);
            try
            {
                GameTables.UseForTests(KeyedClientTable<RecipeComponentsRow>.Load(ClientTableFixtures.Folder("core")));
                GameTables.UseForTests(KeyedClientTable<RecipeRecipeComponentMapsRow>.Load(ClientTableFixtures.Folder("core")));
                int compared = 0;
                foreach (uint recipe in new uint[] { 10, 30, 99, 0, 77 })
                {
                    List<uint> old = manager.ComponentsOf(recipe).Select(c => c.Id).ToList();
                    List<uint> now = GameTables.ComponentsOf(recipe).Select(c => c.Id).ToList();
                    Assert.Equal(old, now);
                    compared += old.Count;
                }
                Assert.True(compared >= 4, $"{compared} components compared");
            }
            finally
            {
                GameTables.ResetForTests();
            }
        }

        /// <summary>The facade's tables: every public static KeyedClientTable property of GameTables.</summary>
        private static List<PropertyInfo> FacadeTables() => typeof(GameTables).GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(KeyedClientTable<>)).ToList();

        /// <summary>
        /// Phase 4 core step 2: with no client tables loaded (GameTableManager not initialised, as in every test) every
        /// facade table is null, as GameTableManager's is, and nothing is read, so a caller moved from
        /// GameTableManager.Instance.X to GameTables.X behaves as before: <c>?.</c> gives null, a plain member access and
        /// ComponentsOf throw the same NullReferenceException (the recorded exception of DevCommands/propcost.txt and of
        /// the 0x00F0 sweep rows 0x1D / 0x1F). A stand-in is used whatever GameTableManager holds.
        /// </summary>
        [Fact]
        public void AnUnloadedTable_IsNullWhereGameTableManagersIs()
        {
            GameTableManager manager = GameTableManager.Instance;
            IReadOnlyDictionary<Type, object> before = GameTables.SnapshotForTests();
            try
            {
                GameTables.ResetForTests();
                List<PropertyInfo> facade = FacadeTables();
                Assert.Equal(9, facade.Count);
                foreach (PropertyInfo table in facade)
                {
                    PropertyInfo old = typeof(GameTableManager).GetProperty(table.Name)!;
                    Assert.Null(old.GetValue(manager));
                    Assert.Null(table.GetValue(null));
                }
                Assert.Empty(GameTables.SnapshotForTests());

                Assert.Null(manager.PropDefs?.GetEntry(1));
                Assert.Null(GameTables.PropDefs?.GetEntry(1));
                Assert.Equal(typeof(NullReferenceException), Thrown(() => manager.PropDefs.GetEntry(1)));
                Assert.Equal(typeof(NullReferenceException), Thrown(() => GameTables.PropDefs.GetEntry(1)));
                Assert.Equal(typeof(NullReferenceException), Thrown(() => manager.CraftingStationRecipeMappings.Entries.ToList()));
                Assert.Equal(typeof(NullReferenceException), Thrown(() => GameTables.CraftingStationRecipeMappings.Entries.ToList()));
                Assert.Equal(typeof(NullReferenceException), Thrown(() => manager.ComponentsOf(1).ToList()));
                Assert.Equal(typeof(NullReferenceException), Thrown(() => GameTables.ComponentsOf(1).ToList()));
                Assert.Null(manager.BlackList?.Entries.Any());
                Assert.Null(GameTables.BlackList?.Entries.Any());

                var standIn = new KeyedClientTable<PropDefsRow>(new[] { new PropDefsRow { Id = 1, NameStringId = 7 } });
                GameTables.UseForTests(standIn);
                Assert.Same(standIn, GameTables.PropDefs);
            }
            finally
            {
                GameTables.RestoreForTests(before);
            }
        }

        /// <summary>Once GameTableManager's table is loaded, the facade reads its own copy of the file on first use (from
        /// the GameDataPath setting) and keeps it; a snapshot puts the state back exactly.</summary>
        [Fact]
        public void ALoadedOldTable_LetsTheFacadeReadTheFile()
        {
            GameTableManager manager = GameTableManager.Instance;
            IReadOnlyDictionary<Type, object> before = GameTables.SnapshotForTests();
            GameTable<RecipeEntry> recipes = manager.RecipesForTests;
            Microsoft.Extensions.Configuration.IConfiguration settings = LandmarkEmulator.Shared.Configuration.SharedConfiguration.ConfigurationForTests;
            try
            {
                GameTables.ResetForTests();
                LandmarkEmulator.Shared.Configuration.SharedConfiguration.ConfigurationForTests = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
                    .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = ClientTableFixtures.Folder("core") }).Build();
                manager.RecipesForTests = PlayerGoldenWorld.Table<RecipeEntry>();
                KeyedClientTable<RecipesRow> read = GameTables.Recipes;
                Assert.NotNull(read);
                Assert.Equal(KeyedClientTable<RecipesRow>.Load(ClientTableFixtures.Folder("core")).RecordCount, read.RecordCount);
                Assert.Same(read, GameTables.Recipes);
                Assert.Null(GameTables.PropDefs);   // its old table is still null
            }
            finally
            {
                manager.RecipesForTests = recipes;
                LandmarkEmulator.Shared.Configuration.SharedConfiguration.ConfigurationForTests = settings;
                GameTables.RestoreForTests(before);
            }
            Assert.Equal(before.Keys.OrderBy(t => t.Name), GameTables.SnapshotForTests().Keys.OrderBy(t => t.Name));
        }

        private static Type Thrown(Action action)
        {
            try
            {
                action();
                return null;
            }
            catch (Exception e)
            {
                return e.GetType();
            }
        }

        /// <summary>A stand-in table made in code is keyed like a loaded one (the first row of a repeated id wins).</summary>
        [Fact]
        public void AStandInTable_IsKeyedLikeALoadedOne()
        {
            var table = new KeyedClientTable<PropDefsRow>(new[]
            {
                new PropDefsRow { Id = 5, NameStringId = 1 }, new PropDefsRow { Id = 3 }, new PropDefsRow { Id = 5, NameStringId = 2 },
            });
            Assert.Equal(2, table.RecordCount);
            Assert.Equal(5UL, table.MaxId);
            Assert.Equal(1u, table.GetEntry(5).NameStringId);
            Assert.Equal(new uint[] { 5, 3 }, table.Entries.Select(r => r.Id).ToArray());
            Assert.Null(table.Table);
        }
    }
}
