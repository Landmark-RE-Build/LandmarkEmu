// Pathing.Monitor.cs: part of the partial class Pathing (main file: Pathing.cs).
//
// Outpost changes (dropping the tiles under a newly stamped outpost), the admin monitor's page-32 numbers, the dev
// explain line, and the statistics helpers.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Pathing
    {
        // ---- outposts, monitor, dev -----------------------------------------------------------------------------------

        /// <summary>
        /// World thread (Outposts, when an outpost goes live or leaves its cavern for another ruin): the landscape's ruin
        /// snapshot is taken again and the cave tiles under the outposts that are new since the last one, or gone, are
        /// dropped (built again on next need).
        /// </summary>
        public static void OutpostsChanged(uint zone)
        {
            zone = Norm(zone);
            Sight.Footprint[] now = Sight.Footprints(zone);
            Sight.Footprint[] before = ruinsByZone.GetValueOrDefault(zone) ?? Array.Empty<Sight.Footprint>();
            ruinsByZone[zone] = now;
            var known = before.Select(f => f.Corner).ToHashSet();
            var still = now.Select(f => f.Corner).ToHashSet();
            float size = TileColumns * Cell;
            Interlocked.Increment(ref generation);
            foreach (Sight.Footprint f in now.Where(f => !known.Contains(f.Corner)).Concat(before.Where(f => !still.Contains(f.Corner))))
                for (int tx = (int)MathF.Floor(f.Min.X / size); tx <= (int)MathF.Floor(f.Max.X / size); tx++)
                    for (int tz = (int)MathF.Floor(f.Min.Z / size); tz <= (int)MathF.Floor(f.Max.Z / size); tz++)
                        tiles.TryRemove(Key(zone, Mode.Cave, tx, tz), out _);
        }

        /// <summary>
        /// The page-32 numbers (admin monitor, /admin/monitor "Pathing Information - Zone"). Field meanings are ours [I]:
        /// NavMeshCells = tiles cached; PendingStitchSections = tiles waiting to be built; Characters = creatures with a path
        /// or a query (<paramref name="characters"/>); DynamicSilhouettes / AvoidanceObstacles = 0 (no moving obstacles);
        /// NavMeshJobsRemaining = jobs queued; NavMeshJobsCompletedThisFrame = jobs done per second since the last look;
        /// NavMeshJobsCompletedLifetime = all jobs done. Plus our timing table (tile builds, path queries).
        /// </summary>
        public static object Monitor(int characters)
        {
            long now = GameClock.GetTimestamp(), done = Interlocked.Read(ref completedLifetime);
            double seconds = lastMonitorAt == 0 ? 0 : (now - lastMonitorAt) / (double)Stopwatch.Frequency;
            double perSecond = seconds > 0 ? (done - lastCompleted) / seconds : 0;
            lastMonitorAt = now;
            lastCompleted = done;
            double Us(long ticks) => Math.Round(ticks * 1_000_000.0 / Stopwatch.Frequency, 1);
            long tb = Interlocked.Read(ref tileBuilds), pq = Interlocked.Read(ref pathQueries);
            long bytes = tiles.Values.Sum(t => (long)t.Start.Length * 4 + t.Floor.Length * 4L + 48);
            return new
            {
                enabled = Enabled,
                hasData = tb > 0 || pq > 0,
                navMeshCells = tiles.Count,
                pendingStitchSections = pendingTiles.Count,
                characters,
                dynamicSilhouettes = 0,
                avoidanceObstacles = 0,
                navMeshJobsRemaining = Math.Max(0, Volatile.Read(ref queued)),
                navMeshJobsCompletedThisFrame = Math.Round(perSecond, 1),
                navMeshJobsCompletedLifetime = done,
                tileKb = bytes / 1024,
                maxTiles = MaxTiles,
                sites = SiteMonitor(),
                paths = new
                {
                    queries = pq,
                    reached = Interlocked.Read(ref pathsReached),
                    partial = Interlocked.Read(ref pathsPartial),
                    none = Interlocked.Read(ref pathsNone),
                    refused = Interlocked.Read(ref pathsRefused),
                    avgNodes = pq > 0 ? Interlocked.Read(ref pathNodes) / pq : 0
                },
                timings = new[]
                {
                    new { name = "tile build", count = tb, avgUs = tb > 0 ? Us(Interlocked.Read(ref tileTicks) / tb) : 0,
                        minUs = tb > 0 ? Us(Interlocked.Read(ref tileMin)) : 0, maxUs = Us(Interlocked.Read(ref tileMax)) },
                    new { name = "path query", count = pq, avgUs = pq > 0 ? Us(Interlocked.Read(ref pathTicks) / pq) : 0,
                        minUs = pq > 0 ? Us(Interlocked.Read(ref pathMin)) : 0, maxUs = Us(Interlocked.Read(ref pathMax)) }
                }
            };
        }

        /// <summary>Dev command "pathing": the floors of the column at a point, and the cache state.</summary>
        public static string Explain(uint zone, Mode mode, Vector3 at)
        {
            zone = Norm(zone);
            int ix = ColumnOf(at.X), iz = ColumnOf(at.Z);
            string column;
            if (!Get(zone, mode, ix, iz, false, out Tile t, out int c))
                column = "tile not built yet (requested)";
            else
            {
                var floors = Enumerable.Range(0, Count(t, c)).Select(k => $"{FloorOf(t, c, k):0.0}..{(t.Ceiling[t.Start[c] + k] == short.MaxValue ? "sky" : CeilingOf(t, c, k).ToString("0.0"))}");
                column = $"floors (floor..ceiling m) [{string.Join(", ", floors)}]";
            }
            return $"{mode} column ({ix}, {iz}) on landscape {zone}: {column}; {tiles.Count} tiles cached, {pendingTiles.Count} pending, "
                + $"{Math.Max(0, Volatile.Read(ref queued))} jobs queued, {Interlocked.Read(ref pathQueries)} paths "
                + $"({Interlocked.Read(ref pathsReached)} reached, {Interlocked.Read(ref pathsPartial)} partial, {Interlocked.Read(ref pathsNone)} none); "
                + $"pathing {(Enabled ? "on" : "off")}";
        }

        private static void Max(ref long target, long value)
        {
            long seen;
            while (value > (seen = Interlocked.Read(ref target)) && Interlocked.CompareExchange(ref target, value, seen) != seen)
            {
            }
        }

        private static void Min(ref long target, long value)
        {
            long seen;
            while (value < (seen = Interlocked.Read(ref target)) && Interlocked.CompareExchange(ref target, value, seen) != seen)
            {
            }
        }
    }
}
