namespace LandmarkEmulator.WorldServer.Game.Production
{
    /// <summary>
    /// Crafting stations: which props are stations, and opening their crafting window. The prop → station link is
    /// server data the client doesn't have; it is rebuilt from the client tables: a prop whose name is a station's
    /// name, else the station kind in its model name (sifter, forge).
    /// </summary>
    public static partial class CraftingStations
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private static Dictionary<uint, uint> stationByProp = new();

        /// <summary>Model name keyword → station, for stations no prop is named after.</summary>
        private static readonly (string Keyword, uint Station)[] modelKeywords =
        {
            ("CraftingStation_Sifter", 28),
            ("CraftingStations_Sifters", 28),
            ("CraftingStation_Forge", 48),
            ("CraftingStations_Forges", 48),
            ("CraftingStation_Workshop", 30),
            ("CraftingStation_Salvager", 41)
        };

        /// <summary>
        /// Props whose name points at the wrong station: the Lumen Station (item 3265) places prop 2565, named "Magical
        /// Monument" like the salvager, but its own description is "ether shard shop" = station 55 (Lumen shop). The kind
        /// <c>station-prop-overrides</c> (<see cref="Defs.StationPropOverrides"/>,
        /// data/definitions/production/station-prop-overrides.json; until step S6 of the rework it was a table here), read
        /// once per definition snapshot.
        /// </summary>
        private static Dictionary<uint, uint> propOverrides => DefinitionStore.Derived("L5.CraftingStations.propOverrides",
            () => Defs.StationPropOverrides.InOrder.ToDictionary(o => o.PropId, o => o.StationId));

        /// <summary>
        /// Maps prop definitions to crafting stations: by name (PropDefs NAME_STRING_ID = CraftingStations NAME), otherwise by
        /// a keyword in the prop's model name (Sifter, Forge, ...). Called once when the prop list is loaded.
        /// </summary>
        public static void Build(IReadOnlyDictionary<uint, string> propModelNames)
        {
            Dictionary<uint, uint> stationByName = GameTables.CraftingStations.Entries
                .GroupBy(s => s.NameId).ToDictionary(g => g.Key, g => g.First().Id);
            var map = new Dictionary<uint, uint>();
            foreach (PropDefsRow prop in GameTables.PropDefs.Entries)
            {
                if (stationByName.TryGetValue(prop.NameStringId, out uint station))
                    map[prop.Id] = station;
                else if (propModelNames.TryGetValue(prop.Id, out string model))
                    foreach ((string keyword, uint keywordStation) in modelKeywords)
                        if (model.Contains(keyword))
                        {
                            map[prop.Id] = keywordStation;
                            break;
                        }
            }
            foreach ((uint prop, uint station) in propOverrides)
                map[prop] = station;
            stationByProp = map;
            log.Info($"{map.Count} props are crafting stations.");
        }

        /// <summary>
        /// Full recipe records for SendSelf (the client's crafting window lists only recipes it has a record for;
        /// it doesn't build them from its own Recipes.txt). Only known recipes that a station can make.
        /// </summary>
        public static List<SendSelfToClient.RecipeData.Recipe> BuildRecipeRecords(
            IEnumerable<uint> knownRecipes, int limit = int.MaxValue)
        {
            var known = new HashSet<uint>(knownRecipes);
            var stationRecipes = GameTables.CraftingStationRecipeMappings.Entries
                .Select(m => m.RecipeId).Where(known.Contains).Distinct().Take(limit);

            var records = new List<SendSelfToClient.RecipeData.Recipe>();
            foreach (uint recipeId in stationRecipes)
            {
                RecipesRow recipe = GameTables.Recipes.GetEntry(recipeId);
                if (recipe == null)
                    continue;
                var output = Inventory.ItemDefinitionManager.Get(recipe.ItemDefinitionId);
                var record = new SendSelfToClient.RecipeData.Recipe
                {
                    RecipeId = recipe.Id,
                    RecipeType = recipe.RecipeType,
                    SortOrder = recipe.SortOrder,
                    Itemid = recipe.ItemDefinitionId,
                    Quantity = recipe.ItemCount,
                    NameId = new Shared.Game.LandmarkText(recipe.OverrideNameId != 0 ? recipe.OverrideNameId : output?.NameId ?? 0),
                    DescriptionId = new Shared.Game.LandmarkText(output?.DescriptionId ?? 0),
                    IconId = output?.ImageSetId ?? 0,
                    // Proven record fields (reader FUN_142c2e640, row builder FUN_14360e950; agent-l43.md §4) [P]: the
                    // catalyst slot, the Replicator goal the "track" button follows, and the queue cap (1 for Lumen
                    // Station unlocks). All were 0 / false until 2026-10-18. The tracker id is sent only when its goal
                    // exists (the Watch button is enabled by a non-zero id and can only show a goal the client holds;
                    // Achievements.WatchableGoal).
                    AllowCatalyst = recipe.AllowCatalyst,
                    TrackerAchievementId = Achievements.WatchableGoal(recipe.TrackerAchievementId),
                    MaxQueue = recipe.MaxQueue,
                    // CASTING_TIME / STACK_SIZE / COOLDOWN_TIME, as live sent them on every record (2026-10-18; were 0): the
                    // refining window's FuelNeeded = queue × casting time and QueueSlots = queue / stack size, and the
                    // CooldownTotal column (FUN_14360e950) [P].
                    CastingTime = recipe.CastingTime,
                    StackSize = recipe.StackSize,
                    CooldownTotal = (uint)recipe.CooldownTime
                };
                // The window adds one row per entry here (FUN_14355de30 loops record +0x58): the output item's
                // categories, which CraftingCategoryGroupMapDefinitions groups into the window's sections.
                if (output != null)
                    record.Categories.AddRange(output.Categories);
                uint index = 0;
                foreach (RecipeComponentsRow component in GameTables.ComponentsOf(recipe.Id))
                {
                    var item = Inventory.ItemDefinitionManager.Get(component.ComponentId);
                    record.Components.Add(new SendSelfToClient.RecipeData.Recipe.RecipeComponent
                    {
                        Index = index++,
                        ComponentType = component.ComponentType,
                        ItemId = component.ComponentId,
                        Quantity = component.ComponentCount,
                        NameId = new Shared.Game.LandmarkText(component.NameId != 0 ? component.NameId : item?.NameId ?? 0),
                        IconId = component.IconId != 0 ? component.IconId : item?.ImageSetId ?? 0,
                        // The row's DESCRIPTION_ID, as live sent it (no client reader).
                        DescriptionId = new Shared.Game.LandmarkText(component.DescriptionId)
                    });
                }
                records.Add(record);
            }
            return records;
        }

        /// <summary>A prop that works as this station (the first found), or 0.</summary>
        public static uint PropForStation(uint station) => stationByProp.FirstOrDefault(p => p.Value == station).Key;

        public static uint StationForProp(uint propId) => stationByProp.TryGetValue(propId, out uint station) ? station : 0;

        /// <summary>
        /// Opens the crafting window for a station (RecipeBase 7 CraftWindowEnableResponse, reader FUN_142e91340:
        /// u32 result (0 = open, 5 = private station), u32 station, u64).
        /// </summary>
        public static void OpenWindow(Player session, uint station, ulong propGuid = 0)
        {
            session.Send(new RecipeCraftWindowEnableResponse { Result = 0, Station = station });
            Crafting.StationOpened(session, station, propGuid);
        }
    }
}
