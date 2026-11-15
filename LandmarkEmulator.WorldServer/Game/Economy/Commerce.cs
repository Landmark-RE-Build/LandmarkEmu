namespace LandmarkEmulator.WorldServer.Game.Economy
{
    /// <summary>
    /// The in-game commerce service (InGamePurchaseBase 0x45, u16 sub) behind Player Studio and the in-game store.
    /// Decoded 2026-10-12 from the 0.589 client (docs/commerce.md). No real money and no Station Cash on this server: the
    /// Showcase store charges Lumens, or nothing with FreeStore on (<see cref="Store"/>); the client's wallet carries the
    /// player's Lumens only while the Player Studio listing fee is charged (<see cref="SendWalletInfo"/>), else stays empty.
    /// <list type="bullet">
    /// <item>0x1A AccountInfoRequest → 0x1B AccountInfoResponse {u32 result (1 ok), string country, string currency,
    /// bool, string} (handler FUN_1431a67b0). Player Studio creation needs the account to be in the US with a zip code
    /// on file (FUN_1431b4c10; otherwise status 0x14 CommerceNoZipCode and the client opens the live payout web page).</item>
    /// <item>0x2F CommerceProductCreate (Player Studio; client FUN_1431b7c20, sent by FUN_14318a170; captured): u32 price,
    /// u32, u32, string name, string description, string tags, u32 n × item {u64 design guid, u32 type (2 = design),
    /// u32 quantity, u64, u8, string}, u8 edit, string headline, u32. Answered with 0x30 CommerceProductCreateResponse
    /// {u32 status, string} (FUN_1431a7430 → FUN_14319fc60): 1 created, 9 item not found, 0xB not the design's owner,
    /// 0xF already listed, 0xC not valid (status names CommerceCreateProduct* in the client's text).</item>
    /// <item>Peer review. The client asks by itself (commerce tick FUN_1431a64b0, once per session and again after each
    /// vote): 0x3F GetProductForReviewRequest (no body) → 0x40 ReviewProductResponse (FUN_1431a7fc0, reader
    /// FUN_1431834e0): a Product (FUN_143184930) then u32 products waiting. With a product (id ≠ 0) the client queues
    /// its own Game Action Queue popup, GaqItemMarketplaceItemReviewRequest ("GAQMarketplaceItemReviewsPending" with
    /// the count; no server notification), which opens PlayerStudioItemReview (data source
    /// MarketingData.InGamePurchase.ItemForReview). The vote: 0x42 SubmitProductReview {u64 product, u32 verdict}
    /// (FUN_1431c53c0; 1 approve, 0 reject; 2-7 = rejection reasons, whose lists the 0.589 client never fills) →
    /// 0x43 SubmitProductReviewResponse {bool} (FUN_1431a8620, Lua GameEvents:OnReviewComplete).</item>
    /// <item>The player's own products: 0x36 CommerceRequestAccountStore (no body; at login and after each create) →
    /// 0x38 AccountStore (FUN_1431a6b70, reader FUN_143182f10). The client looks products up there by item to answer
    /// Claims.IsClaimListedOnGallery and to edit or remove them: 0x33 ProductUpdate {u64 product, string name, string
    /// description, u32 price, string tags, u8 × 5, u64} (writer FUN_143181020, sent from the commerce tick) and 0x31
    /// ProductRemove {u64 product} (FUN_1431b8620; only for products with a BundleId), neither answered.</item>
    /// <item>Build sites on the gallery are products too: Build Site Management's Publish to Gallery (Lua
    /// Claims.ListClaimOnGallery, FUN_143533be0; the site needs tags) sends CommerceProductCreate with item type 3 =
    /// the claim and the free-listing byte set (FUN_1431b8df0), and is listed at once; Remove from Gallery removes it.
    /// The gallery rules (only published + tagged sites listed, likes and contest entries only for listed sites, the
    /// "PlayMode" tag word, the contest flag bytes of ProductUpdate) are traced in trace/0695/gallery-695.md and
    /// implemented in <see cref="Gallery"/>, <see cref="Store.Gallery"/>, <see cref="Ratings"/> and
    /// <see cref="Contests"/>.</item>
    /// <item><b>0.695 numbers:</b> the sub numbers in the items above are the 0.589 client's (with its function
    /// addresses). The 0.695 client inserted TemplateProductCreate at sub 0x30 and moved every sub ≥ 0x30 up by one
    /// [P] (trace/0695/packets-695.md "Changed layouts" A4; S→C dispatcher FUN_143258f50 cases 0x31..0x4E vs 0.589
    /// FUN_1431adf70 0x30..0x4D; re/out/packet_ids_695.tsv): ProductCreateResponse 0x31, ProductRemove 0x32,
    /// ProductUpdate 0x34, FollowCreator 0x35, UnFollowCreator 0x36, RequestAccountStore 0x37, AccountStore 0x39,
    /// AddFollowing 0x3A, RemoveFollowing 0x3B, Search 0x3E / 0x3F, GetProductForReview 0x40, ReviewProductResponse 0x41,
    /// SubmitProductReview 0x43 / 0x44, ModifyScreenshotsResponse 0x46, PointOfNeedRequest 0x47, ModifyScreenshots 0x4A,
    /// IsTemplateValid 0x4D / 0x4E. The constants here are those 0.695 numbers, read and written as the client sends
    /// them (the server speaks the 0.695 numbering natively since 2026-10-17, docs/protocol.md §1.6; before that a header
    /// translation at the gateway, ClientWire695, turned them into the 0.589 numbers, and until 2026-10-16 FromWire /
    /// ToWire here shifted them a second time). 0.695's new 0x30 TemplateProductCreate is handled as
    /// 0x2F ProductCreate (its own model): its body starts with the same ProductCreate body
    /// (packets-695.md §12), which is all <see cref="CreateProduct"/> reads.</item>
    /// <item>Results reach the owner as mail with kind 0x10 (accepted) / 0x20 (rejected): the client writes the sender
    /// "PlayerStudio.MailUser", the subject and the body (PlayerStudio.AcceptedItem / RejectedItem, item = the mail
    /// subject) itself (FUN_143586ba0).</item>
    /// </list>
    /// </summary>
    public static partial class Commerce
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // InGamePurchaseBase request subs (u16), 0.695 numbers (class summary; coverage-695.md §0x45, 0.589 number in
        // brackets). The messages the server sends are models (Protocol/Zone/Messages/InGamePurchase).
        public const ushort SubAccountInfoRequest = 0x1A, SubProductCreate = 0x2F, SubGetProductForReview = 0x40 /* 0x3F */,
            SubSubmitProductReview = 0x43 /* 0x42 */, SubProductRemove = 0x32 /* 0x31 */, SubProductUpdate = 0x34 /* 0x33 */,
            SubRequestAccountStore = 0x37 /* 0x36 */;

        /// <summary>ServerStatusRequest 0x0D → ServerStatusResponse 0x0E (same numbers in 0.589 and 0.695).</summary>
        public const ushort SubServerStatusRequest = 0x0D;

        // 0.695's CommerceTemplateProductCreate (sub 0x30, 0.695 only; packets-695.md §12, coverage-695.md §0x45 "new") has
        // its own model, InGamePurchaseTemplateProductCreate, handled as ProductCreate 0x2F: its body starts with the same
        // ProductCreate body (packets-695.md §12), which is all CheckProduct reads.

        /// <summary>Mail kinds (MailModel.Kind) for review results.</summary>
        public const uint MailAccepted = 0x10, MailRejected = 0x20;
        /// <summary>Mail kind "CS Review" (0x40 → PlayerStudio.CSReviewItem): a product the peers rejected went to staff.</summary>
        public const uint MailStaffReview = 0x40;
        /// <summary>SubmitProductReview verdict for an approval; every other value rejects.</summary>
        private const uint VerdictApprove = 1;
        /// <summary>ProductItem types: a design, a build site (gallery).</summary>
        public const uint ItemDesign = 2, ItemClaim = 3;
        /// <summary>
        /// Lowest price of any design (the client's own check, FUN_1431b7c20; 0.695 FUN_143262c00: price &lt; 0x19). A
        /// design's own minimum can be higher (<see cref="StudioRules.MinimumPrice"/>: its TemplateValue).
        /// </summary>
        private const uint MinPrice = StudioRules.MinPrice;
        /// <summary>
        /// Highest price of a design: the client's own ceiling, StringHashToValue "PlayerStudio.MaxListingValue^29600^"
        /// (Resources/StringHashToValue.txt, 0.695), which PlayerStudioWindow reads as _maxListingFee and turns the price
        /// field red above (PlayerStudioWindowDocumentClass.as handlePriceTextChange) [P]. The client still sends a higher
        /// price (ProductSetPrice FUN_143263c60 only checks the minimum), so the server refuses it as not valid (0xC) or
        /// keeps the old price on an update [I: live's server-side check is not seen].
        /// </summary>
        public const uint MaxPrice = StudioRules.MaxPrice;


        /// <summary>Product statuses (PlayerStudioProductModel.Status).</summary>
        public const byte Pending = 0, Listed = 1, Rejected = 2, Removed = 3;
        /// <summary>CommerceProductCreateResponse codes.</summary>
        private const uint Created = 1, PriceTooLow = 8, ItemNotFound = 9, TemplateNotOwned = 0xB, NotValid = 0xC, Duplicate = 0xF;
        /// <summary>
        /// CommerceProductCreateResponse 0x10 "CommerceCreateProductCouldNotAffordListingFee" (FUN_14319fc60 case 0x10; text
        /// 563262 "You do not have enough Station Cash to pay the listing fee!"): the client's own refusal when its wallet
        /// is short (FUN_143262c00 → FUN_14324ab40(0x10)), and the server's when the Lumens are gone by the time it charges.
        /// </summary>
        public const uint CouldNotAffordListingFee = 0x10;

        // The InGamePurchase subs the zone answers itself, not the shared commerce back end
        // (trace/architecture/world-channel-service.md §3.1): the world map search (0x3E, this landscape's sites,
        // Search), IsTemplateValid (0x4D, the player's own designs, IsTemplateValid), site
        // screenshots (0x4A, sent on Zone) and upkeep (PointOfNeed 0x47 type 1), the last two by the Sites
        // module's InGamePurchaseSitesHandler.

        /// <summary>Most commerce database jobs one player may have waiting (more are answered with the fallback at once).</summary>
        private const int MaxBackgroundJobs = 8;

        /// <summary>Each player's newest commerce database job and how many are waiting (<see cref="InBackground"/>).</summary>
        private static readonly Dictionary<Player, (Task Last, int Waiting)> backgroundJobs = new();

        /// <summary>
        /// Runs a commerce request's database work on a pool thread and its answer on the world thread, with the result
        /// (WorldSession.EnqueueEvent: run at the session's next flush, in the order queued). One player's jobs run one after
        /// another in arrival order (a follow then an unfollow are stored in that order); <paramref name="fallback"/> is the
        /// result when the work throws, or at once when <see cref="MaxBackgroundJobs"/> are already waiting.
        /// </summary>
        private static void InBackground<T>(Player session, string what, Func<T> work, T fallback, Action<T> answer)
        {
            Task<T> job;
            lock (backgroundJobs)
            {
                backgroundJobs.TryGetValue(session, out var queue);
                if (queue.Waiting >= MaxBackgroundJobs)
                {
                    log.Info($"{session.CharacterName}: {what} refused, {queue.Waiting} commerce requests still waiting.");
                    job = Task.FromResult(fallback);
                }
                else
                {
                    job = (queue.Last ?? Task.CompletedTask).ContinueWith(_ =>
                    {
                        try
                        {
                            return work();
                        }
                        catch (Exception e)
                        {
                            log.Warn($"{session.CharacterName}: {what} failed: {e.Message}");
                            return fallback;
                        }
                    }, TaskScheduler.Default);
                    backgroundJobs[session] = (job, queue.Waiting + 1);
                    job.ContinueWith(_ =>
                    {
                        lock (backgroundJobs)
                            if (backgroundJobs.TryGetValue(session, out var now))
                            {
                                if (now.Waiting <= 1)
                                    backgroundJobs.Remove(session);
                                else
                                    backgroundJobs[session] = (now.Last, now.Waiting - 1);
                            }
                    }, TaskScheduler.Default);
                }
            }
            session.EnqueueEvent(new LandmarkEmulator.Shared.Game.Events.TaskGenericEvent<T>(job, answer));
        }

        private static readonly object marketSync = new();

        /// <summary>How long an account's other characters' spend is kept before it is read again.</summary>
        private static readonly TimeSpan AltSpendTtl = TimeSpan.FromMinutes(1);

        /// <summary>Per account: the Lumens its characters other than the one asking spent, and when that was read.</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<ulong, (long Lumens, DateTime At)> altSpend = new();

        /// <summary>Per reviewer: their overruled rejections and when they were counted (<see cref="NotOverruled"/>).</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<ulong, (int Count, DateTime At)> overruledCount = new();

        /// <summary>How long a reviewer's overrule count is kept; a staff decision drops every count (<see cref="AdminDecide"/>).</summary>
        private static readonly TimeSpan OverruledTtl = TimeSpan.FromMinutes(10);
    }
}
