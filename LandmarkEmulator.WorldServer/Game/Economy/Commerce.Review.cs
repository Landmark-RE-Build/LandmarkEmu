// Commerce.Review.cs: part of the partial class Commerce (main file: Commerce.cs).
//
// Peer review and the staff queue: live's reviewer rules (spend, reviews per day, overruled rejections), the product
// offered for review, votes and their outcome, the owner's mails, and admin decisions.

namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Commerce
    {
        /// <summary>Test tooling (DevCommands "psoffer"): the reply to GetProductForReview, unasked.</summary>
        public static void OfferReview(Player session) => SendProductForReview(session);

        // ---- Live's review rules (trace/0695/audit-wiki-gaps.md #10) ----------------------------------------------------
        // Update Notes 18 Jun 2014 "How Does an Item Get Accepted?" [P developer notes]: reviewers are players who had
        // bought at least 1000 SC on the Marketplace (P1207); nobody is offered more than two reviews a day (P1209); a
        // rejected object goes to a Customer Service queue, where staff confirm or overturn the players' verdict
        // (P1210); the statuses
        // "Peer Review / CS Review / Approved / Rejected" (26 Jun 2014). Wiki Player Studio [W]: reviewers have spent
        // at least 1000 Daybreak Cash; the creator's name is hidden so rivalries can't cause rejections; a rejected
        // item is queued for Daybreak staff instead.
        //
        // Here: the spend rule is the account's Lumens spent on the store and on Player Studio designs (Unlocks kind 33 per
        // character, summed over the account's characters) against PlayerStudioReviewerMinSpend Daybreak Cash at
        // LumensPerDaybreakCash (1000 → 1,300) [I: no Daybreak Cash here; the Lumen price of what live sold for it]; the
        // per-day rule counts this player's reviews in the last 24 hours [I: rolling day]; the review copy carries no
        // creator name; and a product the peers reject stays waiting (status Pending) with its rejections at the threshold:
        // the staff queue, which the peers are no longer offered and the admin page lists (<see cref="StaffQueue"/>,
        // decided with "psreview"). Live's queue state is not a client status (the client only tests -1, CommerceProduct), so
        // no new status is sent. The owner is mailed at each step, as live mailed every status change (Update Notes 26 Jun
        // 2014: "Peer Review, CS Review, Approved, Rejected"): kind 0x40 (PlayerStudio.CSReviewItem, text 563484) as soon as
        // the peers' rejections send the product to staff, and kind 0x10 / 0x20 (accepted / rejected) when staff decide —
        // the client's Player Studio mail text (0.695 FUN_143639de0, 0.589 FUN_143586ba0) names all three, and 0x80
        // PeerReviewItem [P: re/decomp_all_695 part_0115.c; docs/commerce.md].
        // (Until 2026-10-18 this comment said the client had no "CS Review" kind; review 2026-10-18b #10.)

        private static uint RejectionsNeeded => Math.Max(1u, WorldConfig.Current?.PlayerStudioRejections ?? 3);

        /// <summary>Peer rejections send a product to staff instead of turning it down (PlayerStudioStaffReview).</summary>
        public static bool StaffReviewOn => WorldConfig.Current?.PlayerStudioStaffReview ?? true;

        /// <summary>A waiting product the peers rejected, now in the staff queue.</summary>
        public static bool InStaffReview(PlayerStudioProductModel p)
            => p.Status == Pending && StaffReviewOn && p.Rejections >= RejectionsNeeded;

        /// <summary>Lumens the player's account must have spent to review (0 = anyone).</summary>
        public static uint ReviewerMinLumens
            => WorldConfig.Current?.PlayerStudioReviewerMinSpend is uint dbc and > 0 ? Store.LumensFor(dbc) : 0;

        /// <summary>
        /// Lumens spent on the store or a Player Studio design (Store.Buy, TakeDesign): added to the character's total
        /// (Unlocks kind 33), which the reviewer rule sums over the account.
        /// </summary>
        public static void RecordSpend(Player session, long lumens)
        {
            if (session == null || lumens <= 0)
                return;
            uint before = Unlocks.Values(session.PlayerGuid, Unlocks.StoreSpent).FirstOrDefault();
            Unlocks.Set(session, Unlocks.StoreSpent, (uint)Math.Min(uint.MaxValue, before + lumens));
        }

        /// <summary>
        /// The Lumens the player's account spent on the store and on Player Studio designs (all its characters), handed to
        /// <paramref name="then"/> on the world thread (at the session's next flush when the database was asked). This
        /// character's own total is the in-memory one (Unlocks kind 33, saved in the background); the other characters'
        /// come from one query off the world thread (<c>CharacterDatabase.SumUnlockValuesOfAccount</c>), kept per account
        /// for <see cref="AltSpendTtl"/> — not loaded into the unlock cache, which holds the characters online. Until
        /// 2026-10-18 this read the account's characters (with their items) and then every alt's whole unlock set
        /// synchronously on the tick, at every login (the store start-up's GetProductForReview) and every vote, and kept
        /// the alts' sets for good, so an alt's spend on another world sharing the character database was never seen
        /// (review 2026-10-18b #3). -1: the database could not be asked.
        /// </summary>
        public static void AccountSpent(Player session, Action<long> then)
        {
            long own = Unlocks.Values(session.PlayerGuid, Unlocks.StoreSpent).FirstOrDefault();
            if (session.Account == null)
            {
                then(own);
                return;
            }
            ulong account = session.Account.Id;
            if (altSpend.TryGetValue(account, out var cached) && GameClock.UtcNow - cached.At < AltSpendTtl)
            {
                then(own + cached.Lumens);
                return;
            }
            ulong character = session.PlayerGuid;
            InBackground(session, "reviewer spend check",
                () => Db.Characters.SumUnlockValuesOfAccount(account, Unlocks.StoreSpent, character),
                -1L, alts =>
                {
                    if (alts < 0)
                    {
                        then(-1);
                        return;
                    }
                    altSpend[account] = (alts, GameClock.UtcNow);
                    PruneAltSpend();
                    // This character's total again: a purchase may have been recorded while the query ran.
                    then(Unlocks.Values(session.PlayerGuid, Unlocks.StoreSpent).FirstOrDefault() + alts);
                });
        }

        /// <summary>Drops the expired <see cref="altSpend"/> entries (they are only good for <see cref="AltSpendTtl"/>).</summary>
        private static void PruneAltSpend()
        {
            DateTime now = GameClock.UtcNow;
            foreach (var (account, entry) in altSpend)
                if (now - entry.At >= AltSpendTtl)
                    altSpend.TryRemove(account, out _);
        }

        /// <summary>
        /// May this player peer-review (live: an account that bought at least 1000 SC of Marketplace items, P1207)? Checked
        /// by the world in both commerce modes (RemoteCommerceService holds back the request when not). The answer goes to
        /// <paramref name="then"/> on the world thread: at once when no spend is needed or this character's own spend is
        /// enough, else after the account's other characters were read (<see cref="AccountSpent"/>, off the tick). A
        /// database that can't be asked refuses (no review this time).
        /// </summary>
        public static void MayReview(Player session, Action<bool> then)
        {
            uint needed = ReviewerMinLumens;
            if (needed == 0 || Unlocks.Values(session.PlayerGuid, Unlocks.StoreSpent).FirstOrDefault() >= needed)
            {
                NotOverruled(session, then);
                return;
            }
            AccountSpent(session, total =>
            {
                if (total >= needed)
                    NotOverruled(session, then);
                else
                    then(false);
            });
        }

        /// <summary>
        /// The overrule rule (PlayerStudioReviewerOverrules; Internal/Commerce/StudioRules.MayStillReview, OPEN-LEADS L185):
        /// a reviewer whose rejections staff overturned that many times is offered no more reviews. In-process commerce
        /// only — the reviews live in the commerce service's database when it is remote, and it applies the rule itself
        /// (ProductService.Overruled). One count query off the world thread; the answer on the world thread.
        /// </summary>
        private static void NotOverruled(Player session, Action<bool> then)
        {
            uint allowed = WorldConfig.Current?.PlayerStudioReviewerOverrules ?? 1;
            if (allowed == 0 || WorldChannel.WorldChannelServices.Commerce is not WorldChannel.LocalCommerceService)
            {
                then(true);
                return;
            }
            ulong reviewer = session.PlayerGuid;
            if (overruledCount.TryGetValue(reviewer, out var cached) && GameClock.UtcNow - cached.At < OverruledTtl)
            {
                then(StudioRules.MayStillReview(cached.Count, allowed));
                return;
            }
            uint approvalsNeeded = Math.Max(1u, WorldConfig.Current?.PlayerStudioApprovals ?? 3);
            InBackground(session, "reviewer overrule check", () => OverruledRejections(reviewer, approvalsNeeded), -1,
                overruled =>
                {
                    if (overruled >= 0)
                        overruledCount[reviewer] = (overruled, GameClock.UtcNow);
                    then(overruled >= 0 && StudioRules.MayStillReview(overruled, allowed));
                });
        }

        /// <summary>
        /// This reviewer's rejections that staff overruled (in-process commerce): products they voted down that are listed
        /// with fewer peer approvals than the threshold (<see cref="StudioRules.Overruled"/>).
        /// </summary>
        internal static int OverruledRejections(ulong reviewer, uint approvalsNeeded)
        {
            using var context = Db.Characters.NewContext();
            // D1 keeps only the gallery pages and the two collision checks per world (CharacterContext.GalleryWorldId): a reviewer's votes count on every world's products.
            return (from v in context.PlayerStudioReview
                    join p in context.PlayerStudioProduct.IgnoreQueryFilters() on v.ProductId equals p.Id
                    where v.ReviewerGuid == reviewer && v.Verdict != VerdictApprove && p.Status == Listed && p.Approvals < approvalsNeeded
                    select v.Id).Count();
        }

        /// <summary>
        /// The answer to a review request from a player who may not review: an empty product (the client's popup stays
        /// off) for GetProductForReview, false for SubmitProductReview.
        /// </summary>
        public static void RefuseReview(Player session, ushort sub)
        {
            if (sub == SubSubmitProductReview)
                session.Send(new InGamePurchaseSubmitProductReviewResponse { Ok = false });
            else
                session.Send(new InGamePurchaseReviewProductResponse { Product = CommerceProduct.Empty(), Waiting = 0 });
        }

        /// <summary>Reviews this player submitted in the last 24 hours, against PlayerStudioReviewsPerDay (0 = no limit).</summary>
        private static bool ReviewedEnoughToday(Database.Character.CharacterContext context, ulong reviewer)
        {
            uint perDay = WorldConfig.Current?.PlayerStudioReviewsPerDay ?? 2;
            if (perDay == 0)
                return false;
            DateTime since = GameClock.UtcNow.AddDays(-1);
            return context.PlayerStudioReview.Count(r => r.ReviewerGuid == reviewer && r.CreatedAt >= since) >= perDay;
        }

        /// <summary>The products waiting for staff (in-process commerce), oldest first.</summary>
        public static List<StaffQueueEntry> StaffQueue()
        {
            if (!StaffReviewOn)
                return new List<StaffQueueEntry>();
            uint needed = RejectionsNeeded;
            using var context = Db.Characters.NewContext();
            // D1 keeps only the gallery pages and the two collision checks per world (CharacterContext.GalleryWorldId): the staff queue holds every world's products.
            var waiting = context.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Status == Pending && p.Rejections >= needed)
                .OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).ToList();
            var names = Db.Characters.GetCharacterNames(waiting.Select(p => p.OwnerGuid).Distinct());
            // Why the peers rejected each one: the verdict codes kept with the votes (RejectReasons, L185).
            var ids = waiting.Select(p => p.Id).ToList();
            var verdicts = context.PlayerStudioReview.Where(r => ids.Contains(r.ProductId) && r.Verdict != VerdictApprove)
                .Select(r => new { r.ProductId, r.Verdict }).ToList().ToLookup(r => r.ProductId, r => r.Verdict);
            return waiting.Select(p => new StaffQueueEntry(p.Id, p.Name ?? "", p.Description ?? "", p.Tags ?? "",
                names.GetValueOrDefault(p.OwnerGuid, "?"), p.Price, p.Approvals, p.Rejections, p.CreatedAt,
                RejectReasons.Summary(verdicts[p.Id]))).ToList();
        }

        /// <summary>
        /// The oldest product waiting for peer review that this player didn't make and hasn't voted on, with the number of
        /// such products — none for a player who may not review (<see cref="MayReview"/>) or reviewed their share today, and
        /// never one in the staff queue. None: an empty product (id 0), which leaves the client's popup off. The copy is
        /// anonymous: no creator name in its TemplateData (wiki Player Studio: reviewers are not shown who made the
        /// item).
        /// </summary>
        private static void SendProductForReview(Player session)
            => MayReview(session, mayReview => SendProductForReview(session, mayReview));

        /// <summary><see cref="SendProductForReview(Player)"/> once the reviewer rule has answered (world thread).</summary>
        private static void SendProductForReview(Player session, bool mayReview)
        {
            PlayerStudioProductModel product = null;
            int waiting = 0;
            if (mayReview)
            {
                uint needed = StaffReviewOn ? RejectionsNeeded : uint.MaxValue;
                using var context = Db.Characters.NewContext();
                if (!ReviewedEnoughToday(context, session.PlayerGuid))
                {
                    // D1 keeps only the gallery pages and the two collision checks per world (CharacterContext.GalleryWorldId): peer review offers every world's products.
                    IQueryable<PlayerStudioProductModel> open = context.PlayerStudioProduct.IgnoreQueryFilters().Where(p => p.Status == Pending
                        && p.Rejections < needed
                        && p.OwnerGuid != session.PlayerGuid
                        && !context.PlayerStudioReview.Any(r => r.ProductId == p.Id && r.ReviewerGuid == session.PlayerGuid));
                    waiting = open.Count();
                    product = open.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).FirstOrDefault();
                }
            }
            session.Send(new InGamePurchaseReviewProductResponse { Product = Product(product, ""), Waiting = (uint)waiting });
        }

        /// <summary>
        /// A peer-review vote. One per player and product; never on your own. When the product reaches the approvals
        /// or rejections needed (WorldServerConfiguration.PlayerStudioApprovals / PlayerStudioRejections) it is
        /// listed or rejected and the owner gets the result mail. A vote that did not read (<paramref name="readable"/>
        /// false: InGamePurchaseSubmitProductReview, lenient) is refused at once.
        /// </summary>
        public static void SubmitReview(Player session, bool readable, ulong productId, uint verdict)
        {
            if (!readable)
            {
                session.Send(new InGamePurchaseSubmitProductReviewResponse { Ok = false });
                return;
            }
            MayReview(session, mayReview => SubmitReview(session, productId, verdict, mayReview));
        }

        /// <summary><see cref="SubmitReview(Player, bool, ulong, uint)"/> once the reviewer rule has answered (world thread).</summary>
        private static void SubmitReview(Player session, ulong productId, uint verdict, bool mayReview)
        {
            bool ok = false;
            PlayerStudioProductModel decided = null, toStaff = null;
            using (var context = Db.Characters.NewContext())
            {
                // D1 keeps only the gallery pages and the two collision checks per world (CharacterContext.GalleryWorldId): a vote on any world's product, as review offers them.
                PlayerStudioProductModel product = context.PlayerStudioProduct.IgnoreQueryFilters().FirstOrDefault(p => p.Id == productId);
                if (mayReview && product != null && product.Status == Pending && !InStaffReview(product)
                    && product.OwnerGuid != session.PlayerGuid && !ReviewedEnoughToday(context, session.PlayerGuid)
                    && !context.PlayerStudioReview.Any(v => v.ProductId == productId && v.ReviewerGuid == session.PlayerGuid))
                {
                    context.PlayerStudioReview.Add(new PlayerStudioReviewModel
                    {
                        ProductId = productId, ReviewerGuid = session.PlayerGuid, Verdict = verdict, CreatedAt = GameClock.UtcNow
                    });
                    if (verdict == VerdictApprove)
                        product.Approvals++;
                    else
                        product.Rejections++;
                    if (product.Approvals >= Math.Max(1u, WorldConfig.Current.PlayerStudioApprovals))
                    {
                        product.Status = Listed;
                        product.ListedAt = GameClock.UtcNow;   // the following digest's "newly listed" (ShowcaseFollow)
                    }
                    else if (product.Rejections >= Math.Max(1u, WorldConfig.Current.PlayerStudioRejections) && !StaffReviewOn)
                        product.Status = Rejected;
                    else if (InStaffReview(product))
                    {
                        toStaff = product;
                        log.Info($"Player Studio product {product.Id} '{product.Name}' rejected by its peers: waiting for staff (admin page).");
                    }
                    context.SaveChanges();
                    ok = true;
                    if (product.Status != Pending)
                        decided = product;
                }
            }
            session.Send(new InGamePurchaseSubmitProductReviewResponse { Ok = ok });
            log.Info($"{session.CharacterName} reviewed Player Studio product {productId}: verdict {verdict}{(ok ? "" : " (refused)")}.");
            if (decided != null)
                Decide(decided);
            else if (toStaff != null)
                // The owner's "CS Review" mail: kind 0x40 → PlayerStudio.CSReviewItem (FUN_143586ba0, text 563484) [P]; live
                // mailed every status change (Update Notes 26 Jun 2014: "Peer Review, CS Review, Approved, Rejected").
                Social.SocialServices.Service.SendSystemMail(toStaff.OwnerGuid, "Player Studio", toStaff.Name, "", 0, null, MailStaffReview);
        }

        /// <summary>A product's review is over: the owner's mail (the client writes its text from the kind).</summary>
        private static void Decide(PlayerStudioProductModel product)
        {
            bool listed = product.Status == Listed;
            Social.SocialServices.Service.SendSystemMail(product.OwnerGuid, "Player Studio", product.Name, "", 0, null,
                listed ? MailAccepted : MailRejected);
            MarketChanged(product);
            log.Info($"Player Studio product {product.Id} '{product.Name}' {(listed ? "accepted" : "rejected")}.");
        }

        /// <summary>
        /// An admin decision (DevCommands "psreview &lt;id&gt; approve|reject", the admin page's staff list; the live client's
        /// admin path sent "appgamecommerce product approve|reject &lt;id&gt;"): any waiting product, in peer review or in the
        /// staff queue.
        /// </summary>
        public static bool AdminDecide(ulong productId, bool approve)
        {
            PlayerStudioProductModel product;
            using (var context = Db.Characters.NewContext())
            {
                // D1 keeps only the gallery pages and the two collision checks per world (CharacterContext.GalleryWorldId): staff decide on any world's product, as the queue lists them.
                product = context.PlayerStudioProduct.IgnoreQueryFilters().FirstOrDefault(p => p.Id == productId);
                if (product == null || product.Status != Pending)
                    return false;
                product.Status = approve ? Listed : Rejected;
                if (approve)
                    product.ListedAt = GameClock.UtcNow;
                context.SaveChanges();
            }
            if (approve)
                overruledCount.Clear();   // the rejecters' overrule counts changed (the overrule rule, L185)
            Decide(product);
            return true;
        }
    }
}
