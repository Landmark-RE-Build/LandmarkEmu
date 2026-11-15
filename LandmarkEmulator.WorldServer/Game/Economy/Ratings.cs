namespace LandmarkEmulator.WorldServer.Game.Economy
{
    /// <summary>
    /// Ratings (RatingBase 0xA7, u8 sub). Visitors vote for a build site from its walk-on window (Lua Claims.RateClaim,
    /// FUN_1435329d0), which sends AddVote (sub 8) twice: category "Claims" then "Contests", both for the site's id.
    /// AddVote body (writer FUN_143534b40): string category, string item id (the claim id in decimal), string, string,
    /// f32 score (1.0), u64. The answer is VoteReply (sub 0x12, reader FUN_142d02880): u64, string item id, bool
    /// success, u64 the item's vote total (the client stores it on its list entry for that item).
    /// One vote per player per site, kept as <see cref="Unlocks.ClaimVote"/> rows (value = claim id), and only for sites
    /// listed in the gallery (P5630, 25 May 2016: "It is only possible to Like a build that is listed in the Gallery";
    /// the 0.695 walk-on window shows the Like button only for tagged sites — WalkOnText CanVote is "0" while the claim's
    /// tag string is empty, part_0069.c 19884 — and the server checks the listing itself, <see cref="Commerce.IsOnGallery"/>
    /// through the commerce seam, WorldChannelServices.Commerce.IsOnGallery: the zone's cache of the commerce service's
    /// CommerceGalleryStatus when COMMERCE_ADDRESS is set).
    /// Contest votes (category "Contests") count for the site's entries in contests that are voting
    /// (<see cref="Contests.Vote"/>, or the commerce service) and get their own VoteReply with the contest total, sent by
    /// the commerce back end (ICommerceService.ContestVote).
    /// <para>
    /// Build step 6 (world-channel-service.md §6.5, 2026-10-16): with the world-channel container running, the "Claims"
    /// votes and CanVoteRequest never reach the zone — LandmarkEmulator.WorldChannel.RatingBroker answers them from its own
    /// store (`lmemu_wc_&lt;world&gt;`.claim_vote) with the same packets, asks the zone about the site
    /// (<see cref="ClaimInfo"/>) and reports the outcome (<see cref="BrokerCounted"/> / <see cref="BrokerRefused"/>). The
    /// handlers below are the in-process path and the fallback while that service is away (spec §7), unchanged. The zone
    /// keeps its kind-11 rows as a read copy (written for the service's votes too), which <see cref="Total"/> (the
    /// Showcase gallery) and this fallback read.
    /// </para>
    /// </summary>
    public static class Ratings
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>AddVote (sub 8): a like ("Claims") or a contest vote ("Contests") for the site whose id is the item id.</summary>
        public static void AddVote(Player player, string category, string itemId)
        {
            if (!ulong.TryParse(itemId, out ulong claimId) || claimId > uint.MaxValue)
            {
                log.Debug($"{player.CharacterName} voted for unknown item '{itemId}' ({category}).");
                return;
            }
            if (category == "Contests")
            {
                // Counted by the commerce back end, which sends the VoteReply with the site's contest total (in-process
                // Contests.Vote, or the commerce service; spec ContestVote).
                WorldChannelServices.Commerce.ContestVote(player, itemId, claimId);
                return;
            }
            if (category != "Claims")
                return;
            bool own = Claims.OwnerOf(claimId) == player.PlayerGuid;
            bool listed = WorldChannelServices.Commerce.IsOnGallery(claimId);
            bool counted = !own && listed && Unlocks.Add(player, Unlocks.ClaimVote, (uint)claimId);
            if (counted)
                LikeCounted(player, claimId, Claims.OwnerOf(claimId));
            ulong total = Total(claimId);
            player.Send(new RatingVoteReply { Voter = player.PlayerGuid, ItemId = itemId, Counted = counted, Total = total });
            if (!counted)
                Chat.System(player, RefusedText(own ? RatingMessages.RefusedOwnSite
                    : !listed ? RatingMessages.RefusedNotListed : RatingMessages.RefusedAlreadyRated));
            log.Info($"{player.CharacterName} rated claim {claimId} ({(counted ? "counted" : own ? "own site" : !listed ? "not in the gallery" : "already rated")}; total {total}).");
        }

        /// <summary>
        /// RatingBase 0x18 CanVoteRequest (the walk-on window of a contest site, FUN_142d2ad00): four strings (category,
        /// item id = the site id, ...), of which the first that reads as a number is the site (a body that ends early:
        /// the strings it held). Answered with <see cref="RatingCanVoteReply"/> (u64 site, the site's key as sent, may
        /// vote, 0). May vote = not their own site, listed in the gallery and not voted yet.
        /// </summary>
        public static void CanVote(Player player, IReadOnlyList<string> strings)
        {
            ulong claimId = 0;
            string key = "";
            foreach (string text in strings)
            {
                if (ulong.TryParse(text, out ulong id) && claimId == 0)
                {
                    claimId = id;
                    key = text;
                }
            }
            bool may = claimId != 0 && claimId <= uint.MaxValue && Claims.OwnerOf(claimId) != player.PlayerGuid
                && WorldChannelServices.Commerce.IsOnGallery(claimId) && !Unlocks.Has(player, Unlocks.ClaimVote, (uint)claimId);
            player.Send(new RatingCanVoteReply { ClaimId = claimId, Key = key, MayVote = may, TimeCanVote = 0 });
        }

        /// <summary>What a counted like is worth: the daily goal and the achievements of the voter, and of the owner when online.</summary>
        private static void LikeCounted(Player voter, ulong claimId, ulong ownerGuid)
        {
            DailyGoals.LikeGiven(voter);
            Achievements.LikeGivenOrReceived(voter);
            Achievements.LikedTaggedSite(voter, Claims.Get(claimId)?.Tags);
            Achievements.LikedSite(voter, claimId);   // Getting Around: Like a gallery site (1307)
            if (PlayerManager.FindByGuid(ownerGuid) is Player owner)
                Achievements.LikeGivenOrReceived(owner);
        }

        /// <summary>The system chat line after a refused like (<see cref="RatingMessages"/> Refused* reasons).</summary>
        private static string RefusedText(byte reason) => reason switch
        {
            RatingMessages.RefusedOwnSite => "You can't rate your own build site.",
            RatingMessages.RefusedNotListed => "Only build sites listed in the gallery can be liked.",
            _ => "You have already rated this build site."
        };

        // ---- the world-channel service's rating broker (build step 6; WorldChannelLink) ---------------------------------

        /// <summary>
        /// ClaimInfoQuery (spec §6.5): what the world channel needs to judge a like or a can-vote request — the site's
        /// owner (0 when it doesn't exist), landscape, tags, whether it exists and whether it is listed in the gallery.
        /// </summary>
        public static ClaimInfoReply ClaimInfo(uint requestId, ulong claimId)
        {
            var claim = Claims.Get(claimId);
            return new ClaimInfoReply
            {
                RequestId = requestId, ClaimId = claimId, Owner = claim?.OwnerGuid ?? 0, ZoneId = claim?.ZoneId ?? 0,
                Tags = claim?.Tags ?? "", Exists = claim != null, Listed = WorldChannelServices.Commerce.IsOnGallery(claimId)
            };
        }

        /// <summary>
        /// RatingVoteCounted (spec §6.5): the world channel counted a like. The zone keeps its read copy (kind 11, also for
        /// an offline voter) and, with the voter online, runs what the in-process path did after counting.
        /// </summary>
        public static void BrokerCounted(ulong voterGuid, ulong claimId, ulong ownerGuid)
        {
            if (claimId <= uint.MaxValue)
                Unlocks.Add(voterGuid, Unlocks.ClaimVote, (uint)claimId);
            if (PlayerManager.FindByGuid(voterGuid) is Player voter)
                LikeCounted(voter, claimId, ownerGuid);
            log.Info($"Character {voterGuid} rated claim {claimId} (counted by the world channel).");
        }

        /// <summary>RatingVoteRefused (ours): the world channel refused a like; the voter gets the in-process chat line.</summary>
        public static void BrokerRefused(ulong voterGuid, ulong claimId, byte reason)
        {
            if (PlayerManager.FindByGuid(voterGuid) is Player voter)
                Chat.System(voter, RefusedText(reason));
        }

        /// <summary>How many players rated a build site.</summary>
        public static ulong Total(ulong claimId)
        {
            using var context = Db.Characters.NewContext();
            uint value = (uint)claimId;
            return (ulong)context.CharacterUnlock.Count(u => u.Kind == Unlocks.ClaimVote && u.Value == value);
        }
    }
}
