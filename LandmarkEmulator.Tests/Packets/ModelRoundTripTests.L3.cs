// ModelRoundTripTests.L3.cs: lane L3's lists for ModelRoundTripTests (Phase 4 core step 2; only lane L3 adds or
// changes this file, tools/refactor/lane_check.py): its lenient models and its models whose default instance needs
// fields set. The class summary of ModelRoundTripTests.cs says what each list means.
namespace LandmarkEmulator.Tests.Packets
{
    public partial class ModelRoundTripTests
    {
        /// <summary>L3's lenient models: their Read flags a short body (docs/packets/recipe.md "Strict or lenient").</summary>
        private static readonly string[] L3Lenient =
        {
            "ChestInventoryListRequest", "LootPinataPickupLoot", "LootPinataRequestClaimOwnerlessLoot", "PropAccess",
            "PropDelete", "PropDuplicate", "PropEditPropTextRequest", "PropEditSettingsRequest",
            "PropNpcDialogResponse", "PropPickUp", "PropProcessorStateNotification", "PropSave", "PropSetPropEnable",
            "PlayerUpdateSetEnabledFromClient", "PropSetPropName", "PropSetTintRequest", "PropUpdatePropTextRequest",
            "UpdatePropInteractionStateRequest",
        };
    }
}
