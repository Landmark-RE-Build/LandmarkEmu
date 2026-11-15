// Props.Cost.cs: part of the partial class Props (main file: Props.cs).
//
// What placing a prop costs and paying it: the prop recipe's materials, or a prop item from the bag, and the server's
// free-build setting.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>
        /// Uses up the bag item a placement started from: that very stack (<see cref="PlacedProp.PaidByItemGuid"/>, the item
        /// the player activated) when it is still there, else any one of its kind. Taking "any one" by definition first
        /// could take a different stack of the same item: with a picked-up chest that still holds items (its own single
        /// item, Chests.Move) and an empty one of the same kind in the bag, placing the empty one could delete the full
        /// one, whose contents then stayed keyed to a guid nothing held any more (lost), while the empty one stayed.
        /// </summary>
        private static bool TakePlacementItem(Player owner, PlacedProp prop)
        {
            if (prop.PaidByItemGuid != 0 && owner.Inventory.Get(prop.PaidByItemGuid) is { } item
                && item.ItemDefinitionId == prop.PaidByItem)
                return owner.TakeFromStack(item.Id, 1) != null;
            return owner.TakeItem(prop.PaidByItem, 1);
        }

        private static bool FreeBuild => WorldConfig.Current.FreeBuild;

        /// <summary>
        /// What placing a prop costs: the materials of its prop recipe (PropDefs PROP_RECIPE_ID →
        /// PropRecipeComponentMaps → RecipeComponents, as the palette shows), or else one item that places it.
        /// </summary>
        public static List<(uint Item, uint Count)> RecipeCostOf(uint propId) => RecipeCost(propId);

        private static List<(uint Item, uint Count)> RecipeCost(uint propId)
        {
            uint recipe = GameTables.PropDefs.GetEntry(propId)?.PropRecipeId ?? 0;
            if (recipe == 0)
                return null;
            var cost = new List<(uint, uint)>();
            foreach (var map in GameTables.PropRecipeComponentMaps.Entries.Where(m => m.PropRecipeId == recipe))
            {
                var component = GameTables.RecipeComponents.GetEntry(map.RecipeComponentId);
                if (component != null && component.ComponentType == 1)
                    cost.Add((component.ComponentId, component.ComponentCount));
            }
            return cost;
        }

        /// <summary>
        /// Can the player pay for a prop: its recipe's components (PropDefs PROP_RECIPE_ID), or, for props without a recipe,
        /// a prop item of that kind in the bag?
        /// </summary>
        /// <summary>Dev: a prop's placement cost and whether the player can pay it.</summary>
        public static string DescribeCost(Player owner, uint propId)
        {
            List<(uint Item, uint Count)> cost = RecipeCost(propId);
            string parts = cost == null ? "no recipe (needs a prop item)"
                : string.Join(", ", cost.Select(c => $"{c.Count} x item {c.Item} (have {owner.Inventory.CountOf(c.Item)})"));
            uint recipe = GameTables.PropDefs.GetEntry(propId)?.PropRecipeId ?? 0;
            var maps = GameTables.PropRecipeComponentMaps.Entries.Where(m => m.PropRecipeId == recipe).ToList();
            parts += $" [recipe {recipe}, maps {string.Join(",", maps.Select(m => m.RecipeComponentId))}, component types "
                + string.Join(",", maps.Select(m => GameTables.RecipeComponents.GetEntry(m.RecipeComponentId)?.ComponentType.ToString() ?? "missing")) + "]";
            return $"prop {propId}: {parts}; can afford {CanAfford(owner, propId)}, knows {RecipeBook.KnowsProp(owner, propId)}";
        }

        private static bool CanAfford(Player owner, uint propId)
        {
            List<(uint Item, uint Count)> cost = RecipeCost(propId);
            return cost != null
                ? cost.All(c => owner.Inventory.CountOf(c.Item) >= c.Count)
                : PlacementItem(owner, propId) != 0;
        }

        /// <summary>
        /// Takes the prop's cost from the player (recipe components, or one prop item). False when they can't afford it.
        /// </summary>
        private static bool Pay(Player owner, uint propId)
        {
            if (!CanAfford(owner, propId))
                return false;
            List<(uint Item, uint Count)> cost = RecipeCost(propId);
            if (cost == null)
                return owner.TakeItem(PlacementItem(owner, propId), 1);
            foreach ((uint item, uint count) in cost)
                owner.TakeItem(item, count);
            return true;
        }

        /// <summary>An item definition the player holds that places this prop (0 if none).</summary>
        private static uint PlacementItem(Player owner, uint propId)
            => Inventory.ItemDefinitionManager.ItemsForProp(propId)
                .FirstOrDefault(d => owner.Inventory.CountOf(d.Id) > 0)?.Id ?? 0;
    }
}
