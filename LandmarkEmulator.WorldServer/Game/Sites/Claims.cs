namespace LandmarkEmulator.WorldServer.Game.Sites
{
    /// <summary>
    /// Build site claims. Clients only allow building and prop placement inside a claim they have permission on
    /// (client FUN_142d15900), so every claim near a player is sent to them (ClaimsBase AOIUpdate).
    /// Placing one: the client sends PlaceClaimRequest (sub 0x1A, centre), the server answers PlaceClaimResponse
    /// (sub 6), the player confirms (PlaceClaimConfirm, sub 0x1B) and the server creates the claim and sends
    /// PlaceClaimComplete (sub 7) plus the claim to everyone nearby.
    /// </summary>
    public static partial class Claims
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>The Build Site Flag: starts placement when used, but is no longer needed or used up (see OwnerRefusal).</summary>
        public const uint BuildSiteFlagItem = 105;
        /// <summary>
        /// Half the site's width/depth and height, world units (dm). A launch build site is 210 × 180 × 210 m (525 × 450 ×
        /// 525 blocks of 0.4 m): client constant ClaimCursor.ClaimSize "210 180 210" (StringHashToValue.txt), which sizes
        /// the placement cursor (measured at runtime: x -395..-185, y 925.4..1105.4 local m). ToolClaimPlacement's
        /// "70 100 70" (FUN_1435aef40) is only the fallback when the constant is missing. The site is centred on the
        /// point the client requests (the cursor box's midpoint).
        /// </summary>
        private const double HalfSize = 1050, HalfHeight = 900;
        /// <summary>
        /// Buffer around every root site, world units: ClaimsManager.BufferDistanceToNonfriendlyClaim 285 m (client
        /// FUN_142d22e00, clamped 100-400). The client indexes each root site by its centre (FUN_142d134f0 → FUN_142d142c0)
        /// and refuses a new site whose box comes within 285 m of a centre on any axis (FUN_142d28700 → result 1,
        /// "Claims.InvalidClaimLocationBufferOverlap"); measured: a 210 m site needs its centre at least 390 m away. The
        /// server applies the same rule.
        /// </summary>
        private const double BufferFromCentre = 2850;
        /// <summary>Root sites a character may own (launch: 1 for new players, more bought as site slots).</summary>
        private const int MaxClaimsPerOwner = 1;
        /// <summary>
        /// Default access of a new site: Play Around (0x003) — the 25 May 2016 update made Play Around the default
        /// (wiki Game Updates 2016): visitors may use props, nothing more.
        /// </summary>
        private const uint DefaultAccess = 0x003;
        /// <summary>Most root sites any player could have (wiki: at most 8 build site slots).</summary>
        private const int MaxRootClaimsAllowed = 8;

        /// <summary>
        /// PlaceClaimResponse / PlaceClaimComplete / InteractionClaim results (client FUN_142d16710 picks the text): 1 asks
        /// for confirmation, 2 placed; refusals show the matching Claims.* text (trace/systems/claims.md).
        /// </summary>
        private const uint ResultConfirm = 1, ResultPlaced = 2, ResultInvalidLocation = 3, ResultNoFlag = 6,
            ResultMaxOwned = 10, ResultBufferOverlap = 26, ResultPioneer = 28;
        /// <summary>DeleteClaimItemReply results (client FUN_142d29200): 2 deleted; others show their text.</summary>
        private const uint DeleteDone = 2, DeleteForeignLandscape = 0x12, DeleteHasGame = 0x14, DeleteFailed = 1;
        private static readonly TimeSpan ExpiryCheckInterval = TimeSpan.FromHours(1);
        private static DateTime nextExpiryCheck = DateTime.MinValue;

        private static readonly object sync = new();
        private static readonly List<ClaimModel> claims = new();
        /// <summary>Special Access per claim: character id → permission mask.</summary>
        private static readonly Dictionary<ulong, Dictionary<ulong, uint>> special = new();
        /// <summary>Names of the characters with Special Access somewhere (Site Management lists them by name).</summary>
        private static readonly Dictionary<ulong, string> specialNames = new();

        /// <summary>
        /// Client permission bits (masks the Site Management levels send: Play Around 0x003, Pillage &amp; Plunder
        /// 0x007, Get Inspired 0x107, Let's Decorate! 0x10F, Ultimate Power 0x11F; owners always 0x11F, client
        /// FUN_143b5b480).
        /// </summary>
        public const uint PermissionUse = 0x01, PermissionPlunder = 0x04, PermissionDecorate = 0x08, PermissionBuild = 0x10,
            PermissionCopy = 0x100, OwnerPermissions = 0x11F;
        private static readonly Dictionary<Player, (double X, double Y, double Z)> pending = new();
        private static long nextId;

        /// <summary>
        /// Loads every build site and its Special Access entries from the database at server start.
        /// </summary>
        public static void Load()
        {
            List<ClaimModel> stored = Db.World.GetClaims();
            var orphans = new HashSet<ulong>();
            lock (sync)
            {
                claims.AddRange(stored);
                var siteIds = stored.Select(c => c.Id).ToHashSet();
                foreach (ClaimPermissionModel p in Db.World.GetClaimPermissions())
                {
                    // Entries of sites removed before 2026-10-18 (Remove left them behind): never given to a new site that
                    // gets the old id (bughunt-build B3); the rows themselves are dropped below.
                    if (!siteIds.Contains(p.ClaimId))
                    {
                        orphans.Add(p.ClaimId);
                        continue;
                    }
                    if (!special.TryGetValue(p.ClaimId, out var map))
                        special[p.ClaimId] = map = new Dictionary<ulong, uint>();
                    map[p.CharacterId] = p.Mask;
                }
                foreach ((ulong id, string name) in Db.Characters.GetCharacterNames(
                    special.Values.SelectMany(m => m.Keys).Distinct()))
                    specialNames[id] = name;
                nextId = stored.Count == 0 ? 1 : (long)stored.Max(c => c.Id);
            }
            if (orphans.Count > 0)
            {
                Db.World.Save(c =>
                    c.ClaimPermission.RemoveRange(c.ClaimPermission.Where(p => orphans.Contains(p.ClaimId))))
                    .ContinueWith(t => log.Error(t.Exception, "Failed to drop the Special Access of removed sites."),
                        System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
                log.Info($"Dropped the Special Access entries of {orphans.Count} removed site(s).");
            }
            GrowToLaunchSize();
            log.Info($"Loaded {stored.Count} claims.");
        }

        /// <summary>
        /// Sites made before the launch size was known (70 × 100 × 70 m) grow to 210 × 180 × 210 m around their centre, as
        /// live's sites grew in March 2016 — unless the bigger box would overlap another site's box (logged, left as is).
        /// </summary>
        private static void GrowToLaunchSize()
        {
            List<ClaimModel> grown = new();
            lock (sync)
            {
                foreach (ClaimModel c in claims)
                {
                    if (c.MaxX - c.MinX >= HalfSize * 2 - 1 && c.MaxY - c.MinY >= HalfHeight * 2 - 1)
                        continue;
                    double cx = (c.MinX + c.MaxX) / 2, cy = (c.MinY + c.MaxY) / 2, cz = (c.MinZ + c.MaxZ) / 2;
                    bool blocked = claims.Any(o => o != c && o.ZoneId == c.ZoneId
                        && cx - HalfSize < o.MaxX && cx + HalfSize > o.MinX && cz - HalfSize < o.MaxZ && cz + HalfSize > o.MinZ
                        && cy - HalfHeight < o.MaxY && cy + HalfHeight > o.MinY);
                    if (blocked)
                    {
                        log.Warn($"Site {c.Id} kept its old size: the launch size would overlap another site.");
                        continue;
                    }
                    (c.MinX, c.MaxX, c.MinY, c.MaxY, c.MinZ, c.MaxZ) =
                        (cx - HalfSize, cx + HalfSize, cy - HalfHeight, cy + HalfHeight, cz - HalfSize, cz + HalfSize);
                    grown.Add(c);
                }
            }
            foreach (ClaimModel c in grown)
            {
                ulong id = c.Id;
                (double a, double b, double d, double e, double f, double g) = (c.MinX, c.MaxX, c.MinY, c.MaxY, c.MinZ, c.MaxZ);
                Db.World.Save(db =>
                {
                    var model = new ClaimModel { Id = id };
                    db.Claim.Attach(model);
                    (model.MinX, model.MaxX, model.MinY, model.MaxY, model.MinZ, model.MaxZ) = (a, b, d, e, f, g);
                    db.MarkModified(model, nameof(model.MinX), nameof(model.MaxX), nameof(model.MinY), nameof(model.MaxY),
                        nameof(model.MinZ), nameof(model.MaxZ));
                });
            }
            if (grown.Count > 0)
                log.Info($"Grew {grown.Count} site(s) to the launch size (210 × 180 × 210 m).");
        }

        // No Build Site Flag is taken or given back. From 14 Jul 2016 (patch notes P6081-P6085; the 0.695 flag text: "no
        // longer required to place Build Sites") sites are slots placed from the Site Management window ("Place this build
        // site", StartClaimPlacementSub); old flags could still be used or simply deleted, so a flag starts placement
        // but is neither needed nor used up, and deleting or losing a site gives no flag back. (0.589 took one flag per
        // site and refused Pioneer landscapes, results 6 / 28: the frozen client-0.589 branch's Claims.UsesFlags.)

        /// <summary>Unhandled claims subs already logged at Info this run.</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<byte, bool> unknownSubs = new();

        /// <summary>
        /// The ClaimsBase requests (u8 sub) that have no model, from the family's fallback
        /// (Network/Handlers/Sites/ClaimsHandler.Other; every sub the server handles has its model and handler, SubmitContestEntry
        /// 0x41 and SetAdvetureMode 0x43 included): the subs the server does not handle, counted unanswered and logged once
        /// per sub at Info.
        /// </summary>
        public static void HandleRequest(Player session, byte sub, byte[] body)
        {
            switch (sub)
            {
                default:
                    Network.OpcodeStats.Unanswered("Claims 0xF9", sub);
                    // Once per sub at Info. (The six 0xE3 in the dev world's opcode_stats were PlayerEnteredClaim 0x63 as
                    // the 15 Oct 2026 gateway translation renumbered it, 0x80 | 0x63, before this class handled it: OPEN-LEADS
                    // L202. No 0.695 client builder sends 0xE3.)
                    if (unknownSubs.TryAdd(sub, true))
                        log.Info($"Unhandled claims request 0x{sub:X2} from {session.CharacterName}: {BitConverter.ToString(body, 0, Math.Min(body.Length, 64))}");
                    else
                        log.Debug($"Unhandled claims request 0x{sub:X2}: {BitConverter.ToString(body)}");
                    break;
            }
        }

        /// <summary>How far (m) outside a site a player may stand when their client reports entering it (ours).</summary>
        private const float EnterMargin = 4f;

        /// <summary>Is a local-space point inside the site's box grown by <paramref name="margin"/> metres?</summary>
        private static bool Near(uint zone, Vector3 local, ulong claimId, float margin)
        {
            var p = TerrainEdits.ToGlobal(local);
            double m = margin * 10;   // the boxes are in global decimetres
            lock (sync)
                return claims.Any(c => c.Id == claimId && c.ZoneId == zone && p.X >= c.MinX - m && p.X <= c.MaxX + m
                    && p.Y >= c.MinY - m && p.Y <= c.MaxY + m && p.Z >= c.MinZ - m && p.Z <= c.MaxZ + m);
        }

        /// <summary>
        /// A 0.695 client says it walked onto a site. Trusted only when the server agrees the player stands on it (the
        /// client may send it for a site whose record arrived first); then the visit counts (Build Site Tourist, the
        /// visit achievements: once per site a day, deduplicated with the position check of 0.589 clients, which never
        /// send it). Nothing is answered. Reward-chest lockout notices hook in here once chests exist (TASKS 3.11).
        /// </summary>
        public static void Entered(Player player, ulong claim)
        {
            Player session = player;
            // The server's position can be one movement update behind the client's when it crosses the border, so a
            // report for a site within EnterMargin of that position is trusted too (agent-e3-platform.md §1).
            if (ClaimAt(session.ZoneId, session.Position) != claim && !Near(session.ZoneId, session.Position, claim, EnterMargin))
            {
                log.Debug($"{session.CharacterName} reports entering site {claim}, but stands elsewhere: ignored.");
                return;
            }
            DailyGoals.Moved(session, session.Position);
            // Reward chests: the site-level lockout notice "ClaimPlayerLoot.ChestsYouCantLoot" (L33; spec U1).
            RewardChests.Entered(session, claim);
        }

        /// <summary>
        /// Removes build sites whose owner hasn't been in the world for their timer (<see cref="SiteUpkeep.DaysOf"/>;
        /// checked hourly): packed, and the owner mailed (<see cref="SiteContents.Pack"/>).
        /// </summary>
        public static void Update()
        {
            if (!modesRestored)
                RestoreModes();
            DateTime now = GameClock.UtcNow;
            if (now < nextExpiryCheck)
                return;
            nextExpiryCheck = now + ExpiryCheckInterval;
            List<ClaimModel> all;
            lock (sync)
                all = claims.ToList();
            if (all.Count == 0)
                return;
            HashSet<ulong> online = PlayerManager.Snapshot().Select(p => p.PlayerGuid).ToHashSet();
            Dictionary<ulong, DateTime?> lastOnline = Db.Characters
                .GetLastOnline(all.Select(c => c.OwnerGuid));
            // Time each absent owner has left: their timer minus the time since they were last in the world.
            var left = new Dictionary<ulong, (TimeSpan Left, DateTime Seen)>();
            foreach (ulong owner in all.Select(c => c.OwnerGuid).Distinct())
                if (!online.Contains(owner) && lastOnline.TryGetValue(owner, out DateTime? last) && last is DateTime seen)
                {
                    DateTime utc = DateTime.SpecifyKind(seen, DateTimeKind.Utc);
                    left[owner] = (TimeSpan.FromDays(SiteUpkeep.DaysOf(owner)) - (now - utc), utc);
                }
            foreach (var (owner, (remaining, seen)) in left)
                if (remaining > TimeSpan.Zero && remaining <= SiteUpkeep.WarningTime)
                {
                    string name = Db.Characters.GetCharacterById(owner).GetAwaiter().GetResult()?.Name ?? "";
                    SiteUpkeep.MailWarning(owner, name, seen);
                }
            List<ClaimModel> expired = all.Where(c => left.TryGetValue(c.OwnerGuid, out var l) && l.Left < TimeSpan.Zero).ToList();
            if (expired.Count == 0)
                return;
            // A lapsed site's design is saved from the terrain before it is reverted: with a remote Environment Server away
            // (terrain-service.md §6) that waits for the next hourly check rather than saving an empty design.
            if (!Terrain.EnvironmentServer.Instance.Available)
            {
                log.Warn($"{expired.Count} lapsed site(s) wait: the Environment Server is unreachable.");
                return;
            }
            Remove(expired, "upkeep expired");
            foreach (ClaimModel claim in expired)
                SiteContents.Pack(claim);
        }

        private static readonly Dictionary<Player, DateTime> lastLostNotice = new();

        /// <summary>
        /// RequestClaimManagmentData (0x1C), the Site Management window opened: its rows (ClaimManagmentData 8 and
        /// UpkeepManagmentData 0xA), and the goal for opening it.
        /// </summary>
        public static void OpenManagement(Player player)
        {
            Player session = player;
            SendManagementData(session);
            SendUpkeepData(session);
            Achievements.Progress(session, Achievements.OpenSiteManagement);
        }

        /// <summary>
        /// RequestPropExclusionArea (0x35): RecievePropExclusionArea (0x11) with no areas (<see cref="ClaimsRecievePropExclusionArea"/>).
        /// </summary>
        public static void SendPropExclusionAreas(Player player) => player.Send(new ClaimsRecievePropExclusionArea());

        /// <summary>
        /// ClaimInfoUpdate kinds (sub 5, client FUN_142d1ff50): the site's game / the site was deleted / its time settings /
        /// its music changed; 0.695 adds 0x17, the Play Mode Rules mask (FUN_142da2840 +0x288 → claim entry +0x380).
        /// 5 = the Default Access masks changed, 6 = one player's Special Access changed (0.695 FUN_142dbecb0 case 4).
        /// </summary>
        private const uint InfoTags = 4, InfoPermissions = 5, InfoPlayerAccess = 6, InfoGame = 0x11, InfoMode = 0x13,
            InfoDeleted = 0x14, InfoTime = 0x15, InfoMusic = 0x16, InfoAdventureFlags = 0x17;
        /// <summary>
        /// Sites in Play mode (F5); everything else is in Edit mode. The owner's choice is saved on the site
        /// (ClaimModel.PlayMode) and restored on the first tick after a restart (<see cref="RestoreModes"/>); Adventure
        /// rounds switch it without saving.
        /// </summary>
        private static readonly HashSet<ulong> playing = new();

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<(ulong, bool), long> typingStamps = new();
        private static readonly TimeSpan TypingPause = TimeSpan.FromSeconds(1.5);

        /// <summary>
        /// Drops a half-finished placement when the player leaves.
        /// </summary>
        public static void Forget(Player session)
        {
            lock (sync)
                pending.Remove(session);
        }
    }
}
