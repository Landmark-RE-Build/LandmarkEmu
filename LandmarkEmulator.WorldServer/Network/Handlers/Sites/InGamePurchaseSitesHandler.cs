// InGamePurchaseSitesHandler.cs: the InGamePurchase 0x45 handlers of the Sites module (rewrite Phase 5 wave D1, lane L2;
// the family's fallback in Economy/InGamePurchaseHandler.cs routed these two subs by hand before).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// The InGamePurchaseBase 0x45 subs the zone answers for build sites: site screenshots (ModifyScreenshots 0x4A) and
    /// upkeep (PointOfNeedRequest 0x47 type 1). The family's class with its fallback is
    /// <see cref="InGamePurchaseHandler"/> (the Economy lane's); the dispatcher binds these by their models.
    /// </summary>
    public static class InGamePurchaseSitesHandler
    {
        /// <summary>
        /// PointOfNeedRequest (sub 0x47): type 1 is build site upkeep {u32 1, u8 flag, u32 days, u64, u64}, answered by
        /// the zone; every other request goes to the shared commerce back end as the client sent it.
        /// </summary>
        [ZoneMessageHandler]
        public static void PointOfNeedRequest(WorldSession session, InGamePurchasePointOfNeedRequest request)
        {
            if (request.IsUpkeep)
                Game.Sites.Claims.PayUpkeep(session.Player, request.Days);
            else
                Game.WorldChannel.WorldChannelServices.Commerce.InGamePurchaseRequest(session.Player, new SubMessage
                {
                    Family = ZoneBase.InGamePurchase,
                    Sub = InGamePurchaseSub.IdPointOfNeedRequest,
                    WireSub = InGamePurchaseSub.IdPointOfNeedRequest,
                    Body = request.Source,
                });
        }

        /// <summary>ModifyScreenshots (sub 0x4A, sent on Zone): the site's screenshots, answered by the zone.</summary>
        [ZoneMessageHandler]
        public static void ModifyScreenshots(WorldSession session, InGamePurchaseModifyScreenshots request)
            => Game.Sites.SiteScreenshots.Modify(session.Player, request);
    }
}
