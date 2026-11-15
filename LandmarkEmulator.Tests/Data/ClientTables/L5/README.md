# Lane L5's client-table fixtures

Synthetic tables (made-up values in the client's header shapes, never a copy of a client file) for
`Rules/ClientTableReaderRuleTests`, which copies each into its game data folder and checks that the reader a system had
before step S10 and its `ClientTable<T>` reader give the same rows. Each file mixes the cases a reader can differ on:
comment and blank lines, a short row, an unreadable or empty cell, a repeated id, padded and exponent numbers.

- `DurabilitySet.txt`: Items/Durability.cs.
- `CraftingCategoryGroupMapDefinitions.txt`: Items/Salvaging.cs.
- `RefItemQuality.txt`: Inventory/Inventory.cs (the cost multipliers).
- `CharacterCreateOptions.txt`, `CharCreateOptionEqualities.txt`: Items/Unlockers.cs.
- `Recipes.txt`, `RecipeComponents.txt`, `RecipeRecipeComponentMaps.txt`, `CraftingStationRecipeMappings.txt`:
  Production/CraftingStations.cs, Crafting.cs, RecipeBook.cs and Items/Salvaging.cs, which read them through the shared
  `GameTables` facade; the test compares with GameTableManager's typed tables (valid rows only: a repeated id in every
  table, a recipe at two stations, mappings to a missing and to an unknown recipe, a component listed directly and through
  the map, one item in two component rows, a map to a missing component).
