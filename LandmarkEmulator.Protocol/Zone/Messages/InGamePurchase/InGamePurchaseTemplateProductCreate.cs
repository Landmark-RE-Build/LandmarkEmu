// InGamePurchaseBase 0x45 sub 0x30 (C→S): 0.695's CommerceTemplateProductCreate (rewrite Phase 4 lane L8; the server took
// it as a ProductCreate, Game/Economy/Commerce.FromWire, before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceTemplateProductCreate, 0x45 sub 0x30 (0.695 only: it inserted this sub and moved every sub from 0x30 up by
    /// one; packets-695.md §12, coverage-695.md §0x45 "new"), C→S [P]. Its body starts with the ProductCreate body
    /// (<see cref="InGamePurchaseProductCreateBody"/>), which is all the server reads: 0x30's own fields after it are part
    /// of the <see cref="InGamePurchaseProductCreateBody.Tail"/> [?: not decoded]. Handled exactly as
    /// <see cref="InGamePurchaseProductCreate"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.TemplateProductCreate, Direction.ToServer)]
    public sealed class InGamePurchaseTemplateProductCreate : InGamePurchaseProductCreateBody
    {
    }
}
