// StaticTableGoldenTests.L5.cs: lane L5's part of the S0 list (Phase 4 core-unblock; StaticTableGoldenTests.cs explains
// the rows): the Items and production tables that step S6 moves to data/definitions (docs/refactor-plan.md, "S0 / S6
// for the lanes' remaining tables").
namespace LandmarkEmulator.Tests.Definitions
{
    public sealed partial class StaticTableGoldenTests
    {
        private static readonly Row[] L5Rows =
        {
            // Items: sifted bags, storage expansions, item cooldowns, the prospectors' targets, drinks, vein seers, the
            // Parlor's tint groups, vault props.
            R(typeof(ItemUses), "siftedBags", () => ItemUses.SiftedBagsForTests),
            R(typeof(ItemUses), "expansions", () => ItemUses.ExpansionsForTests),
            R(typeof(Consumables), "cooldowns", () => Consumables.CooldownsForTests),
            R(typeof(Consumables), "ores", () => Consumables.OresForTests),
            R(typeof(Consumables), "gems", () => Consumables.GemsForTests),
            R(typeof(Consumables), "Drinks", () => Consumables.DrinksForTests),
            R(typeof(Consumables), "veinSeers", () => Consumables.VeinSeersForTests),
            R(typeof(Unlockers), "tintGroupItem", () => Unlockers.TintGroupItemForTests),
            R(typeof(Unlockers), "tintGroupTints", () => Unlockers.TintGroupTintsForTests),
            R(typeof(Vaults), "vaultProps", () => Vaults.VaultPropsForTests),
            // Production: UI stations, station prop overrides, the gathering tools, the trees and plants per biome.
            R(typeof(Crafting), "UiStations", () => Crafting.UiStationsForTests),
            R(typeof(CraftingStations), "propOverrides", () => CraftingStations.PropOverridesForTests),
            R(typeof(Gathering), "CharmedTools", () => Gathering.CharmedToolsForTests),
            R(typeof(Gathering), "SpeedBurstTools", () => Gathering.SpeedBurstToolsForTests),
            R(typeof(Gathering), "treeKinds", () => Gathering.TreeKindsForTests),
            R(typeof(Gathering), "fallbackTrees.Models", () => Gathering.FallbackTreeModelsForTests),
            R(typeof(Gathering), "plantKinds", () => Gathering.PlantKindsForTests),
            R(typeof(Gathering), "fallbackPlants", () => Gathering.FallbackPlantsForTests),
        };
    }
}
