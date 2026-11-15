// ModelRoundTripTests.L8.cs: lane L8's lists for ModelRoundTripTests (Phase 4 core step 2; only lane L8 adds or
// changes this file, tools/refactor/lane_check.py): its lenient models and its models whose default instance needs
// fields set. The class summary of ModelRoundTripTests.cs says what each list means.
namespace LandmarkEmulator.Tests.Packets
{
    public partial class ModelRoundTripTests
    {
        /// <summary>L8's lenient models: their Read flags a short body (docs/packets/recipe.md "Strict or lenient").</summary>
        private static readonly string[] L8Lenient =
        {
            "AddClientPortraitCrc", "ClaimsSubmitContestEntry", "ClaimVendorListItemRequest", "ClaimVendorPurchaseItemRequest",
            "ClaimVendorSetPriceRequest", "ClaimVendorStopObserving", "ClientInGamePurchase", "FotomatGeneratePortraitRequest",
            "FotomatPortraitDataRequest",
            "InGamePurchaseAreSubTemplatesValidRequest", "InGamePurchaseCommerceSearch", "InGamePurchaseFollowCreator",
            "InGamePurchaseProductCreate", "InGamePurchaseProductRemove", "InGamePurchaseProductUpdate",
            "InGamePurchaseSubmitProductReview", "InGamePurchaseTemplateProductCreate", "InGamePurchaseUnFollowCreator",
            "RatingCanVoteRequest",
        };
    }
}
