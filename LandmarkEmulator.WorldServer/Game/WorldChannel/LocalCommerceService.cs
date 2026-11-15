namespace LandmarkEmulator.WorldServer.Game.WorldChannel
{
    /// <summary>
    /// The commerce back end in the world server's own process: today's code (<see cref="Commerce"/>,
    /// <see cref="Contests"/>, <see cref="Portraits"/>, <see cref="Store"/>, <see cref="WebPages"/>), unchanged. Each
    /// call runs on the caller's thread exactly as the direct call did; the <see cref="Task"/> results are complete when
    /// returned. Used unless COMMERCE_ADDRESS is set (<see cref="WorldChannelServices.Configure"/>).
    /// </summary>
    public class LocalCommerceService : ICommerceService
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // ---- InGamePurchase -----------------------------------------------------------------------------------------

        public void InGamePurchaseRequest(Player player, SubMessage request) => Commerce.Unanswered(player, request);

        public void ProductCreate(Player player, InGamePurchaseProductCreateBody request) => Commerce.CreateProduct(player, request);

        public void ProductRemove(Player player, InGamePurchaseProductRemove request) => Commerce.RemoveProduct(player, request.Product);

        public void ProductUpdate(Player player, InGamePurchaseProductUpdate request)
            => Commerce.UpdateProduct(player, request.Product, request.Name, request.Description, request.Price, request.Tags,
                request.EnterContest != 0, request.LeaveContest != 0);

        public void FollowCreator(Player player, InGamePurchaseFollowCreator request) => Commerce.Follow(player, true, request.Creator);

        public void UnFollowCreator(Player player, InGamePurchaseUnFollowCreator request) => Commerce.Follow(player, false, request.Creator);

        public void AccountStore(Player player, InGamePurchaseRequestAccountStore request) => Commerce.SendAccountStore(player);

        public void ProductForReview(Player player, InGamePurchaseGetProductForReview request) => Commerce.OfferReview(player);

        public void SubmitProductReview(Player player, InGamePurchaseSubmitProductReview request)
            => Commerce.SubmitReview(player, !request.Truncated, request.Product, request.Verdict);

        public void WalletInfo(Player player) => Commerce.SendWalletInfo(player);

        public void ServerStatus(Player player, InGamePurchaseServerStatusRequest request) => Commerce.ServerStatus(player);

        public void AccountInfo(Player player, InGamePurchaseAccountInfoRequest request) => Commerce.AccountInfo(player);

        public bool IsOnMarketplace(ulong design) => Commerce.IsOnMarketplace(design);

        public bool IsOnGallery(ulong claimId) => Commerce.IsOnGallery(claimId);

        public IReadOnlyDictionary<ulong, Commerce.Listing> GalleryListings() => Commerce.Listings();

        public void PlayerStudioRegistered(Player session) => SendPlayerStudioRegistered(session);

        /// <summary>
        /// PacketPlayerStudioRegistered 0xFE {u8 1} (<see cref="LandmarkEmulator.Protocol.Zone.Messages.PlayerStudioRegistered"/>):
        /// every player is a registered member (free; live required signing up on a web page). Sent by the zone at world
        /// entry in both modes: it is the same for every account on this server, so a commerce outage at login does not
        /// change the client's Player Studio state.
        /// </summary>
        public static void SendPlayerStudioRegistered(Player session)
            => session.Send(new LandmarkEmulator.Protocol.Zone.Messages.PlayerStudioRegistered { Registered = true });

        public Task<bool> AdminDecide(ulong productId, bool approve) => Task.FromResult(Commerce.AdminDecide(productId, approve));

        public Task<List<LandmarkEmulator.Internal.Commerce.StaffQueueEntry>> StaffQueue() => Task.FromResult(Commerce.StaffQueue());

        public Task<(bool Ok, string Message)> TakeDesign(Player session, ulong productId) => Task.FromResult(Commerce.TakeDesign(session, productId));

        public Task<List<Commerce.StudioDesign>> ListedDesigns() => Task.FromResult(Commerce.ListedDesigns());

        // ---- Showcase following ---------------------------------------------------------------------------------------

        public Task<ShowcaseFollow.FollowList> FollowList(Player session)
            => Task.FromResult(ShowcaseFollow.LocalList(session.PlayerGuid));

        public Task<(bool Ok, string Message)> Follow(Player session, string creatorName, string tags)
            => Task.FromResult(!string.IsNullOrWhiteSpace(creatorName)
                ? ShowcaseFollow.AddCreatorByName(session.PlayerGuid, creatorName) : ShowcaseFollow.AddTags(session.PlayerGuid, tags));

        public Task<(bool Ok, string Message)> Unfollow(Player session, ulong creator, string tags)
        {
            bool done = creator != 0 ? ShowcaseFollow.RemoveCreator(session.PlayerGuid, creator) : ShowcaseFollow.RemoveTags(session.PlayerGuid, tags);
            return Task.FromResult((done, done ? "No longer followed." : "That wasn't followed."));
        }

        /// <summary>The in-process run (ShowcaseFollow.RunNow); a dry run also shows the requester their own mail.</summary>
        public async Task<List<string>> RunFollowDigest(Player requester, bool dryRun, double? hours)
        {
            List<ShowcaseFollow.Letter> letters = await ShowcaseFollow.RunNow(hours, dryRun);
            var lines = new List<string>
            {
                $"followdigest{(dryRun ? " (dry run)" : "")}: {letters.Count} mail(s)"
                    + (letters.Count > 0 ? ": " + string.Join(", ", letters.Select(l => $"{l.RecipientName} ({l.Items} items)")) : " (nothing new for anyone following)")
                    + (ShowcaseFollow.DigestOn ? "." : ". The daily run is off (SHOWCASE_FOLLOW_DIGEST=false).")
            };
            if (dryRun && requester != null && letters.FirstOrDefault(l => l.Recipient == requester.PlayerGuid) is { } own)
                lines.Add(own.Subject + ": " + own.Body);
            return lines;
        }

        // ---- contests -----------------------------------------------------------------------------------------------

        public void ContestList(Player session) => Contests.SendList(session);

        /// <summary>
        /// Contest vote (was in Ratings.AddVote): <see cref="RatingVoteReply"/> 0x12 (reader FUN_142d02880) {u64 voter,
        /// string item id, bool counted, u64 the site's contest vote total}.
        /// </summary>
        public void ContestVote(Player session, string itemId, ulong claimId)
        {
            (bool counted, ulong total) = Contests.Vote(session, claimId);
            session.Send(new RatingVoteReply { Voter = session.PlayerGuid, ItemId = itemId, Counted = counted, Total = total });
            log.Info($"{session.CharacterName} contest vote for site {claimId}: {(counted ? "counted" : "not counted")} (total {total}).");
        }

        public void ContestSubmit(Player player, ClaimsSubmitContestEntry entry) => Contests.Submit(player, entry);

        public List<string> ContestNamesOf(ulong claimId) => Contests.NamesOf(claimId);

        // ---- portraits ----------------------------------------------------------------------------------------------

        public void PortraitRequest(Player player, FotomatPortraitDataRequest request) => Portraits.Handle(player, request);

        public void PortraitRequest(Player player, FotomatGeneratePortraitRequest request) => Portraits.Handle(player, request);

        public void PortraitCrc(Player player, uint crc) => Portraits.Announce(player, crc);

        public Task<(bool Ok, string Message)> PortraitUpload(ulong character, byte[] portrait, byte[] headshot)
            => Task.FromResult(Portraits.Upload(character, portrait, headshot));

        // ---- Showcase web pages -------------------------------------------------------------------------------------

        public string ShowcaseUrl => Store.BaseUrl;

        public void ShowcaseSignIn(Player session) => Store.SignIn(session);

        public void ShowcaseSignOut(Player session) => Store.Forget(session);

        public string ShowcaseToken(Player session) => Store.TokenOf(session);

        public void UiEvent(Player session, uint uiEvent) => Store.UiEvent(session, uiEvent);

        public void StartWebPages() => WebPages.Start();

        public void UpdateWebPages() => WebPages.Update();

        public void UpdateSignIns() => Store.Update();

        // ---- test tooling -------------------------------------------------------------------------------------------

        public void OfferReview(Player session) => Commerce.OfferReview(session);

        public void PortraitStore(ulong character, string kind, byte[] png) => Portraits.Store(character, kind, png);

        public bool PortraitSend(Player session, ulong character, string kind) => Portraits.Send(session, character, kind);

        public Task<string> ContestSetPhase(uint id, string phase) => Task.FromResult(Contests.DevSetPhase(id, phase));

        public Task<string> ContestDescribe() => Task.FromResult(Contests.Describe());

        public string LinkState => "in-process";
    }
}
