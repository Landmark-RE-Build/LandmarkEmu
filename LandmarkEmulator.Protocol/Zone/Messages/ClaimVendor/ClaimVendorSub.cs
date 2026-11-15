// The sub-opcodes of the ClaimVendor family 0x112 (rewrite Phase 4 lane L8, the per-family recipe in
// docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of ClaimVendorBase 0x112 (u32 sub, both directions; client dispatcher 0.589 FUN_1432cd470). Written
    /// by hand, next to the family's messages: the client's packet-id tables do not list this family, so
    /// tools/refactor/zone_subs.py generates no <c>Zone/Subs/ClaimVendorSub.cs</c>. The client's classes are
    /// ClaimVendorUpdateInventory, ClaimVendorSetPriceRequest / Response, ClaimVendorListItemRequest / Response,
    /// ClaimVendorStopObserving and ClaimVendorPurchaseItemRequest / Response (the numbers the server has always used).
    /// </summary>
    public static class ClaimVendorSub
    {
        public const uint UpdateInventory = 0x1;
        public const uint SetPriceRequest = 0x2;
        public const uint SetPriceResponse = 0x3;
        public const uint ListItemRequest = 0x4;
        public const uint ListItemResponse = 0x5;
        public const uint StopObserving = 0x6;
        public const uint PurchaseItemRequest = 0x7;
        public const uint PurchaseItemResponse = 0x8;
    }
}
