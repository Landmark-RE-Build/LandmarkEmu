namespace LandmarkEmulator.WorldServer.Game.Items
{
    /// <summary>
    /// Salvaging at a salvaging station (CraftingStations 41 "SalvagingStation", the Magical Monument): recipes whose
    /// components are "any item of a kind" — e.g. recipe 993, any equipment → 276 Lumens. RecipeBase subs (u32):
    /// <list type="bullet">
    /// <item>0x19 SalvagingAddItemRequest {u32 recipe, u32 slot, u64 item} (Lua SalvagingStationAddItem → FUN_142e9e620)
    /// → 0x1A SalvagingAddItemResponse {bool ok, u32 recipe, u32 slot, u64 item} (reader FUN_142e91a90); the client only
    /// fills the slot when the server agrees.</item>
    /// <item>0x18 SalvagingStartRequest {u32 recipe, u32 n × {u64 item, string, string, u32 icon, u32}} (the Salvage
    /// button, FUN_142e9f810) → the usual StartResponse (2), then CompleteResponse (5) after the casting time.</item>
    /// </list>
    /// Component types (RecipeComponents COMPONENT_TYPE, client check FUN_142e9d0e0): 1 item, 2 currency, 4 an item
    /// with that item category, 5 an item with a category in that crafting category group
    /// (CraftingCategoryGroupMapDefinitions.txt), 6/7 accepted by the client as is (7 = keywords; the server asks for a
    /// single, unstackable item).
    /// </summary>
    public static partial class Salvaging
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public const uint SalvageStation = 41;

        private static Dictionary<uint, HashSet<uint>> categoryGroups;

        /// <summary>
        /// A row of the client's CraftingCategoryGroupMapDefinitions.txt as the server reads it (step S10 of the rework:
        /// the typed client-table reader, columns by header name). Nullable, so that a row with a missing or unreadable
        /// cell is told apart and skipped, as the hand-written reader before it skipped one.
        /// </summary>
        [ClientTable("CraftingCategoryGroupMapDefinitions.txt", Lenient = true)]
        private sealed class GroupMapRow
        {
            public uint? ItemCategoryId { get; set; }
            public uint? CraftingCategoryGroupId { get; set; }
        }

        /// <summary>Crafting category group → item categories.</summary>
        private static Dictionary<uint, HashSet<uint>> CategoryGroups
        {
            get
            {
                if (categoryGroups != null)
                    return categoryGroups;
                var groups = new Dictionary<uint, HashSet<uint>>();
                try
                {
                    string gameData = SharedConfiguration.Configuration.GetValue("GameDataPath", "gameData");
                    foreach (GroupMapRow row in ClientTable<GroupMapRow>.Load(gameData).Rows)
                        if (row is { ItemCategoryId: uint category, CraftingCategoryGroupId: uint group })
                        {
                            if (!groups.TryGetValue(group, out var set))
                                groups[group] = set = new HashSet<uint>();
                            set.Add(category);
                        }
                }
                catch (Exception e)
                {
                    log.Warn($"Could not read CraftingCategoryGroupMapDefinitions.txt: {e.Message}");
                }
                return categoryGroups = groups;
            }
        }

        /// <summary>The recipe's item slots in the order the client numbers them.</summary>
        private static List<RecipeComponentsRow> Slots(uint recipeId)
            => GameTables.ComponentsOf(recipeId).ToList();

        /// <summary>Is the recipe made at the salvaging station the player has open?</summary>
        private static bool AtStation(Player session, uint recipeId)
            => Crafting.OpenStation(session) == SalvageStation && GameTables.CraftingStationRecipeMappings.Entries
                .Any(m => m.CraftingStationId == SalvageStation && m.RecipeId == recipeId);

        /// <summary>Does this bag item fit a component (the client's rules, FUN_142e9d0e0)?</summary>
        private static bool Fits(RecipeComponentsRow component, CharacterItemModel item)
        {
            var definition = Inventory.ItemDefinitionManager.Get(item.ItemDefinitionId);
            if (definition == null)
                return false;
            return component.ComponentType switch
            {
                1 => item.ItemDefinitionId == component.ComponentId,
                4 => definition.Categories.Contains(component.ComponentId),
                5 => CategoryGroups.TryGetValue(component.ComponentId, out var group) && definition.Categories.Any(group.Contains),
                6 or 7 => definition.MaxStack <= 1,
                _ => false
            };
        }

        /// <summary>
        /// A bag item that may go into a salvage slot. Not a picked-up chest that still holds items: the keyword slots
        /// (type 6 / 7) take any unstackable item, and salvaging such a chest deleted it while its contents stayed keyed to
        /// its guid (lost).
        /// </summary>
        private static CharacterItemModel BagItem(Player session, ulong guid)
            => session.Inventory.Get(guid) is { Container: Inventory.Inventory.BagContainer } item && !Chests.HasItems(item.Id) ? item : null;

        /// <summary>
        /// SalvagingAddItemRequest (<see cref="RecipeSalvagingAddItemRequest"/>): may the bag item <paramref name="guid"/> go
        /// into salvage slot <paramref name="slot"/> of the recipe? Answered with <see cref="RecipeSalvagingAddItemResponse"/>.
        /// A failure on the way (the game tables) is logged, as the request's read failures were before.
        /// </summary>
        public static void AddItem(Player player, uint recipeId, uint slot, ulong guid)
        {
            try
            {
                List<RecipeComponentsRow> slots = Slots(recipeId);
                CharacterItemModel item = BagItem(player, guid);
                bool ok = AtStation(player, recipeId) && slot < slots.Count && item != null && Fits(slots[(int)slot], item);
                player.Send(new RecipeSalvagingAddItemResponse { Ok = ok, RecipeId = recipeId, Slot = slot, Guid = guid });
            }
            catch (Exception e)
            {
                log.Debug($"Unreadable salvage request 0x{RecipeSub.SalvagingAddItemRequest:X2} from {player.CharacterName}: {e.Message}");
            }
        }

        /// <summary>
        /// SalvagingStartRequest (<see cref="RecipeSalvagingStartRequest"/>, at most 16 slots): salvages the items in the
        /// slots, or says why not (StartResponse). A failure on the way is logged, as the request's read failures were before.
        /// </summary>
        public static void Start(Player player, uint recipeId, IReadOnlyList<ulong> guids)
        {
            try
            {
                string error = TryStart(player, recipeId, guids.ToList());
                if (error != null)
                    log.Info($"{player.CharacterName} could not salvage with recipe {recipeId}: {error}");
                Crafting.SendStartResponse(player, error);
            }
            catch (Exception e)
            {
                log.Debug($"Unreadable salvage request 0x{RecipeSub.SalvagingStartRequest:X2} from {player.CharacterName}: {e.Message}");
            }
        }

        private static string TryStart(Player session, uint recipeId, List<ulong> guids)
        {
            RecipesRow recipe = GameTables.Recipes.GetEntry(recipeId);
            if (recipe == null || !AtStation(session, recipeId))
                return "That can't be salvaged here.";
            if (!recipe.DefaultLearned && !session.LearnedRecipes.Contains(recipeId))
                return "You don't know that recipe.";
            List<RecipeComponentsRow> slots = Slots(recipeId);
            if (guids.Count != slots.Count || guids.Distinct().Count() != guids.Count)
                return "Fill every slot.";
            for (int i = 0; i < slots.Count; i++)
            {
                CharacterItemModel item = BagItem(session, guids[i]);
                if (item == null || !Fits(slots[i], item) || item.Count < Math.Max(1u, slots[i].ComponentCount))
                    return "An item doesn't fit its slot.";
            }
            if (!Crafting.Idle(session))
                return "You are already crafting.";
            for (int i = 0; i < slots.Count; i++)
                session.TakeFromStack(guids[i], Math.Max(1u, slots[i].ComponentCount));
            Crafting.Queue(session, recipe, 1);
            log.Info($"{session.CharacterName} salvaged {slots.Count} item(s) with recipe {recipeId}.");
            return null;
        }
    }
}
