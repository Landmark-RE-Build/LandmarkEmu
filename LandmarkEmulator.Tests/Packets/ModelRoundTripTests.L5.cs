// ModelRoundTripTests.L5.cs: lane L5's lists for ModelRoundTripTests (Phase 4 core step 2; only lane L5 adds or
// changes this file, tools/refactor/lane_check.py): its lenient models and its models whose default instance needs
// fields set. The class summary of ModelRoundTripTests.cs says what each list means.
namespace LandmarkEmulator.Tests.Packets
{
    public partial class ModelRoundTripTests
    {
        /// <summary>L5's lenient models: their Read flags a short body (docs/packets/recipe.md "Strict or lenient").</summary>
        private static readonly string[] L5Lenient =
        {
            "ActionManagerDefaultSlot", "ActionManagerRequestClearSlot", "ActionManagerRequestSetSlot",
            "InventoryActivateItem", "InventoryEquipByGuid", "InventoryEquippedRemove",
            "InventoryItemDefinitionTooltipRequest", "InventoryRearrangeItemSlots", "InventoryRequestDeleteItem",
            "InventoryToggleAutoResupply",
        };

        /// <summary>L5's models whose default instance cannot be written (a string defaults to null).</summary>
        private static readonly string[] L5NeedFields = { "DesignData" };
    }
}
