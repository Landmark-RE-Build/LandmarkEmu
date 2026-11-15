// Defs.L5.cs: part of the static partial class Defs (main file: Defs.cs). The definition kinds the Items and production
// lane (L5) moves from hard-coded tables to data/definitions in step S6 (item uses, cosmetics, Barren recipes, ...),
// one Defs.X member per kind, read from the definition store as the main file's are (docs/refactor-plan.md, "Static
// data"). Owned by L5 (pre-Phase-4 fixups).

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class Defs
    {
        /// <summary>The twelve "Recipe: Barren ..." items and the prop each teaches (BarrenRecipes.cs).</summary>
        public static DefinitionSet<BarrenRecipe> BarrenRecipes => DefinitionStore.Current<BarrenRecipe>();

        /// <summary>The design items whose client template has another name (ItemUses.cs).</summary>
        public static DefinitionSet<DesignAlias> DesignAliases => DefinitionStore.Current<DesignAlias>();

        /// <summary>The bags of sifted material and the top tier inside (ItemUses.cs).</summary>
        public static DefinitionSet<SiftedBag> SiftedBags => DefinitionStore.Current<SiftedBag>();

        /// <summary>The Parlor's tint groups, their tints and the item that unlocks each (Unlockers.cs).</summary>
        public static DefinitionSet<TintGroupUnlock> TintGroupUnlocks => DefinitionStore.Current<TintGroupUnlock>();

        /// <summary>The props that open the vault window (Vaults.cs).</summary>
        public static DefinitionSet<VaultProp> VaultProps => DefinitionStore.Current<VaultProp>();

        /// <summary>The crafting stations the client opens from its own UI (Crafting.cs).</summary>
        public static DefinitionSet<UiCraftingStation> UiCraftingStations => DefinitionStore.Current<UiCraftingStation>();

        /// <summary>The props whose crafting station is not the one their name gives (CraftingStations.cs).</summary>
        public static DefinitionSet<StationPropOverride> StationPropOverrides => DefinitionStore.Current<StationPropOverride>();

        /// <summary>The item abilities with a cooldown (Consumables.cs).</summary>
        public static DefinitionSet<ItemCooldown> ItemCooldowns => DefinitionStore.Current<ItemCooldown>();

        /// <summary>The gathering tools with an extra effect: Charmed, speed burst (Gathering.cs).</summary>
        public static DefinitionSet<GatheringTool> GatheringTools => DefinitionStore.Current<GatheringTool>();

        /// <summary>The storage expansion items and the sizes they raise (ItemUses.cs).</summary>
        public static DefinitionSet<StorageExpansion> StorageExpansions => DefinitionStore.Current<StorageExpansion>();

        /// <summary>The raw resources the Ore Prospector and the Ground Sounder look for (Consumables.cs).</summary>
        public static DefinitionSet<ProspectorFind> ProspectorFinds => DefinitionStore.Current<ProspectorFind>();

        /// <summary>The item abilities that are drunk (Consumables.cs).</summary>
        public static DefinitionSet<DrinkAbility> DrinkAbilities => DefinitionStore.Current<DrinkAbility>();

        /// <summary>The tools that show the vein overlay while held (Consumables.cs).</summary>
        public static DefinitionSet<VeinSeer> VeinSeers => DefinitionStore.Current<VeinSeer>();

        /// <summary>The trees of the old tree lists per biome (Gathering.cs).</summary>
        public static DefinitionSet<BiomeTrees> BiomeTrees => DefinitionStore.Current<BiomeTrees>();

        /// <summary>The harvestable plants and the biomes they grow in (Gathering.cs).</summary>
        public static DefinitionSet<BiomePlant> BiomePlants => DefinitionStore.Current<BiomePlant>();
    }
}
