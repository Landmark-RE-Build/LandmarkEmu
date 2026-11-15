// Pathing.Tiles.cs: part of the partial class Pathing (main file: Pathing.cs).
//
// The walkable column grid: column and tile keys, finding or requesting a tile, the outposts' ruin grids, building a
// tile on the background thread (cave columns from Sight, surface columns from the generated ground), and the floor
// lookups inside a column.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Pathing
    {
        // ---- keys and columns ---------------------------------------------------------------------------------------

        private static int ColumnOf(float v) => (int)MathF.Floor(v / Cell);
        private static float CentreOf(int column) => (column + 0.5f) * Cell;

        private static long Key(uint zone, Mode mode, int tx, int tz)
            => ((long)(zone & 0x7FFF) << 49) | ((long)mode << 48) | ((long)(tx & 0xFFFFFF) << 24) | (long)(tz & 0xFFFFFF);

        private static (uint Zone, Mode Mode, int Tx, int Tz) Unkey(long key)
            => ((uint)((ulong)key >> 49), (Mode)((key >> 48) & 1), ((int)((key >> 24) & 0xFFFFFF) << 8) >> 8, ((int)(key & 0xFFFFFF) << 8) >> 8);

        /// <summary>
        /// The tile holding a column. World thread (<paramref name="build"/> false): only a built tile; a missing one is
        /// requested and false returned. Worker (<paramref name="build"/> true): built on the spot when missing.
        /// </summary>
        private static bool Get(uint zone, Mode mode, int ix, int iz, bool build, out Tile tile, out int column)
        {
            int tx = ix >> 4, tz = iz >> 4;
            column = (ix & (TileColumns - 1)) + TileColumns * (iz & (TileColumns - 1));
            long key = Key(zone, mode, tx, tz);
            if (tiles.TryGetValue(key, out tile))
            {
                tile.LastUsed = GameClock.TickCount64;
                return true;
            }
            if (!build)
            {
                RequestTile(key, zone);
                return false;
            }
            int gen = Volatile.Read(ref generation);
            tile = BuildTile(zone, mode, tx, tz);
            if (Volatile.Read(ref generation) == gen)
                tiles[key] = tile;
            pendingTiles.TryRemove(key, out _);
            return true;
        }

        private static void RequestTile(long key, uint zone)
        {
            if (Volatile.Read(ref queued) >= MaxQueue || !pendingTiles.TryAdd(key, 0))
                return;
            EnsureRuins(zone);
            Enqueue(key);
        }

        /// <summary>World thread: the landscape's outpost snapshot exists before any job for it runs.</summary>
        private static void EnsureRuins(uint zone)
        {
            if (!ruinsByZone.ContainsKey(zone))
                ruinsByZone[zone] = Sight.Footprints(zone);
        }

        [ThreadStatic] private static List<(float Lo, float Hi)> columnAir;

        /// <summary>
        /// Worker: one tile's columns (cave: Sight's air spans; surface: the generated ground height), with the edited-voxel
        /// grids and prop obstacles of the build sites (and dug outposts, caves only) that cover the tile laid over them
        /// (<see cref="SiteLayer"/>, OPEN-LEADS L133).
        /// </summary>
        private static Tile BuildTile(uint zone, Mode mode, int tx, int tz)
        {
            long started = GameClock.GetTimestamp();
            var start = new int[TileColumns * TileColumns + 1];
            var floors = new List<short>();
            var ceilings = new List<short>();
            List<(float Lo, float Hi)> air = columnAir ??= new List<(float, float)>();
            Sight.Footprint[] ruins = mode == Mode.Cave ? ruinsByZone.GetValueOrDefault(zone) : null;
            // The site layers meeting this tile (a handful at most), their grids as one list for Sight.
            float size = TileColumns * Cell, x0 = tx * size, z0 = tz * size;
            SiteLayer[] layers = siteLayers.GetValueOrDefault(zone)?.Where(l => (mode == Mode.Cave || !l.CaveOnly)
                && l.Min.X < x0 + size && l.Max.X > x0 && l.Min.Z < z0 + size && l.Max.Z > z0).ToArray();
            if (layers is { Length: 0 })
                layers = null;
            Sight.Footprint[] grids = layers?.Where(l => l.Grid != null).Select(l => l.Grid).ToArray();
            for (int cz = 0; cz < TileColumns; cz++)
                for (int cx = 0; cx < TileColumns; cx++)
                {
                    start[cx + TileColumns * cz] = floors.Count;
                    int ix = tx * TileColumns + cx, iz = tz * TileColumns + cz;
                    float x = CentreOf(ix), z = CentreOf(iz);
                    if (mode == Mode.Surface)
                    {
                        if (TerrainHeights.HeightAt(x, z, zone) is not float h)
                            continue;
                        if (layers == null)
                        {
                            floors.Add(Dm(h));
                            ceilings.Add(short.MaxValue);
                            continue;
                        }
                        // On a site: the generated ground (solid below, open sky above) under the site's edits.
                        air.Clear();
                        air.Add((h, float.PositiveInfinity));
                    }
                    else
                        Sight.ColumnAir(zone, x, z, ruins, air);
                    if (layers != null)
                    {
                        Sight.ApplyFootprints(grids, x, z, air);
                        foreach (SiteLayer l in layers)
                            if (l.Obstacles != null && l.Obstacles.TryGetValue(ColumnKey(ix, iz), out List<(float Lo, float Hi)> blocked))
                                foreach ((float lo, float hi) in blocked)
                                    SubtractSpan(air, lo, hi);
                    }
                    foreach ((float lo, float hi) in air)
                        if (hi - lo >= Clearance && floors.Count - start[cx + TileColumns * cz] < 255)
                        {
                            floors.Add(Dm(lo));
                            ceilings.Add(float.IsPositiveInfinity(hi) ? short.MaxValue : Dm(hi));
                        }
                }
            start[^1] = floors.Count;
            long elapsed = GameClock.GetTimestamp() - started;
            Interlocked.Increment(ref tileBuilds);
            Interlocked.Add(ref tileTicks, elapsed);
            Max(ref tileMax, elapsed);
            Min(ref tileMin, elapsed);
            return new Tile { Start = start, Floor = floors.ToArray(), Ceiling = ceilings.ToArray(), LastUsed = GameClock.TickCount64 };
        }

        private static short Dm(float metres) => (short)Math.Clamp(MathF.Round(metres * 10f), -32767f, 32767f);
        private static float FloorOf(Tile t, int column, int k) => t.Floor[t.Start[column] + k] / 10f;
        private static float CeilingOf(Tile t, int column, int k) => t.Ceiling[t.Start[column] + k] / 10f;
        private static int Count(Tile t, int column) => t.Start[column + 1] - t.Start[column];

        /// <summary>The floor nearest a height within <paramref name="reach"/>, or −1.</summary>
        private static int NearestFloor(Tile t, int column, float y, float reach)
        {
            int best = -1;
            float bestD = reach;
            for (int k = 0; k < Count(t, column); k++)
            {
                float d = MathF.Abs(FloorOf(t, column, k) - y);
                if (d <= bestD)
                {
                    best = k;
                    bestD = d;
                }
            }
            return best;
        }

        /// <summary>A floor one can step onto from a floor at <paramref name="y"/> under <paramref name="ceiling"/>, or −1.</summary>
        private static int PassableFloor(Tile t, int column, float y, float ceiling)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int k = 0; k < Count(t, column); k++)
            {
                float f = FloorOf(t, column, k), d = MathF.Abs(f - y);
                if (d > MaxClimb || MathF.Min(ceiling, CeilingOf(t, column, k)) - MathF.Max(y, f) < Clearance)
                    continue;
                if (d < bestD)
                {
                    best = k;
                    bestD = d;
                }
            }
            return best;
        }

        /// <summary>A goal's floor: the highest at most <see cref="GoalAbove"/> above it and <see cref="GoalBelow"/> below, or −1.</summary>
        private static int GoalFloor(Tile t, int column, float y)
        {
            int best = -1;
            for (int k = 0; k < Count(t, column); k++)
            {
                float f = FloorOf(t, column, k);
                if (f <= y + GoalAbove && f >= y - GoalBelow)
                    best = k;
            }
            return best;
        }
    }
}
