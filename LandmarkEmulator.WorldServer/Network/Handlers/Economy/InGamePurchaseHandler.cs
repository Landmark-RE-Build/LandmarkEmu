// InGamePurchaseHandler.cs: the InGamePurchase 0x45 handlers (rewrite Phase 4 lane L8, the per-family recipe in
// docs/packets/recipe.md; split out of InteractionHandler in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// InGamePurchaseBase 0x45 (u16 sub): the in-game store, Player Studio and build site upkeep. The family class: the
    /// subs with a model have their handlers here; every other sub goes to <see cref="Other"/>, the old handler's routing.
    /// The commerce requests go to the commerce back end (<see cref="Game.WorldChannel.ICommerceService"/>: in-process, or
    /// the commerce service, which gets the client's bytes as sent); the zone answers the map search and IsTemplateValid
    /// itself (trace/architecture/world-channel-service.md §3.1).
    /// </summary>
    [ZoneFamily(ZoneBase.InGamePurchase)]
    public static class InGamePurchaseHandler
    {
        private static Game.WorldChannel.ICommerceService Commerce => Game.WorldChannel.WorldChannelServices.Commerce;

        /// <summary>WalletInfoRequest (sub 0x0B): the wallet, answered by the zone in both commerce modes.</summary>
        [ZoneMessageHandler]
        public static void WalletInfo(WorldSession session, InGamePurchaseWalletInfoRequest request)
            => Commerce.WalletInfo(session.Player);

        /// <summary>ServerStatusRequest (sub 0x0D): answered by the commerce back end (false when it cannot be reached).</summary>
        [ZoneMessageHandler]
        public static void ServerStatus(WorldSession session, InGamePurchaseServerStatusRequest request)
            => Commerce.ServerStatus(session.Player, request);

        /// <summary>AcccountInfoRequest (sub 0x1A): answered by the commerce back end.</summary>
        [ZoneMessageHandler]
        public static void AccountInfo(WorldSession session, InGamePurchaseAccountInfoRequest request)
            => Commerce.AccountInfo(session.Player, request);

        /// <summary>CommerceProductCreate (sub 0x2F): a Player Studio submission or a gallery listing.</summary>
        [ZoneMessageHandler]
        public static void ProductCreate(WorldSession session, InGamePurchaseProductCreate request)
            => Commerce.ProductCreate(session.Player, request);

        /// <summary>0.695's CommerceTemplateProductCreate (sub 0x30): handled as ProductCreate (the same body first).</summary>
        [ZoneMessageHandler]
        public static void TemplateProductCreate(WorldSession session, InGamePurchaseTemplateProductCreate request)
            => Commerce.ProductCreate(session.Player, request);

        /// <summary>CommerceProductRemove (sub 0x32); a body too short for the product is ignored, as before.</summary>
        [ZoneMessageHandler]
        public static void ProductRemove(WorldSession session, InGamePurchaseProductRemove request)
        {
            if (!request.Truncated)
                Commerce.ProductRemove(session.Player, request);
        }

        /// <summary>CommerceProductUpdate (sub 0x34): texts, price or contest markers.</summary>
        [ZoneMessageHandler]
        public static void ProductUpdate(WorldSession session, InGamePurchaseProductUpdate request)
            => Commerce.ProductUpdate(session.Player, request);

        /// <summary>FollowCreator (sub 0x35); a body too short for the creator id is ignored, as before.</summary>
        [ZoneMessageHandler]
        public static void FollowCreator(WorldSession session, InGamePurchaseFollowCreator request)
        {
            if (!request.Truncated)
                Commerce.FollowCreator(session.Player, request);
        }

        /// <summary>UnFollowCreator (sub 0x36); a body too short for the creator id is ignored, as before.</summary>
        [ZoneMessageHandler]
        public static void UnFollowCreator(WorldSession session, InGamePurchaseUnFollowCreator request)
        {
            if (!request.Truncated)
                Commerce.UnFollowCreator(session.Player, request);
        }

        /// <summary>CommerceRequestAccountStore (sub 0x37): the player's own products and followings.</summary>
        [ZoneMessageHandler]
        public static void RequestAccountStore(WorldSession session, InGamePurchaseRequestAccountStore request)
            => Commerce.AccountStore(session.Player, request);

        /// <summary>CommerceSearch (sub 0x3E): the zone answers (this landscape's sites).</summary>
        [ZoneMessageHandler]
        public static void CommerceSearch(WorldSession session, InGamePurchaseCommerceSearch request)
            => Game.Economy.Commerce.Search(session.Player, request.Query);

        /// <summary>GetProductForReviewRequest (sub 0x40): a product to peer-review.</summary>
        [ZoneMessageHandler]
        public static void GetProductForReview(WorldSession session, InGamePurchaseGetProductForReview request)
            => Commerce.ProductForReview(session.Player, request);

        /// <summary>SubmitProductReview (sub 0x43): a peer-review vote.</summary>
        [ZoneMessageHandler]
        public static void SubmitProductReview(WorldSession session, InGamePurchaseSubmitProductReview request)
            => Commerce.SubmitProductReview(session.Player, request);

        /// <summary>CommerceAreSubTemplatesValidRequest (IsTemplateValid, sub 0x4D): the zone answers (the player's own designs).</summary>
        [ZoneMessageHandler]
        public static void AreSubTemplatesValid(WorldSession session, InGamePurchaseAreSubTemplatesValidRequest request)
            => Game.Economy.Commerce.IsTemplateValid(session.Player, request.Design);

        /// <summary>
        /// Every other sub, as the old handler routed it: the SpiceWebAuthUrl request is recorded; the rest goes to the
        /// shared commerce back end, which answers none of them. PointOfNeedRequest 0x47 (build site upkeep) and
        /// ModifyScreenshots 0x4A have models, so the dispatcher sends them to <see cref="InGamePurchaseSitesHandler"/>
        /// and never here.
        /// </summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            byte[] body = message.Body.ToArray();
            uint sub = message.Sub;
            if (sub == 0x2A)
            {
                // SpiceWebAuthUrlRequest: the reply would send the client to an outside web service; recorded only.
                Game.Operations.Telemetry.Record(session.Player, "SpiceWebAuthUrlRequest", body);
                return;
            }
            Commerce.InGamePurchaseRequest(session.Player, message);
        }
    }
}
