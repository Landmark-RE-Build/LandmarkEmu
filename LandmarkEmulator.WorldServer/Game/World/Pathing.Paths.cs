// Pathing.Paths.cs: part of the partial class Pathing (main file: Pathing.cs).
//
// Path queries: the request queue and the background worker, the A* search over (column, floor) nodes, and thinning the
// waypoints with straight lines.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Pathing
    {
        // ---- path queries -------------------------------------------------------------------------------------------

        /// <summary>A path query; filled by the background thread, read by the world thread once <see cref="Done"/>.</summary>
        public sealed class PathRequest
        {
            public uint Zone;
            public Mode Mode;
            public Vector3 From, To;
            public DateTime Created;
            public volatile bool Done;
            /// <summary>Waypoints after the start (floor heights); empty or null = no way forward found.</summary>
            public List<Vector3> Points;
            /// <summary>The goal itself was reached; false = the path ends at the nearest point found (partial).</summary>
            public bool Reached;
            public int Nodes;
        }

        /// <summary>World thread: queues a path query (null when the queue is full: try again later).</summary>
        public static PathRequest RequestPath(uint zone, Mode mode, Vector3 from, Vector3 to)
        {
            zone = Norm(zone);
            if (Volatile.Read(ref queued) >= MaxQueue)
            {
                Interlocked.Increment(ref pathsRefused);
                return null;
            }
            EnsureRuins(zone);
            var request = new PathRequest { Zone = zone, Mode = mode, From = from, To = to, Created = GameClock.UtcNow };
            Enqueue(request);
            return request;
        }

        private static void Enqueue(object job)
        {
            if (worker == null)
                lock (startLock)
                    if (worker == null)
                    {
                        worker = new Thread(Run) { IsBackground = true, Name = "Pathing", Priority = ThreadPriority.BelowNormal };
                        worker.Start();
                    }
            Interlocked.Increment(ref queued);
            jobs.Enqueue(job);
            signal.Set();
        }

        private static DateTime lastFailure;

        /// <summary>The background thread: tile builds and path queries in order, then the cache trimmed.</summary>
        private static void Run()
        {
            while (true)
            {
                signal.WaitOne(1000);
                while (jobs.TryDequeue(out object job))
                {
                    Interlocked.Decrement(ref queued);
                    try
                    {
                        if (job is long key)
                        {
                            (uint zone, Mode mode, int tx, int tz) = Unkey(key);
                            Get(zone, mode, tx * TileColumns, tz * TileColumns, true, out _, out _);
                        }
                        else if (job is PathRequest request)
                            Solve(request);
                    }
                    catch (Exception e)
                    {
                        if (DateTime.UtcNow - lastFailure > TimeSpan.FromMinutes(1))
                        {
                            lastFailure = DateTime.UtcNow;
                            log.Error(e, "Pathing job failed.");
                        }
                        if (job is PathRequest failed)
                            failed.Done = true;
                        if (job is long failedKey)
                            pendingTiles.TryRemove(failedKey, out _);
                    }
                    Interlocked.Increment(ref completedLifetime);
                }
                Trim();
            }
        }

        /// <summary>Drops the least recently used tenth of the tiles once over <see cref="MaxTiles"/>.</summary>
        private static void Trim()
        {
            if (tiles.Count <= MaxTiles)
                return;
            foreach (long key in tiles.OrderBy(p => p.Value.LastUsed).Take(tiles.Count - MaxTiles * 9 / 10).Select(p => p.Key).ToList())
                tiles.TryRemove(key, out _);
        }

        private struct Node
        {
            public int Ix, Iz;
            public float Y, Ceiling, G;
            public int Parent;
            public bool Closed;
        }

        private static float Octile(int dx, int dz)
        {
            dx = Math.Abs(dx);
            dz = Math.Abs(dz);
            return (Math.Max(dx, dz) + 0.41421356f * Math.Min(dx, dz)) * Cell;
        }

        private static void Solve(PathRequest r)
        {
            long started = GameClock.GetTimestamp();
            try
            {
                r.Points = Search(r, out r.Reached, out r.Nodes);
            }
            finally
            {
                long elapsed = GameClock.GetTimestamp() - started;
                Interlocked.Increment(ref pathQueries);
                Interlocked.Add(ref pathTicks, elapsed);
                Interlocked.Add(ref pathNodes, r.Nodes);
                Max(ref pathMax, elapsed);
                Min(ref pathMin, elapsed);
                if (r.Points == null || r.Points.Count == 0)
                    Interlocked.Increment(ref pathsNone);
                else if (r.Reached)
                    Interlocked.Increment(ref pathsReached);
                else
                    Interlocked.Increment(ref pathsPartial);
                r.Done = true;
            }
        }

        /// <summary>
        /// A* over (column, floor): from the requester's floor (or, standing in a wall per the data, the nearest neighbour
        /// column's) towards the goal's floor; when the goal can't be reached within the budget, to the node nearest it.
        /// </summary>
        private static List<Vector3> Search(PathRequest r, out bool reached, out int expanded)
        {
            reached = false;
            expanded = 0;
            uint zone = r.Zone;
            Mode mode = r.Mode;
            int sx = ColumnOf(r.From.X), sz = ColumnOf(r.From.Z), gx = ColumnOf(r.To.X), gz = ColumnOf(r.To.Z);
            float startY = 0f, startCeiling = 0f;
            int startK = 0;
            bool found = false;
            foreach ((int dx, int dz) in new[] { (0, 0) }.Concat(Directions))
            {
                Get(zone, mode, sx + dx, sz + dz, true, out Tile t, out int column);
                int k = NearestFloor(t, column, r.From.Y, StartReach);
                if (k < 0)
                    continue;
                sx += dx;
                sz += dz;
                startK = k;
                startY = FloorOf(t, column, k);
                startCeiling = CeilingOf(t, column, k);
                found = true;
                break;
            }
            if (!found)
                return null;
            Get(zone, mode, gx, gz, true, out Tile goalTile, out int goalColumn);
            int goalK = GoalFloor(goalTile, goalColumn, r.To.Y);
            float goalY = goalK >= 0 ? FloorOf(goalTile, goalColumn, goalK) : r.To.Y;

            // The search box: within MaxSearchRadius of the start, and within half the way plus 24 m of the middle of the two
            // ends (a near goal is searched near the straight line; a goal too far away gets a partial path towards it).
            int startReach = (int)(MaxSearchRadius / Cell), midReach = (int)((Octile(gx - sx, gz - sz) / 2f + 24f) / Cell);
            int mx = (sx + gx) / 2, mz = (sz + gz) / 2;
            var nodes = new List<Node> { new() { Ix = sx, Iz = sz, Y = startY, Ceiling = startCeiling, Parent = -1 } };
            var index = new Dictionary<long, int> { [NodeId(sx, sz, startK)] = 0 };
            var open = new PriorityQueue<int, float>();
            open.Enqueue(0, Octile(gx - sx, gz - sz));
            int best = 0;
            float bestH = float.MaxValue;
            while (open.TryDequeue(out int i, out _))
            {
                Node n = nodes[i];
                if (n.Closed)
                    continue;
                n.Closed = true;
                nodes[i] = n;
                if (++expanded > MaxNodes)
                    break;
                float h = Octile(gx - n.Ix, gz - n.Iz) + MathF.Abs(n.Y - goalY);
                if (h < bestH)
                {
                    best = i;
                    bestH = h;
                }
                if (n.Ix == gx && n.Iz == gz && goalK >= 0 && MathF.Abs(n.Y - goalY) <= MaxClimb)
                {
                    reached = true;
                    best = i;
                    break;
                }
                foreach ((int dx, int dz) in Directions)
                {
                    int nx = n.Ix + dx, nz = n.Iz + dz;
                    if (Math.Abs(nx - sx) > startReach || Math.Abs(nz - sz) > startReach
                        || Math.Abs(nx - mx) > midReach || Math.Abs(nz - mz) > midReach)
                        continue;
                    Get(zone, mode, nx, nz, true, out Tile nt, out int ncolumn);
                    int nk = PassableFloor(nt, ncolumn, n.Y, n.Ceiling);
                    if (nk < 0)
                        continue;
                    bool diagonal = dx != 0 && dz != 0;
                    if (diagonal)
                    {
                        Get(zone, mode, nx, n.Iz, true, out Tile at, out int acolumn);
                        Get(zone, mode, n.Ix, nz, true, out Tile bt, out int bcolumn);
                        if (PassableFloor(at, acolumn, n.Y, n.Ceiling) < 0 || PassableFloor(bt, bcolumn, n.Y, n.Ceiling) < 0)
                            continue;
                    }
                    float ny = FloorOf(nt, ncolumn, nk);
                    float g = n.G + (diagonal ? 1.41421356f : 1f) * Cell + MathF.Abs(ny - n.Y) * 0.5f;
                    long id = NodeId(nx, nz, nk);
                    if (index.TryGetValue(id, out int j))
                    {
                        Node old = nodes[j];
                        if (old.Closed || old.G <= g)
                            continue;
                        old.G = g;
                        old.Parent = i;
                        nodes[j] = old;
                    }
                    else
                    {
                        j = nodes.Count;
                        nodes.Add(new Node { Ix = nx, Iz = nz, Y = ny, Ceiling = CeilingOf(nt, ncolumn, nk), G = g, Parent = i });
                        index[id] = j;
                    }
                    open.Enqueue(j, g + Octile(gx - nx, gz - nz));
                }
            }
            if (best == 0)
                return new List<Vector3>();
            var cells = new List<Vector3>();
            for (int i = best; i != -1; i = nodes[i].Parent)
                cells.Add(new Vector3(CentreOf(nodes[i].Ix), nodes[i].Y, CentreOf(nodes[i].Iz)));
            cells.Reverse();
            return Thin(zone, mode, r.From, cells);
        }

        private static long NodeId(int ix, int iz, int k) => ((long)(ix & 0xFFFFFF) << 32) | ((long)(iz & 0xFFFFFF) << 8) | (long)(k & 0xFF);

        /// <summary>
        /// Keeps only the waypoints a straight walk can't skip: from each point, the farthest of the next
        /// <see cref="SmoothLookahead"/> column centres in a clear line. The start column itself is left out.
        /// </summary>
        private static List<Vector3> Thin(uint zone, Mode mode, Vector3 from, List<Vector3> cells)
        {
            var points = new List<Vector3>();
            Vector3 at = from;
            int i = 0;
            while (i < cells.Count - 1)
            {
                int next = i + 1;
                for (int j = Math.Min(cells.Count - 1, i + SmoothLookahead); j > i + 1; j--)
                    if (LineCore(zone, mode, at, cells[j], build: true) == LineResult.Clear)
                    {
                        next = j;
                        break;
                    }
                points.Add(cells[next]);
                at = cells[next];
                i = next;
            }
            return points;
        }
    }
}
