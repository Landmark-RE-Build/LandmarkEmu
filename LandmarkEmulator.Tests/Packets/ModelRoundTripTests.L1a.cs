// ModelRoundTripTests.L1a.cs: lane L1a's lists for ModelRoundTripTests (Phase 4 core step 2; only lane L1a adds or
// changes this file, tools/refactor/lane_check.py): its lenient models and its models whose default instance needs
// fields set. The class summary of ModelRoundTripTests.cs says what each list means.
namespace LandmarkEmulator.Tests.Packets
{
    public partial class ModelRoundTripTests
    {
        /// <summary>L1a's lenient models: their Read flags a short body (docs/packets/recipe.md "Strict or lenient").</summary>
        private static readonly string[] L1aLenient =
        {
            "GroupJoinRequest", "GroupAcceptTeleport", "GroupGetGroupInfoRequest", "GroupJoinLookingForMoreRequest",
            "GroupKick", "GroupSetGroupDescriptionRequest", "GroupSetGroupFlagsRequest", "GroupSetGroupOwnerRequest",
        };
    }
}
