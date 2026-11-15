// DevCommands.Commerce.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Commerce group (the wiki's Commerce commands page, tools/wiki_reference.py). Player Studio
// and the store: reviews, purchases, listing fees, store spend, the follow digest, the Showcase token, vendors,
// contests and portrait checks.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Commerce group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunCommerce(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "studiotake":
                    // studiotake <product id>: the Showcase's Player Studio "Get" without the browser (tests).
                    foreach (Player session in targets)
                    {
                        string product = parts[1];
                        WorldChannelServices.Commerce.TakeDesign(session, ulong.Parse(product))
                            .ContinueWith(t => log.Info($"studiotake {product}: {t.Result.Message}"), TaskContinuationOptions.OnlyOnRanToCompletion);
                    }
                    break;
                case "psoffer":
                    // psoffer: sends the product-for-review reply now (test tooling; the client asks at login).
                    foreach (Player session in targets)
                        WorldChannelServices.Commerce.OfferReview(session);
                    break;
                case "pstake":
                {
                    // pstake <product id>: buys a listed Player Studio design as the Showcase's Buy / Get does (its price in
                    // Lumens unless FreeStore; the creator is mailed their share). Test tooling for the page's POST /api/studio/take.
                    ulong product = ulong.Parse(parts[1].Trim());
                    foreach (Player session in targets)
                    {
                        string who = session.CharacterName;
                        uint before = session.Coins;
                        WorldChannelServices.Commerce.TakeDesign(session, product).ContinueWith(t => log.Info(
                            $"pstake {product} for {who}: {(t.Result.Ok ? "ok" : "refused")}: {t.Result.Message} (Lumens before: {before})."),
                            TaskContinuationOptions.OnlyOnRanToCompletion);
                    }
                    break;
                }
                case "psfee":
                {
                    // psfee [price]: re-sends Player Studio's CommerceConfiguration 0x2E and the wallet, and logs the listing
                    // fee for that price (default 25), the wallet balance sent and the player's own designs' minimum prices
                    // (TemplateValue). Test tooling for the listing fee (Game.Economy.Commerce.SendConfiguration).
                    uint price = parts.Length > 1 && uint.TryParse(parts[1].Trim(), out uint asked) ? asked : 25;
                    foreach (Player session in targets)
                    {
                        Commerce.SendConfiguration(session);
                        Commerce.SendWalletInfo(session);
                        List<string> minimums;
                        using (var context = Db.Characters.NewContext())
                            minimums = context.Template.Where(t => t.OwnerGuid == session.PlayerGuid).OrderBy(t => t.Id).Take(20).ToList()
                                .Select(t => $"{t.Id} '{t.Name}' {Templates.MaterialCount(t.Materials)} voxels → min {Internal.Commerce.StudioRules.MinimumPrice(Templates.MaterialCount(t.Materials))}")
                                .ToList();
                        log.Info($"psfee {price} for {session.CharacterName}: charged {Commerce.ListingFeeCharged}, minimum fee {Commerce.MinimumListingFee}, "
                            + $"percent {Commerce.ListingFeePercent}, fee {Commerce.ListingFee(price)} Lumens; wallet sent "
                            + $"{(Commerce.WalletHoldsLumens ? session.Coins : 0)}; designs: {(minimums.Count == 0 ? "none" : string.Join("; ", minimums))}.");
                    }
                    break;
                }
                case "storespent":
                    // storespent [lumens]: shows (or sets) the Lumens this character spent on the store and Player Studio
                    // (Unlocks kind 33), and whether the account may peer-review (Commerce.MayReview, live's 1000 SC rule).
                    foreach (Player session in targets)
                    {
                        if (parts.Length > 1 && uint.TryParse(parts[1].Trim(), out uint spent))
                            Unlocks.Set(session, Unlocks.StoreSpent, spent);
                        uint own = Unlocks.Values(session.PlayerGuid, Unlocks.StoreSpent).FirstOrDefault();
                        Player who = session;
                        Commerce.AccountSpent(session, total => log.Info($"{who.CharacterName}: store spend {own} Lumens, "
                            + $"account {total} of {Commerce.ReviewerMinLumens} needed: may review {total >= Commerce.ReviewerMinLumens}."));
                    }
                    break;
                case "psreview":
                {
                    // psreview <product id> approve|reject: decides a Player Studio product (Game.Economy.Commerce).
                    string[] a = parts[1].Split(' ');
                    string what = parts[1];
                    WorldChannelServices.Commerce.AdminDecide(ulong.Parse(a[0]), a.Length > 1 && a[1] == "approve")
                        .ContinueWith(t => log.Info($"psreview {what}: {(t.Result ? "done" : "no pending product")}"), TaskContinuationOptions.OnlyOnRanToCompletion);
                    break;
                }
                case "followdigest":
                {
                    // followdigest [dry] [hours]: runs the Showcase following digest now (Game.Social.ShowcaseFollow): the mails for
                    // what was listed since the last run (or the last <hours>); "dry" composes them only (nothing sent, no run
                    // recorded) and shows each one to the players named. Runs whether or not SHOWCASE_FOLLOW_DIGEST is on.
                    string[] a = parts.Length > 1 ? parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                    bool dry = a.Contains("dry", StringComparer.OrdinalIgnoreCase);
                    double? hours = a.Select(x => double.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out double h) ? h : (double?)null)
                        .FirstOrDefault(h => h != null);
                    // With COMMERCE_ADDRESS set it asks the commerce service to run it for this world's realm (FollowService).
                    var told = targets.ToList();
                    WorldChannelServices.Commerce.RunFollowDigest(told.FirstOrDefault(), dry, hours).ContinueWith(t =>
                    {
                        if (t.IsFaulted)
                        {
                            log.Error(t.Exception, "followdigest failed.");
                            return;
                        }
                        // Chat.System only queues a packet to the session (thread-safe), so it may run where the answer arrives.
                        // The first line is the summary for everyone; a dry run's own mail goes to its recipient only.
                        foreach (Player session in told)
                            for (int i = 0; i < t.Result.Count; i++)
                                if (i == 0 || session == told[0])
                                    Chat.System(session, t.Result[i]);
                        log.Info(t.Result.FirstOrDefault());
                    });
                    break;
                }
                case "vendoropen":
                    // vendoropen <vendor guid hex>: as if the player clicked that build site vendor.
                    foreach (Player session in targets)
                        Vendors.Open(session, Convert.ToUInt64(parts[1].Trim(), 16));
                    break;
                case "storetoken":
                    // storetoken: log the player's Showcase token (tests call the store's web API with it).
                    foreach (Player session in targets)
                        log.Info($"storetoken {session.CharacterName} {WorldChannelServices.Commerce.ShowcaseToken(session)}");
                    break;
                case "contestphase":
                    // contestphase <id> entries|voting|judging: moves a contest's dates so it is in that phase now.
                    {
                        string[] a = parts[1].Split(' ');
                        WorldChannelServices.Commerce.ContestSetPhase(uint.Parse(a[0]), a[1])
                            .ContinueWith(t => log.Info($"contestphase: {t.Result}"), TaskContinuationOptions.OnlyOnRanToCompletion);
                    }
                    break;
                case "contests":
                    foreach (Player session in targets)
                    {
                        Player player = session;
                        // Chat.System only queues a packet to the session (thread-safe), so it may run where the answer arrives.
                        WorldChannelServices.Commerce.ContestDescribe().ContinueWith(t =>
                        {
                            Chat.System(player, t.Result);
                            log.Info($"contests: {t.Result}");
                        }, TaskContinuationOptions.OnlyOnRanToCompletion);
                    }
                    break;
                case "contestenter":
                {
                    // contestenter <contest name>: as the Contest window's Enter for the player's site.
                    foreach (Player session in targets)
                        if (Claims.ClaimAt(session.ZoneId, session.Position) is ulong site)
                            // The entry as the client sends it: the site, the contest, no screenshots and the client's
                            // trailing u8 0 (its Tail).
                            WorldChannelServices.Commerce.ContestSubmit(session, new ClaimsSubmitContestEntry
                            {
                                Site = site,
                                Contest = parts.Length > 1 ? parts[1] : "Community Showcase",
                                Tail = new byte[] { 0 },
                            });
                    break;
                }
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
