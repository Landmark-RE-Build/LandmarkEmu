// InGamePurchaseBase 0x45 sub 0x2F (C→S): a Player Studio submission or a build site published to the gallery (rewrite
// Phase 4 lane L8; Game/Economy/Commerce.Products.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceProductCreate, 0x45 sub 0x2F (the same number in 0.589), C→S [P]: the Player Studio submission window
    /// (item type 2, a design) and Build Site Management's Publish to Gallery (Lua Claims.ListClaimOnGallery,
    /// FUN_143533be0: item type 3, the claim, with the free-listing byte set). The body and its lenient read are
    /// <see cref="InGamePurchaseProductCreateBody"/>'s. Checked by the zone (Game/Economy/Commerce.CheckProduct), stored
    /// in-process or by the commerce service; answered with <see cref="InGamePurchaseProductCreateResponse"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.ProductCreate, Direction.ToServer)]
    public sealed class InGamePurchaseProductCreate : InGamePurchaseProductCreateBody
    {
    }
}
