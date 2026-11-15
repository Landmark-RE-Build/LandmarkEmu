// GameTables.cs: the one shared, loaded ClientTable<T> facade over the client tables that GameTableManager
// (Shared/GameTable) loads and many files read (step S10 of docs/refactor-plan.md, "Static data"; Phase 4
// core-unblock). A lane moves a caller from GameTableManager.Instance.X to GameTables.X one file at a time: the members
// are the old ones (Entries, GetEntry, RecordCount, MaxId, ComponentsOf) and the rows parse the same
// (Tests/Definitions/Library/GameTablesTests: old parse = new parse on synthetic tables). While GameTableManager still
// exists, a table is null wherever GameTableManager's is (Phase 4 core step 2), so a moved caller behaves as before.
using LandmarkEmulator.Shared.GameTable;

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// The shared client tables, each read once from the game data folder (<c>GameDataPath</c>, as GameTableManager) on
    /// first use and kept for the process. Strict like the old loader: a missing file, column or bad cell throws (the
    /// old loader stopped the start; the start still loads GameTableManager first, so a server that starts has every
    /// file). Tests stand in a table with <see cref="UseForTests{T}"/> and put them back with <see cref="ResetForTests"/>
    /// (or exactly as they were with <see cref="SnapshotForTests"/> and <see cref="RestoreForTests"/>).
    /// <para><b>Null where the old table was null</b> (Phase 4 core step 2): until GameTableManager is retired, a table
    /// that is neither stood in nor read yet is null as long as GameTableManager's table of the same file is null (it is
    /// not initialised: tests, tools, and the start before <c>GameTableManager.Initialise</c>), and nothing is read. A
    /// caller moved from <c>GameTableManager.Instance.X</c> to <c>GameTables.X</c> therefore sees what it saw before:
    /// <c>?.</c> gives null, a plain member access throws the same NullReferenceException (ComponentsOf too), so no
    /// golden that recorded the old null path changes (GameTablesTests.AnUnloadedTable_IsNullWhereGameTableManagersIs).
    /// Once GameTableManager's table is loaded, the facade reads its own copy of the file on first use, as before.</para>
    /// </summary>
    public static class GameTables
    {
        private static readonly object sync = new();
        private static readonly Dictionary<Type, object> tables = new();
        private static ILookup<uint, RecipeComponentsRow> componentsByRecipe;

        /// <summary>PropDefs.txt (the old GameTableManager.PropDefs).</summary>
        public static KeyedClientTable<PropDefsRow> PropDefs => Get<PropDefsRow>();
        /// <summary>Recipes.txt (GameTableManager.Recipes).</summary>
        public static KeyedClientTable<RecipesRow> Recipes => Get<RecipesRow>();
        /// <summary>RecipeComponents.txt (GameTableManager.RecipeComponents).</summary>
        public static KeyedClientTable<RecipeComponentsRow> RecipeComponents => Get<RecipeComponentsRow>();
        /// <summary>RecipeRecipeComponentMaps.txt (GameTableManager.RecipeRecipeComponentMaps).</summary>
        public static KeyedClientTable<RecipeRecipeComponentMapsRow> RecipeRecipeComponentMaps => Get<RecipeRecipeComponentMapsRow>();
        /// <summary>CraftingStations.txt (GameTableManager.CraftingStations).</summary>
        public static KeyedClientTable<CraftingStationsRow> CraftingStations => Get<CraftingStationsRow>();
        /// <summary>CraftingStationRecipeMappings.txt (GameTableManager.CraftingStationRecipeMappings).</summary>
        public static KeyedClientTable<CraftingStationRecipeMappingsRow> CraftingStationRecipeMappings => Get<CraftingStationRecipeMappingsRow>();
        /// <summary>PropRecipeComponentMaps.txt (GameTableManager.PropRecipeComponentMaps).</summary>
        public static KeyedClientTable<PropRecipeComponentMapsRow> PropRecipeComponentMaps => Get<PropRecipeComponentMapsRow>();
        /// <summary>InventoryDefinition.txt (GameTableManager.InventoryDefinitions).</summary>
        public static KeyedClientTable<InventoryDefinitionRow> InventoryDefinitions => Get<InventoryDefinitionRow>();
        /// <summary>BlackListEntries.txt (GameTableManager.BlackList): no id column, keyed by row (1 = the first).</summary>
        public static KeyedClientTable<BlackListEntriesRow> BlackList => Get<BlackListEntriesRow>();

        /// <summary>
        /// GameTableManager's table of each facade table (the same file): while it is null, the facade's is too (see the
        /// class summary). Every facade table has its entry (GameTablesTests checks it).
        /// </summary>
        private static readonly Dictionary<Type, Func<object>> oldTables = new()
        {
            [typeof(PropDefsRow)] = () => GameTableManager.Instance.PropDefs,
            [typeof(RecipesRow)] = () => GameTableManager.Instance.Recipes,
            [typeof(RecipeComponentsRow)] = () => GameTableManager.Instance.RecipeComponents,
            [typeof(RecipeRecipeComponentMapsRow)] = () => GameTableManager.Instance.RecipeRecipeComponentMaps,
            [typeof(CraftingStationsRow)] = () => GameTableManager.Instance.CraftingStations,
            [typeof(CraftingStationRecipeMappingsRow)] = () => GameTableManager.Instance.CraftingStationRecipeMappings,
            [typeof(PropRecipeComponentMapsRow)] = () => GameTableManager.Instance.PropRecipeComponentMaps,
            [typeof(InventoryDefinitionRow)] = () => GameTableManager.Instance.InventoryDefinitions,
            [typeof(BlackListEntriesRow)] = () => GameTableManager.Instance.BlackList,
        };

        /// <summary>
        /// A recipe's components in order (the old GameTableManager.ComponentsOf, the same rule): rows of
        /// RecipeComponents.txt naming the recipe, plus those it lists in RecipeRecipeComponentMaps.txt (e.g. every Lumen
        /// Station price); a component listed both ways once; by sort order, then component id.
        /// </summary>
        public static IEnumerable<RecipeComponentsRow> ComponentsOf(uint recipeId)
        {
            ILookup<uint, RecipeComponentsRow> lookup;
            lock (sync)
            {
                if (componentsByRecipe == null)
                {
                    Dictionary<uint, RecipeComponentsRow> byId = RecipeComponents.Entries.ToDictionary(c => c.Id);
                    var all = RecipeComponents.Entries.Where(c => c.RecipeId != 0).Select(c => (c.RecipeId, c.SortOrder, c.Id, Component: c))
                        .Concat(RecipeRecipeComponentMaps.Entries.Where(m => byId.ContainsKey(m.RecipeComponentId))
                            .Select(m => (m.RecipeId, m.SortOrder, m.RecipeComponentId, Component: byId[m.RecipeComponentId])));
                    componentsByRecipe = all.GroupBy(c => (c.RecipeId, c.Item3)).Select(g => g.First())
                        .OrderBy(c => c.SortOrder).ThenBy(c => c.Item3).ToLookup(c => c.RecipeId, c => c.Component);
                }
                lookup = componentsByRecipe;
            }
            return lookup[recipeId];
        }

        /// <summary>The game data folder (the setting GameTableManager reads).</summary>
        public static string Folder => Microsoft.Extensions.Configuration.ConfigurationBinder.GetValue(
            LandmarkEmulator.Shared.Configuration.SharedConfiguration.Configuration, "GameDataPath", "gameData");

        private static KeyedClientTable<T> Get<T>() where T : class, new()
        {
            lock (sync)
            {
                if (!tables.TryGetValue(typeof(T), out object table))
                {
                    // Null where GameTableManager's table is null (not loaded): nothing is read, nothing kept.
                    if (oldTables.TryGetValue(typeof(T), out Func<object> old) && old() == null)
                        return null;
                    tables[typeof(T)] = table = KeyedClientTable<T>.Load(Folder);
                }
                return (KeyedClientTable<T>)table;
            }
        }

        /// <summary>A test's stand-in for one table (until <see cref="ResetForTests"/>); the component lookup is rebuilt.</summary>
        public static void UseForTests<T>(KeyedClientTable<T> table) where T : class, new()
        {
            lock (sync)
            {
                tables[typeof(T)] = table;
                componentsByRecipe = null;
            }
        }

        /// <summary>The tables read or stood in so far (a copy), for a test that puts them back exactly
        /// (<see cref="RestoreForTests"/>).</summary>
        public static IReadOnlyDictionary<Type, object> SnapshotForTests()
        {
            lock (sync)
                return new Dictionary<Type, object>(tables);
        }

        /// <summary>Puts back the tables of a <see cref="SnapshotForTests"/> (every other one is forgotten); the component
        /// lookup is rebuilt.</summary>
        public static void RestoreForTests(IReadOnlyDictionary<Type, object> snapshot)
        {
            lock (sync)
            {
                tables.Clear();
                foreach (KeyValuePair<Type, object> table in snapshot)
                    tables[table.Key] = table.Value;
                componentsByRecipe = null;
            }
        }

        /// <summary>Forgets every table read or stood in, so the next use reads the files again.</summary>
        public static void ResetForTests()
        {
            lock (sync)
            {
                tables.Clear();
                componentsByRecipe = null;
            }
        }
    }
}
