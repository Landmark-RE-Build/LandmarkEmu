// Pathing.Sites.cs: part of the partial class Pathing (main file: Pathing.cs).
//
// Build sites and dug outposts: one coarse solidity grid per site from the Environment Server plus the placed props'
// footprints, rebuilt in the background when cells change or the site is dug, and its monitor and explain lines.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Pathing
    {
        // ---- build sites and dug outposts (OPEN-LEADS L133, trace/0695/agent-leads4.md B1) ----------------------------
        //
        // Live creatures walked around what players built: props, large trees most of all, got a much smaller collision
        // area so creatures path past them more easily (7 Jun 2016, P5781 [P]: props
        // blocked them), and 2016 players saw NPCs walk along the outer walls to the next pathing node, found a 45°
        // doorway had to be as wide as a straight one, and saw pathing stop after repainting the floor under a path
        // (forum 56713, agent-leads2-d2.md L133 [P behaviour]). How live's server mesh did it is not
        // in the client (L132), so the mechanism is ours [I]:
        //  - a site's edited voxels come from the Environment Server as a coarse solidity grid (IEnvironmentServer.SolidityOf:
        //    1.2 m columns × 0.4 m rows, Sight.AddRuin's rule) and are laid over the walkable columns the way the outposts' ruin grids are
        //    laid over the caves (Sight.ApplyFootprints): written solid = rock, written air = a dug hole, unwritten = the
        //    generated ground;
        //  - placed props with a path-block radius (Models.txt PATH_BLOCK_RADIUS / OFFSET, ModelFootprints) block the
        //    columns within that radius (× the prop's scale) from the prop's base to Clearance above it, so a creature can't
        //    stand in or step onto them; creature spawners, Linking Areas, game markers and moving platforms / docks don't
        //    block;
        //  - built lazily: on the first step of a story creature on the site (in the background; until it is there the
        //    creature steps straight, as before), then again 2 s after the last voxel or prop change on the site (one rebuild
        //    for a builder's burst of edits; a material-only change rebuilds too: live broke there, ours just rebuilds); a site
        //    no story creature walked on for 10 minutes is forgotten;
        //  - optional cheap extra: a Chaos Cavern outpost players dig into gets the same grid of its box (the digging layer
        //    over the stamped ruin), for the cavern creatures (caves only), forgotten 30 minutes after its last change (the
        //    holes heal after 20).
        // No network traffic: all server-internal (one Environment Server call per rebuild, nothing to the clients).
        // Setting SitePathing (WorldServer.json / Docker SITE_PATHING, default on); off = story creatures step straight.

        /// <summary>Most site / outpost grids kept (least recently used dropped first; a fully built site is ~3.4 MB, most far less).</summary>
        private const int MaxSites = 16;
        /// <summary>A prop's blocking radius is capped here (m): Models.txt's largest trees are ~16 m.</summary>
        private const float MaxObstacleRadius = 16f;
        /// <summary>Outpost entries' ids (never a claim id: those are database row ids).</summary>
        private const ulong OutpostBit = 1UL << 63;

        private static bool? sitesEnabled;

        /// <summary>Setting SitePathing (default on = live); the dev command "sitepathing on|off" switches it until the restart.</summary>
        public static bool SitesEnabled
        {
            get => sitesEnabled ??= WorldConfig.Current?.SitePathing ?? true;
            set
            {
                sitesEnabled = value;
                if (!value)
                    lock (siteLock)
                        foreach (SiteNav nav in siteNavs.Values.ToList())
                            RemoveSite(nav);
            }
        }

        /// <summary>A placed prop that blocks creature paths: footprint centre (local), radius (m, scaled) and base height.</summary>
        public readonly record struct Obstacle(ulong Guid, Vector3 Centre, float Radius, float Base);

        /// <summary>One site's (or dug outpost's) state. Fields under <see cref="siteLock"/>.</summary>
        private sealed class SiteNav
        {
            public (uint Zone, ulong Id) Key;
            /// <summary>The claim's own landscape id (the stores' and Props' key); <see cref="Key"/> holds the normalised one.</summary>
            public uint StoreZone;
            public bool Outpost, HasBox;
            public VoxelBox Box;
            public Vector3 Min, Max;
            public Sight.Footprint Grid;
            public List<Obstacle> Obstacles = new();
            public Dictionary<long, List<(float Lo, float Hi)>> ObstacleMap;
            public long PropSignature;
            /// <summary>Ready: a grid was built once (it is laid over the tiles). Building: a build is in flight.</summary>
            public volatile bool Ready;
            public bool Building, VoxelsDirty, PropsDirty, Removed;
            public DateTime ChangedAt = DateTime.MinValue, PropsChangedAt = DateTime.MinValue, LastUsed, RetryAt, NextPropCheck;
            public string LastReport = "not built yet";
        }

        /// <summary>What the tile builds read: one immutable layer per ready site (replaced whole on every change).</summary>
        private sealed class SiteLayer
        {
            public Sight.Footprint Grid;
            public Dictionary<long, List<(float Lo, float Hi)>> Obstacles;
            public Vector3 Min, Max;
            public bool CaveOnly;
        }

        private static int siteBuildsInFlight;
        private static long siteBuilds, siteBuildTicks, siteBuildFailures;
        private static DateTime nextSiteUpdate, lastSiteFailureLog;

        private static long ColumnKey(int ix, int iz) => ((long)ix << 32) ^ (uint)iz;

        /// <summary>
        /// World thread (Creatures.NavMode, every step of a story creature): is the site's grid built, so the creature may
        /// path on it? The first ask registers the site (built in the background by <see cref="UpdateSites"/>); until it is
        /// ready the answer is false and the creature steps straight, as before.
        /// </summary>
        public static bool SiteReady(uint zone, ulong claimId)
        {
            if (!Enabled || !SitesEnabled || claimId == 0)
                return false;
            var key = (Norm(zone), claimId);
            lock (siteLock)
            {
                if (siteNavs.TryGetValue(key, out SiteNav nav))
                {
                    nav.LastUsed = GameClock.UtcNow;
                    return nav.Ready;
                }
                MakeRoom();
                siteNavs[key] = new SiteNav { Key = key, StoreZone = zone, LastUsed = GameClock.UtcNow, VoxelsDirty = true };
                log.Info($"Site pathing: site {claimId} on landscape {key.Item1} registered (first story creature step); grid follows.");
                return false;
            }
        }

        /// <summary>Under siteLock: drops the least recently used entry when <see cref="MaxSites"/> are held.</summary>
        private static void MakeRoom()
        {
            if (siteNavs.Count < MaxSites)
                return;
            SiteNav oldest = siteNavs.Values.OrderBy(n => n.Outpost ? n.ChangedAt : n.LastUsed).First();
            RemoveSite(oldest);
        }

        /// <summary>Under siteLock: forgets an entry, its layer and the tiles under it.</summary>
        private static void RemoveSite(SiteNav nav)
        {
            siteNavs.Remove(nav.Key);
            nav.Removed = true;
            if (nav.Ready)
            {
                nav.Ready = false;
                Publish(nav.Key.Zone, nav);
            }
        }

        /// <summary>
        /// World thread (ZoneTerrain.Broadcast: every edit, undo, paste, heal tool, dig, blast, Linking Area destroy / heal,
        /// site revert, terrain heal and another zone's edits pass there): the sites and dug outposts whose box meets one of
        /// the cells are due a rebuild <see cref="SiteDebounce"/> after the last change.
        /// </summary>
        public static void CellsChanged(uint zone, IReadOnlyCollection<ulong> cells)
        {
            if (cells.Count == 0)
                return;
            zone = Norm(zone);
            lock (siteLock)
            {
                if (siteNavs.Count == 0)
                    return;
                DateTime now = GameClock.UtcNow;
                foreach (SiteNav nav in siteNavs.Values)
                {
                    if (nav.Key.Zone != zone || !nav.HasBox)
                        continue;
                    foreach (ulong cell in cells)
                    {
                        (Vector3 min, Vector3 max) = TerrainStore.LocalBounds(cell);
                        if (min.X > nav.Max.X || max.X < nav.Min.X || min.Y > nav.Max.Y || max.Y < nav.Min.Y || min.Z > nav.Max.Z || max.Z < nav.Min.Z)
                            continue;
                        nav.VoxelsDirty = true;
                        nav.ChangedAt = now;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// World thread (Abilities.Mine, after its broadcast): digging (or dynamite) in a Chaos Cavern outpost's box gives the
        /// outpost a grid of its own, so its creatures see the holes (the optional step of spec B1; caves only).
        /// </summary>
        public static void Dug(uint zone, IReadOnlyCollection<ulong> cells)
        {
            if (!Enabled || !SitesEnabled || cells.Count == 0 || !CavePieces.HasData(zone))
                return;
            uint key = Norm(zone);
            EnsureRuins(key);
            Sight.Footprint[] ruins = ruinsByZone.GetValueOrDefault(key);
            if (ruins == null || ruins.Length == 0)
                return;
            DateTime now = GameClock.UtcNow;
            var origin = TerrainStore.ZoneOrigin;
            lock (siteLock)
                foreach (Sight.Footprint f in ruins)
                {
                    bool meets = false;
                    foreach (ulong cell in cells)
                    {
                        (Vector3 min, Vector3 max) = TerrainStore.LocalBounds(cell);
                        if (min.X <= f.Max.X && max.X >= f.Min.X && min.Y <= f.Max.Y && max.Y >= f.Min.Y && min.Z <= f.Max.Z && max.Z >= f.Min.Z)
                        {
                            meets = true;
                            break;
                        }
                    }
                    if (!meets)
                        continue;
                    ulong id = OutpostBit | ((ulong)(f.Corner.X & 0xFFFFF) << 40) | ((ulong)(f.Corner.Y & 0xFFFFF) << 20) | (ulong)(f.Corner.Z & 0xFFFFF);
                    if (!siteNavs.TryGetValue((key, id), out SiteNav nav))
                    {
                        MakeRoom();
                        siteNavs[(key, id)] = nav = new SiteNav
                        {
                            Key = (key, id), StoreZone = zone, Outpost = true, HasBox = true, Min = f.Min, Max = f.Max,
                            Box = new VoxelBox(f.Min.X * 10.0 + origin.X, f.Min.Y * 10.0 + origin.Y, f.Min.Z * 10.0 + origin.Z,
                                f.Max.X * 10.0 + origin.X, f.Max.Y * 10.0 + origin.Y, f.Max.Z * 10.0 + origin.Z),
                            LastUsed = now
                        };
                        log.Info($"Site pathing: outpost at voxel {f.Corner} on landscape {key} dug into; its grid follows.");
                    }
                    nav.VoxelsDirty = true;
                    nav.ChangedAt = now;
                }
        }

        /// <summary>
        /// World tick: resolves new sites' boxes, notices prop changes (once a second per site), starts the debounced
        /// rebuilds (one at a time, on a pool thread: the Environment Server call may wait for a remote service) and forgets
        /// idle entries.
        /// </summary>
        public static void UpdateSites()
        {
            DateTime now = GameClock.UtcNow;
            if (now < nextSiteUpdate)
                return;
            nextSiteUpdate = now + SiteUpdateInterval;
            List<SiteNav> navs;
            lock (siteLock)
            {
                if (siteNavs.Count == 0)
                    return;
                navs = siteNavs.Values.ToList();
            }
            foreach (SiteNav nav in navs)
            {
                // The site box and the props (Claims / Props locks: taken outside siteLock).
                ClaimModel claim = null;
                if (!nav.Outpost && !nav.HasBox && (claim = Claims.Get(nav.Key.Id)) == null)
                {
                    lock (siteLock)
                        RemoveSite(nav);
                    continue;
                }
                List<Obstacle> obstacles = null;
                if (!nav.Outpost && now >= nav.NextPropCheck)
                {
                    nav.NextPropCheck = now + PropCheckInterval;
                    Vector3 min = nav.HasBox ? nav.Min : Local(claim.MinX, claim.MinY, claim.MinZ),
                        max = nav.HasBox ? nav.Max : Local(claim.MaxX, claim.MaxY, claim.MaxZ);
                    obstacles = Props.PathObstaclesIn(nav.StoreZone, min, max);
                }
                lock (siteLock)
                {
                    if (nav.Removed)
                        continue;
                    if (claim != null)
                    {
                        nav.Box = new VoxelBox(claim.MinX, claim.MinY, claim.MinZ, claim.MaxX, claim.MaxY, claim.MaxZ);
                        nav.Min = Local(claim.MinX, claim.MinY, claim.MinZ);
                        nav.Max = Local(claim.MaxX, claim.MaxY, claim.MaxZ);
                        nav.HasBox = true;
                    }
                    if (nav.Outpost ? now - nav.ChangedAt > OutpostIdle : now - nav.LastUsed > SiteIdle)
                    {
                        log.Info($"Site pathing: {Name(nav)} forgotten (idle).");
                        RemoveSite(nav);
                        continue;
                    }
                    if (obstacles != null)
                    {
                        long signature = Signature(obstacles);
                        if (signature != nav.PropSignature)
                        {
                            nav.PropSignature = signature;
                            nav.Obstacles = obstacles;
                            nav.PropsDirty = true;
                            nav.PropsChangedAt = now;
                        }
                    }
                    // A voxel change: the Environment Server is asked again (the props come along).
                    if (nav.VoxelsDirty && !nav.Building && now >= nav.RetryAt && Volatile.Read(ref siteBuildsInFlight) == 0
                        && (!nav.Ready || now - nav.ChangedAt >= SiteDebounce))
                    {
                        StartBuild(nav, now);
                        continue;
                    }
                    // Props only: the obstacles are laid again over the grid already held (no service call).
                    if (nav.PropsDirty && nav.Ready && !nav.Building && !nav.VoxelsDirty && now - nav.PropsChangedAt >= SiteDebounce)
                    {
                        nav.PropsDirty = false;
                        nav.ObstacleMap = ObstacleMap(nav.Obstacles);
                        nav.LastReport = $"{nav.Obstacles.Count} prop obstacle(s) laid again at {now:HH:mm:ss} (props changed)";
                        log.Info($"Site pathing: {Name(nav)}: {nav.LastReport}.");
                        Publish(nav.Key.Zone, nav);
                    }
                }
            }
        }

        private static string Name(SiteNav nav) => nav.Outpost ? $"outpost {nav.Key.Id & ~OutpostBit:X} on {nav.Key.Zone}" : $"site {nav.Key.Id} on {nav.Key.Zone}";

        private static Vector3 Local(double gx, double gy, double gz) => TerrainEdits.ToLocal(gx, gy, gz);

        private static long Signature(List<Obstacle> obstacles)
        {
            long h = obstacles.Count;
            foreach (Obstacle o in obstacles)
                h = h * 31 + HashCode.Combine(o.Guid, MathF.Round(o.Centre.X * 10), MathF.Round(o.Centre.Z * 10), MathF.Round(o.Base * 10),
                    MathF.Round(o.Radius * 10));
            return h;
        }

        /// <summary>Under siteLock, world thread: the Environment Server call on a pool thread; the result is published there.</summary>
        private static void StartBuild(SiteNav nav, DateTime now)
        {
            nav.Building = true;
            nav.VoxelsDirty = false;
            nav.PropsDirty = false;
            bool first = !nav.Ready;
            DateTime changed = nav.ChangedAt;
            VoxelBox box = nav.Box;
            uint zone = nav.StoreZone;
            List<Obstacle> obstacles = nav.Obstacles;
            Interlocked.Increment(ref siteBuildsInFlight);
            System.Threading.Tasks.Task.Run(() =>
            {
                long started = GameClock.GetTimestamp();
                SolidityGrid grid = null;
                try
                {
                    grid = EnvironmentServer.Instance?.SolidityOf(zone, box);
                }
                catch (Exception e)
                {
                    log.Error(e, $"Site pathing: {Name(nav)}: solidity grid failed.");
                }
                long elapsed = GameClock.GetTimestamp() - started;
                Dictionary<long, List<(float Lo, float Hi)>> map = grid != null ? ObstacleMap(obstacles) : null;
                lock (siteLock)
                {
                    nav.Building = false;
                    if (grid == null)
                    {
                        // Service away (or failed): keep what is laid now, ask again later.
                        nav.VoxelsDirty = true;
                        nav.RetryAt = GameClock.UtcNow + SiteRetry;
                        Interlocked.Increment(ref siteBuildFailures);
                        if (DateTime.UtcNow - lastSiteFailureLog > TimeSpan.FromMinutes(1))
                        {
                            lastSiteFailureLog = DateTime.UtcNow;
                            log.Warn($"Site pathing: {Name(nav)}: no solidity grid from the Environment Server; trying again in {SiteRetry.TotalSeconds:0} s.");
                        }
                    }
                    else if (!nav.Removed)
                    {
                        nav.Grid = Sight.Footprint.FromSite(grid);
                        nav.ObstacleMap = map;
                        if (!ReferenceEquals(obstacles, nav.Obstacles))
                            nav.PropsDirty = true;   // props changed while it was built: laid again after the debounce
                        nav.Ready = true;
                        Interlocked.Increment(ref siteBuilds);
                        Interlocked.Add(ref siteBuildTicks, elapsed);
                        nav.LastReport = $"grid {grid.NX}×{grid.NY}×{grid.NZ} blocks from {grid.Cells} stored cell(s): {grid.WrittenBlocks} written, "
                            + $"{grid.SolidBlocks} solid; {obstacles.Count} prop obstacle(s); built in {elapsed * 1000.0 / Stopwatch.Frequency:0} ms "
                            + $"at {GameClock.UtcNow:HH:mm:ss} ({(first ? "first build" : $"rebuild {(GameClock.UtcNow - changed).TotalSeconds:0.0} s after the last change")})";
                        log.Info($"Site pathing: {Name(nav)}: {nav.LastReport}.");
                        Publish(nav.Key.Zone, nav);
                    }
                }
                Interlocked.Decrement(ref siteBuildsInFlight);
            });
        }

        /// <summary>
        /// The columns each obstacle blocks: those whose centre lies within its radius of the footprint centre (its own column
        /// always), from its base to <see cref="Clearance"/> above it.
        /// </summary>
        private static Dictionary<long, List<(float Lo, float Hi)>> ObstacleMap(List<Obstacle> obstacles)
        {
            if (obstacles == null || obstacles.Count == 0)
                return null;
            var map = new Dictionary<long, List<(float Lo, float Hi)>>();
            void Add(int ix, int iz, float lo, float hi)
            {
                long key = ColumnKey(ix, iz);
                if (!map.TryGetValue(key, out var list))
                    map[key] = list = new List<(float, float)>();
                list.Add((lo, hi));
            }
            foreach (Obstacle o in obstacles)
            {
                float r = Math.Min(o.Radius, MaxObstacleRadius), lo = o.Base, hi = o.Base + Clearance;
                int cx = ColumnOf(o.Centre.X), cz = ColumnOf(o.Centre.Z), reach = (int)MathF.Ceiling(r / Cell);
                Add(cx, cz, lo, hi);
                for (int ix = cx - reach; ix <= cx + reach; ix++)
                    for (int iz = cz - reach; iz <= cz + reach; iz++)
                    {
                        if (ix == cx && iz == cz)
                            continue;
                        float dx = CentreOf(ix) - o.Centre.X, dz = CentreOf(iz) - o.Centre.Z;
                        if (dx * dx + dz * dz <= r * r)
                            Add(ix, iz, lo, hi);
                    }
            }
            return map;
        }

        /// <summary>
        /// Under siteLock: the landscape's layer list again from its ready entries, and the tiles under the changed one
        /// dropped (built again on next need, with the new layer).
        /// </summary>
        private static void Publish(uint zone, SiteNav changed)
        {
            siteLayers[zone] = siteNavs.Values.Where(n => n.Key.Zone == zone && n.Ready && n.HasBox)
                .Select(n => new SiteLayer { Grid = n.Grid, Obstacles = n.ObstacleMap, Min = n.Min, Max = n.Max, CaveOnly = n.Outpost })
                .ToArray();
            Interlocked.Increment(ref generation);
            float size = TileColumns * Cell;
            for (int tx = (int)MathF.Floor(changed.Min.X / size); tx <= (int)MathF.Floor(changed.Max.X / size); tx++)
                for (int tz = (int)MathF.Floor(changed.Min.Z / size); tz <= (int)MathF.Floor(changed.Max.Z / size); tz++)
                {
                    tiles.TryRemove(Key(zone, Mode.Cave, tx, tz), out _);
                    tiles.TryRemove(Key(zone, Mode.Surface, tx, tz), out _);
                }
        }

        /// <summary>Removes [lo, hi) from sorted, separate spans (local metres).</summary>
        private static void SubtractSpan(List<(float Lo, float Hi)> spans, float lo, float hi)
        {
            for (int i = 0; i < spans.Count; i++)
            {
                (float a, float b) = spans[i];
                if (b <= lo || a >= hi)
                    continue;
                spans.RemoveAt(i);
                if (b > hi)
                    spans.Insert(i, (hi, b));
                if (a < lo)
                    spans.Insert(i, (a, lo));
                i += (a < lo ? 1 : 0) + (b > hi ? 1 : 0) - 1;
            }
        }

        /// <summary>The admin monitor's site-grid numbers (ours): grids held / ready, builds, failures, average build time.</summary>
        private static object SiteMonitor()
        {
            int held, ready;
            lock (siteLock)
            {
                held = siteNavs.Count;
                ready = siteNavs.Values.Count(n => n.Ready);
            }
            long builds = Interlocked.Read(ref siteBuilds);
            return new
            {
                enabled = SitesEnabled,
                held,
                ready,
                builds,
                failures = Interlocked.Read(ref siteBuildFailures),
                avgMs = builds > 0 ? Math.Round(Interlocked.Read(ref siteBuildTicks) * 1000.0 / Stopwatch.Frequency / builds, 1) : 0
            };
        }

        /// <summary>Dev "sitepathing" / "pathing": one line per site or dug outpost held.</summary>
        public static List<string> ExplainSites()
        {
            lock (siteLock)
                return siteNavs.Values.Select(n => $"{Name(n)}: {(n.Ready ? "ready" : "not ready")}{(n.Building ? ", building" : "")}"
                    + $"{(n.VoxelsDirty ? ", voxels changed" : "")}{(n.PropsDirty ? ", props changed" : "")}; {n.LastReport}").ToList();
        }

        /// <summary>Dev: the state of one site for a creature line.</summary>
        public static string SiteState(uint zone, ulong claimId)
        {
            lock (siteLock)
                return siteNavs.TryGetValue((Norm(zone), claimId), out SiteNav n)
                    ? $"site {claimId} grid {(n.Ready ? "ready" : "not ready")}{(n.Building ? " (building)" : "")}"
                    : $"site {claimId} not registered";
        }
    }
}
