// ModelRoundTripTests.L13.cs: lane L13's lists for ModelRoundTripTests (Phase 5, Command 0x1E; only lane L13 adds or
// changes this file, tools/refactor/lane_check.py): its lenient models and its models whose default instance needs
// fields set. The class summary of ModelRoundTripTests.cs says what each list means.
namespace LandmarkEmulator.Tests.Packets
{
    public partial class ModelRoundTripTests
    {
        /// <summary>L13's lenient models: their Read flags a short body (docs/packets/recipe.md "Strict or lenient").</summary>
        private static readonly string[] L13Lenient =
        {
            "CommandAddFriendRequest", "CommandRemoveFriendRequest", "CommandConfirmFriendResponse", "CommandRandomRequest",
            "CommandBuilderMode", "CommandRequestPlayerPositions", "CommandTeleportToLocation", "CommandTeleportToLocationEx",
            "CommandTeleportManagedToLocation",
            // The admin subs (never throwing: the admin gate runs after the read, Game/Operations/AdminCommands.Run).
            "CommandGotoRequest", "CommandGotoWapointRequest", "CommandVerifyAdminTargetRequest", "CommandRunSpeed", "CommandGameTime",
            "CommandClientTimeRequest", "CommandSpawnProp", "CommandSpawnVehicle", "CommandSetModel", "CommandAddAmmo", "CommandWeaponSet",
            "CommandPlacedEffect", "CommandForceAddFriendRequest", "CommandForceRemoveFriendRequest", "CommandProfileBase",
            "CommandAddItem", "CommandDeleteItem", "CommandDeleteItemById", "CommandGetItemList", "CommandGetItemInfo", "CommandRandomItem",
            "CommandVaultItemById", "CommandCollectionItemById", "CommandVaultCollectionItemById", "CommandOverflowItemById",
            "CommandBuybackItemById", "CommandGriefBase", "CommandDebugPathQueryRequest",
        };
    }
}
