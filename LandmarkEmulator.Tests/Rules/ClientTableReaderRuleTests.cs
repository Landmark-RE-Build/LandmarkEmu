// ClientTableReaderRuleTests.cs: the client tables lane L5's systems read through ClientTable<T> (step S10 of the
// rework, docs/refactor-plan.md "Static data") give the rows the hand-written readers before them gave.
using OldComponent = LandmarkEmulator.Shared.GameTable.Model.RecipeComponentEntry;
using OldComponentMap = LandmarkEmulator.Shared.GameTable.Model.RecipeRecipeComponentMapEntry;
using OldRecipe = LandmarkEmulator.Shared.GameTable.Model.RecipeEntry;
using OldStationMapping = LandmarkEmulator.Shared.GameTable.Model.CraftingStationRecipeMappingEntry;
using OldTables = LandmarkEmulator.Shared.GameTable.GameTableManager;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved the item and production systems' own readers of the client's '^' tables to the typed reader
    /// <see cref="ClientTable{T}"/> (columns by header name, invariant numbers). Each test reads a small synthetic table
    /// (Data/ClientTables/L5/, never a copy of a client file) with the cases a reader can differ on (comment and blank lines, a short row, an
    /// unreadable or empty cell, a repeated id, a comma-decimal machine culture), runs the replaced reader's code as it
    /// was (kept here as the reference) and the system's new one on it, and compares the two.
    /// </summary>
    public sealed class ClientTableReaderRuleTests : IDisposable
    {
        private readonly CultureInfo culture = CultureInfo.CurrentCulture;
        private readonly string folder = Path.Combine(Path.GetTempPath(), "lmemu-tests-" + Guid.NewGuid().ToString("N"));
        private readonly PropertyInfo shared = typeof(SharedConfiguration).GetProperty(nameof(SharedConfiguration.Configuration))!;
        private readonly object config;

        public ClientTableReaderRuleTests()
        {
            Directory.CreateDirectory(folder);
            config = shared.GetValue(null);
            shared.GetSetMethod(true)!.Invoke(null, new object[] { new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = folder }).Build() });
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = culture;
            shared.GetSetMethod(true)!.Invoke(null, new[] { config });
            try { Directory.Delete(folder, true); } catch (IOException) { }
        }

        /// <summary>
        /// Copies lane L5's synthetic fixture <paramref name="file"/> (Data/ClientTables/L5/, never a copy of a client
        /// file) into the test's game data folder, where both the old reader and the new one read it.
        /// </summary>
        private void Fixture(string file)
            => File.Copy(Path.Combine(ClientTableFixtures.Folder("L5"), file), Path.Combine(folder, file), true);

        /// <summary>A value as invariant text, floats to the bit ("R"), so two readings compare exactly.</summary>
        private static string Text(object value) => value switch
        {
            float f => f.ToString("R", CultureInfo.InvariantCulture),
            null => "null",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture),
        };

        /// <summary>The public properties of a record, in declaration order, as "Name=value" text.</summary>
        private static string Fields(object record) => string.Join(" ", record.GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.Name != "EqualityContract")
            .Select(p => p.Name + "=" + Text(p.GetValue(record))));

        // ---- DurabilitySet.txt (Items/Durability.cs) ---------------------------------------------------------------

        /// <summary>The reader Durability.Sets had before step S10 (positions 0-3 after the first line, skipping any row that lacks one).</summary>
        private static Dictionary<uint, (float Count, float LossPerDamage, float LossPerDeath)> OldDurabilitySets(string path)
        {
            var map = new Dictionary<uint, (float, float, float)>();
            foreach (string line in File.ReadLines(path).Skip(1))
            {
                string[] f = line.Split('^');
                var invariant = CultureInfo.InvariantCulture;
                var number = NumberStyles.Float;
                if (f.Length > 3 && uint.TryParse(f[0], out uint id) && float.TryParse(f[1], number, invariant, out float count)
                    && float.TryParse(f[2], number, invariant, out float perDamage)
                    && float.TryParse(f[3], number, invariant, out float perDeath))
                    map[id] = (count, perDamage, perDeath);
            }
            return map;
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void DurabilitySets_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            string path = Path.Combine(folder, "DurabilitySet.txt");
            Fixture("DurabilitySet.txt");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            var expected = OldDurabilitySets(path).Select(e => $"{e.Key}: Count={Text(e.Value.Count)} "
                + $"LossPerDamage={Text(e.Value.LossPerDamage)} LossPerDeath={Text(e.Value.LossPerDeath)}").ToList();

            object cache = Durability.SetsCacheForTests;
            try
            {
                Durability.SetsCacheForTests = null;
                System.Collections.IDictionary sets = Durability.SetsForTests;
                var actual = sets.Keys.Cast<object>().Select(k => $"{k}: {Fields(sets[k]!)}").ToList();
                Assert.Equal(new[] { 1u, 2u, 6u, 7u }, OldDurabilitySets(path).Keys.ToArray());
                Assert.Equal(expected, actual);
            }
            finally
            {
                Durability.SetsCacheForTests = cache;
            }
        }

        // ---- CraftingCategoryGroupMapDefinitions.txt (Items/Salvaging.cs) ------------------------------------------

        /// <summary>The reader Salvaging.CategoryGroups had before step S10 (positions 1 and 2, comment and blank lines skipped).</summary>
        private static Dictionary<uint, HashSet<uint>> OldCategoryGroups(string path)
        {
            var groups = new Dictionary<uint, HashSet<uint>>();
            foreach (string line in File.ReadLines(path))
            {
                if (line.Length == 0 || line[0] == '#')
                    continue;
                string[] f = line.Split('^');
                if (f.Length >= 3 && uint.TryParse(f[1], out uint category) && uint.TryParse(f[2], out uint group))
                {
                    if (!groups.TryGetValue(group, out var set))
                        groups[group] = set = new HashSet<uint>();
                    set.Add(category);
                }
            }
            return groups;
        }

        private static List<string> Groups(Dictionary<uint, HashSet<uint>> groups)
            => groups.Select(g => $"{g.Key}: {string.Join(",", g.Value)}").ToList();

        [Fact]
        public void CraftingCategoryGroups_AreTheGroupsTheOldReaderGave()
        {
            string path = Path.Combine(folder, "CraftingCategoryGroupMapDefinitions.txt");
            Fixture("CraftingCategoryGroupMapDefinitions.txt");
            Dictionary<uint, HashSet<uint>> cache = Salvaging.CategoryGroupsCacheForTests;
            try
            {
                Salvaging.CategoryGroupsCacheForTests = null;
                Assert.Equal(new List<string> { "1: 26", "2: 32,33", "3: 42", "4: 43" }, Groups(OldCategoryGroups(path)));
                Assert.Equal(Groups(OldCategoryGroups(path)), Groups(Salvaging.CategoryGroupsForTests));
            }
            finally
            {
                Salvaging.CategoryGroupsCacheForTests = cache;
            }
        }

        // ---- RefItemQuality.txt (Inventory/Inventory.cs) -----------------------------------------------------------

        /// <summary>The reader Inventory.FillDefinition had before step S10 (GameDataFiles.Rows, rows of five cells or more, position 4).</summary>
        private static Dictionary<uint, float> OldCostMultipliers(string path)
            => File.ReadLines(path).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('^'))
                .Where(r => r.Length > 4).ToDictionary(r => uint.Parse(r[0]), r => float.Parse(r[4], CultureInfo.InvariantCulture));

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void CostMultipliers_AreTheValuesTheOldReaderGave(string machineCulture)
        {
            string path = Path.Combine(folder, "RefItemQuality.txt");
            Fixture("RefItemQuality.txt");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            var expected = OldCostMultipliers(path).Select(e => $"{e.Key}: {Text(e.Value)}").ToList();
            Dictionary<uint, float> cache = Inventory.CostMultipliersForTests;
            try
            {
                Inventory.CostMultipliersForTests = null;
                Inventory.FillDefinition(new InventoryItem(), 1);
                Assert.Equal(new List<string> { "0: 2", "1: 3.5", "3: 5", "4: 10" }, expected);
                Assert.Equal(expected, Inventory.CostMultipliersForTests.Select(e => $"{e.Key}: {Text(e.Value)}").ToList());
            }
            finally
            {
                Inventory.CostMultipliersForTests = cache;
            }
        }

        // ---- Malformed files: the behaviour the S10 moves changed, accepted (Phase 4 core-unblock) ------------------
        // The shipped 0.695 tables are well-formed, so these only pin what the new readers do with a broken file: the
        // orchestrator accepted the changes, and a later step must not change them unnoticed.

        /// <summary>A DurabilitySet.txt without its header line: no sets (the old reader skipped the first line and read
        /// the rest by position; the typed reader needs the header's names), logged, equipment never wears.</summary>
        [Fact]
        public void Malformed_ADurabilityTableWithoutAHeader_GivesNoSets()
        {
            File.WriteAllLines(Path.Combine(folder, "DurabilitySet.txt"), new[] { "1^100^0^0^7^", "2^250^0.25^12.75^7^" });
            Assert.Empty(DurabilitySetsRead());
        }

        /// <summary>A DurabilitySet.txt whose header lacks a column the server reads (LOSS_PER_DEATH): no sets.</summary>
        [Fact]
        public void Malformed_ADurabilityHeaderWithoutAColumn_GivesNoSets()
        {
            File.WriteAllLines(Path.Combine(folder, "DurabilitySet.txt"),
                new[] { "#*ID^DURABILITY_COUNT^LOSS_PER_HP_DMG^ZERO_COUNT_DESCRIPTION_ID^", "1^100^0^7^", "2^250^0.25^7^" });
            Assert.Empty(DurabilitySetsRead());
        }

        private System.Collections.IDictionary DurabilitySetsRead()
        {
            object cache = Durability.SetsCacheForTests;
            try
            {
                Durability.SetsCacheForTests = null;
                System.Collections.IDictionary sets = Durability.SetsForTests;
                return new System.Collections.Hashtable(sets);
            }
            finally
            {
                Durability.SetsCacheForTests = cache;
            }
        }

        /// <summary>
        /// RefItemQuality.txt with an unreadable cost cell and one with a thousands separator ("1,000.5"): those rows are
        /// skipped and the others read (the old reader's float.Parse threw on "abc" on every item record, and took
        /// "1,000.5" as 1000.5); a header without the cost column gives no multipliers at all (every item record then
        /// carries 0, as with no file).
        /// </summary>
        [Fact]
        public void Malformed_AnUnreadableOrThousandsCostCell_SkipsItsRow()
        {
            string path = Path.Combine(folder, "RefItemQuality.txt");
            File.WriteAllLines(path, new[]
            {
                "#*ID^NAME_ID^COLOR_ID^ITEM_CRAFTED_FX^COST_MULTIPLIER^SHOW_NOTIFICATION^",
                "0^100^1^200^2^0^",
                "1^101^2^201^abc^1^",
                "2^102^3^202^1,000.5^1^",
                "x^103^4^203^4^1^",
                "3^103^4^203^5^1^",
            });
            Assert.Throws<FormatException>(() => OldCostMultipliers(path));
            Assert.Equal(new List<string> { "0: 2", "3: 5" }, CostMultipliersRead());

            File.WriteAllLines(path, new[] { "#*ID^NAME_ID^COLOR_ID^", "0^100^1^", "1^101^2^" });
            Assert.Empty(CostMultipliersRead());
        }

        private List<string> CostMultipliersRead()
        {
            Dictionary<uint, float> cache = Inventory.CostMultipliersForTests;
            try
            {
                Inventory.CostMultipliersForTests = null;
                Inventory.FillDefinition(new InventoryItem(), 1);
                return Inventory.CostMultipliersForTests.Select(e => $"{e.Key}: {Text(e.Value)}").ToList();
            }
            finally
            {
                Inventory.CostMultipliersForTests = cache;
            }
        }

        // ---- CharacterCreateOptions.txt, CharCreateOptionEqualities.txt (Items/Unlockers.cs) -----------------------

        /// <summary>Column <paramref name="i"/> as GameDataFiles.U read it (0 when missing or not a number).</summary>
        private static uint U(string[] row, int i) => i < row.Length && uint.TryParse(row[i], out uint v) ? v : 0;

        /// <summary>The rows GameDataFiles.Rows gave (comment and blank lines skipped, header included as a comment).</summary>
        private static List<string[]> OldRows(string path)
            => File.ReadLines(path).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('^')).ToList();

        [Fact]
        public void ParlorUnlockOptions_AreTheOptionsTheOldReaderGave()
        {
            Fixture("CharacterCreateOptions.txt");
            Fixture("CharCreateOptionEqualities.txt");
            // Unlockers.Ensure before step S10: the option rows by id (the first row of an id) and the equalities.
            var rows = OldRows(Path.Combine(folder, "CharacterCreateOptions.txt")).GroupBy(r => U(r, 0))
                .ToDictionary(g => g.Key, g => (DefaultUnlocked: U(g.First(), 8) != 0, Item: U(g.First(), 10)));
            var equalities = OldRows(Path.Combine(folder, "CharCreateOptionEqualities.txt")).GroupBy(r => U(r, 1))
                .ToDictionary(g => g.Key, g => g.Select(r => U(r, 2)).ToList());
            uint[] OldOptions(uint item)
            {
                var granted = new SortedSet<uint>();
                foreach (var (id, row) in rows)
                {
                    if (row.Item != item || row.DefaultUnlocked)
                        continue;
                    granted.Add(id);
                    if (equalities.TryGetValue(id, out var same))
                        foreach (uint other in same)
                            if (rows.TryGetValue(other, out var o) && !o.DefaultUnlocked)
                                granted.Add(other);
                }
                return granted.ToArray();
            }

            var options = Unlockers.OptionsCacheForTests;
            var grants = Unlockers.GrantsCacheForTests;
            try
            {
                Unlockers.GrantsCacheForTests = null;
                Unlockers.EnsureForTests();
                Assert.Equal(rows.Select(r => $"{r.Key}: {r.Value}").ToList(),
                    Unlockers.OptionsCacheForTests.Select(r => $"{r.Key}: {r.Value}").ToList());
                List<uint> items = rows.Values.Where(r => r.Item != 0).Select(r => r.Item).Distinct().ToList();
                Assert.Equal(new List<uint> { 900, 901, 903 }, items);
                Assert.True(items.All(Unlockers.GrantsCacheForTests.ContainsKey));
                foreach (var (item, grant) in Unlockers.GrantsCacheForTests)
                    Assert.Equal(string.Join(",", OldOptions(item)), string.Join(",", grant.Options));
                Assert.Equal("50,51", string.Join(",", Unlockers.GrantsCacheForTests[900].Options));
                Assert.Equal("52,53", string.Join(",", Unlockers.GrantsCacheForTests[901].Options));
            }
            finally
            {
                Unlockers.OptionsCacheForTests = options;
                Unlockers.GrantsCacheForTests = grants;
            }
        }

        // ---- The Recipes family through GameTables (Production/CraftingStations.cs, Crafting.cs, RecipeBook.cs,
        // Items/Salvaging.cs) ----------------------------------------------------------------------------------------

        /// <summary>A SendSelf recipe record as one line of text (every field the record builder sets).</summary>
        private static string Record(SendSelfToClient.RecipeData.Recipe r)
            => $"{r.RecipeId} type {r.RecipeType} sort {r.SortOrder} item {r.Itemid} x{r.Quantity} name {r.NameId.Id} "
                + $"desc {r.DescriptionId.Id} icon {r.IconId} catalyst {r.AllowCatalyst} tracker {r.TrackerAchievementId} "
                + $"queue {r.MaxQueue} cast {Text(r.CastingTime)} stack {r.StackSize} cooldown {r.CooldownTotal} "
                + $"categories [{string.Join(",", r.Categories)}] components ["
                + string.Join("; ", r.Components.Select(c => $"{c.Index} type {c.ComponentType} item {c.ItemId} x{c.Quantity} "
                    + $"name {c.NameId.Id} icon {c.IconId} desc {c.DescriptionId.Id}")) + "]";

        /// <summary>
        /// CraftingStations.BuildRecipeRecords as it was before step S10, over GameTableManager's typed tables (the
        /// reference for <see cref="RecipeRecords_AreTheRecordsTheOldTablesGave"/>).
        /// </summary>
        private static List<SendSelfToClient.RecipeData.Recipe> OldRecipeRecords(OldTables tables, IEnumerable<uint> knownRecipes, int limit)
        {
            var known = new HashSet<uint>(knownRecipes);
            var records = new List<SendSelfToClient.RecipeData.Recipe>();
            foreach (uint recipeId in tables.CraftingStationRecipeMappingsForTests.Entries.Select(m => m.RecipeId).Where(known.Contains).Distinct().Take(limit))
            {
                OldRecipe recipe = tables.RecipesForTests.GetEntry(recipeId);
                if (recipe == null)
                    continue;
                var output = ItemDefinitionManager.Get(recipe.ItemDefinitionId);
                var record = new SendSelfToClient.RecipeData.Recipe
                {
                    RecipeId = recipe.Id,
                    RecipeType = recipe.RecipeType,
                    SortOrder = recipe.SortOrder,
                    Itemid = recipe.ItemDefinitionId,
                    Quantity = recipe.ItemCount,
                    NameId = new LandmarkEmulator.Shared.Game.LandmarkText(recipe.OverrideNameId != 0 ? recipe.OverrideNameId : output?.NameId ?? 0),
                    DescriptionId = new LandmarkEmulator.Shared.Game.LandmarkText(output?.DescriptionId ?? 0),
                    IconId = output?.ImageSetId ?? 0,
                    AllowCatalyst = recipe.AllowCatalyst,
                    TrackerAchievementId = Achievements.WatchableGoal(recipe.TrackerAchievementId),
                    MaxQueue = recipe.MaxQueue,
                    CastingTime = recipe.CastingTime,
                    StackSize = recipe.StackSize,
                    CooldownTotal = (uint)recipe.CooldownTime
                };
                if (output != null)
                    record.Categories.AddRange(output.Categories);
                uint index = 0;
                foreach (OldComponent component in tables.ComponentsOf(recipe.Id))
                {
                    var item = ItemDefinitionManager.Get(component.ComponentId);
                    record.Components.Add(new SendSelfToClient.RecipeData.Recipe.RecipeComponent
                    {
                        Index = index++,
                        ComponentType = component.ComponentType,
                        ItemId = component.ComponentId,
                        Quantity = component.ComponentCount,
                        NameId = new LandmarkEmulator.Shared.Game.LandmarkText(component.NameId != 0 ? component.NameId : item?.NameId ?? 0),
                        IconId = component.IconId != 0 ? component.IconId : item?.ImageSetId ?? 0,
                        DescriptionId = new LandmarkEmulator.Shared.Game.LandmarkText(component.DescriptionId)
                    });
                }
                records.Add(record);
            }
            return records;
        }

        /// <summary>
        /// The Recipes family (Recipes, RecipeComponents, RecipeRecipeComponentMaps and CraftingStationRecipeMappings),
        /// which lane L5's crafting, salvaging and recipe-book code reads through the GameTables facade since step S10:
        /// on synthetic tables (Data/ClientTables/L5/: a repeated id in every table, a recipe at two stations, a station
        /// mapping to a missing recipe and to one not known, a component listed directly and through the map, one item in
        /// two component rows, a map to a missing component) the SendSelf recipe records, every recipe's components, the
        /// recipe fields the crafting and unlock rules read and the station lookups are those of GameTableManager's
        /// tables, under an invariant and a comma-decimal culture.
        /// </summary>
        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void RecipeRecords_AreTheRecordsTheOldTablesGave(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            string[] files = { "Recipes.txt", "RecipeComponents.txt", "RecipeRecipeComponentMaps.txt", "CraftingStationRecipeMappings.txt" };
            foreach (string file in files)
                Fixture(file);
            var old = (OldTables)Activator.CreateInstance(typeof(OldTables), nonPublic: true)!;
            old.RecipesForTests = new LandmarkEmulator.Shared.GameTable.GameTable<OldRecipe>(Path.Combine(folder, files[0]), true);
            old.RecipeComponentsForTests = new LandmarkEmulator.Shared.GameTable.GameTable<OldComponent>(Path.Combine(folder, files[1]), true);
            old.RecipeRecipeComponentMapsForTests = new LandmarkEmulator.Shared.GameTable.GameTable<OldComponentMap>(Path.Combine(folder, files[2]), true);
            old.CraftingStationRecipeMappingsForTests = new LandmarkEmulator.Shared.GameTable.GameTable<OldStationMapping>(Path.Combine(folder, files[3]), true);
            IReadOnlyDictionary<Type, object> facade = GameTables.SnapshotForTests();
            try
            {
                GameTables.UseForTests(KeyedClientTable<RecipesRow>.Load(folder));
                GameTables.UseForTests(KeyedClientTable<RecipeComponentsRow>.Load(folder));
                GameTables.UseForTests(KeyedClientTable<RecipeRecipeComponentMapsRow>.Load(folder));
                GameTables.UseForTests(KeyedClientTable<CraftingStationRecipeMappingsRow>.Load(folder));

                uint[] known = { 40, 41, 42, 43, 77 };
                foreach (int limit in new[] { int.MaxValue, 2 })
                    Assert.Equal(OldRecipeRecords(old, known, limit).Select(Record).ToList(),
                        CraftingStations.BuildRecipeRecords(known, limit).Select(Record).ToList());
                List<SendSelfToClient.RecipeData.Recipe> records = CraftingStations.BuildRecipeRecords(known);
                Assert.Equal(new[] { 40u, 41u, 42u, 43u }, records.Select(r => r.RecipeId).ToArray());
                Assert.Equal(new[] { 3102u, 3101u }, records[0].Components.Select(c => c.ItemId).ToArray());

                foreach (uint id in new uint[] { 0, 40, 41, 42, 43, 44, 77, 99 })
                {
                    Assert.Equal(old.ComponentsOf(id).Select(Fields).ToList(), GameTables.ComponentsOf(id).Select(Fields).ToList());
                    OldRecipe was = old.RecipesForTests.GetEntry(id);
                    RecipesRow now = GameTables.Recipes.GetEntry(id);
                    Assert.Equal(was == null, now == null);
                    if (was != null)
                        Assert.Equal(
                            (was.DefaultLearned, was.CanCraftWithoutStation, was.VisibilityRequirementId, was.MaxQueue, was.ItemCount, was.ItemDefinitionId, was.RecipeType),
                            (now.DefaultLearned, now.CanCraftWithoutStation, now.VisibilityRequirementId, now.MaxQueue, now.ItemCount, now.ItemDefinitionId, now.RecipeType));
                    foreach (uint station in new uint[] { 9, 12, 99 })
                        Assert.Equal(old.CraftingStationRecipeMappingsForTests.Entries.Any(m => m.CraftingStationId == station && m.RecipeId == id),
                            GameTables.CraftingStationRecipeMappings.Entries.Any(m => m.CraftingStationId == station && m.RecipeId == id));
                }
                Assert.Equal(2, GameTables.ComponentsOf(41).Count(c => c.ComponentId == 3103));
                // RecipeBook's Lumen Station unlocks and its prop-recipe scans read the recipes in file order.
                Assert.Equal(old.RecipesForTests.Entries.Select(r => r.Id), GameTables.Recipes.Entries.Select(r => r.Id));
            }
            finally
            {
                GameTables.RestoreForTests(facade);
            }
        }
    }
}
