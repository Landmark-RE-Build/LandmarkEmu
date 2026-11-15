// TerrainLod.Refresh.cs: part of the partial class TerrainLod (main file: TerrainLod.cs).
//
// Building the coarse copies: the start-up build of every landscape, the 5 s background check that waits for a layer's
// edits to go quiet, the refresh of only the copies that read changed cells (in chunks on worker threads) and the build
// of one copy from its children.

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainLod
    {
        /// <summary>
        /// Builds the copies of every landscape with edits (server start, in the background). Player building (layer 1)
        /// and digging (layer 2) first, the world stamps (layer 0: outposts, ruins, the Spire; by far the most cells) last.
        /// </summary>
        public static void BuildAll()
        {
            if (!Enabled)
                return;
            running = Task.Run(() =>
            {
                List<uint> zones = TerrainEdits.Zones();
                foreach (uint layer in new[] { TerrainEdits.BuildLayer, TerrainEdits.DigLayer, TerrainEdits.PoiLayer })
                    foreach (uint zone in zones)
                        Refresh(zone, layer, all: true);
            });
        }

        private static bool Same(Dictionary<ulong, uint> a, Dictionary<ulong, uint> b)
            => a.Count == b.Count && a.All(v => b.TryGetValue(v.Key, out uint other) && other == v.Value);

        /// <summary>
        /// World tick: every few seconds, (landscape, layer) pairs whose edits differ from what the copies were built
        /// from and have not moved for <see cref="Quiet"/> get a background refresh.
        /// </summary>
        public static void Update()
        {
            DateTime now = GameClock.UtcNow;
            if (!Enabled || now < nextCheck || running is { IsCompleted: false })
                return;
            nextCheck = now + CheckEvery;
            // No cell version moved since the last look and nothing was left to build: skip the copy of every version.
            long stamp = TerrainEdits.ChangeStamp;
            if (stamp == lookedAtStamp && !pending)
                return;
            lookedAtStamp = stamp;
            bool waiting = false;
            var due = new List<(uint Zone, uint Layer)>();
            foreach (uint zone in TerrainEdits.Zones())
                for (uint layer = 0; layer < TerrainEdits.LayerCount; layer++)
                {
                    Dictionary<ulong, uint> versions = TerrainEdits.Versions(zone, layer);
                    lock (sync)
                    {
                        if (!lastLook.TryGetValue((zone, layer), out var look) || !Same(look.Versions, versions))
                            lastLook[(zone, layer)] = look = (versions, now);
                        var from = built.TryGetValue((zone, layer), out var b) ? b : null;
                        if (from == null ? versions.Count > 0 : !Same(from, versions))
                        {
                            // Changed and not built yet: look again next time even if nothing else moves.
                            waiting = true;
                            if (now - look.Moved >= Quiet)
                                due.Add((zone, layer));
                        }
                    }
                }
            pending = waiting;
            if (due.Count > 0)
                running = Task.Run(() =>
                {
                    foreach ((uint zone, uint layer) in due)
                        Refresh(zone, layer, all: false);
                });
        }

        /// <summary>
        /// Tests: forgets a landscape's copies and builds them again as a server start does (<see cref="BuildAll"/>; the
        /// copies are not saved anywhere).
        /// </summary>
        internal static void RebuildAsAtStart(uint zone)
        {
            lock (sync)
                for (uint layer = 0; layer < TerrainEdits.LayerCount; layer++)
                {
                    cells.Remove((zone, layer));
                    built.Remove((zone, layer));
                    lastLook.Remove((zone, layer));
                }
            foreach (uint layer in new[] { TerrainEdits.BuildLayer, TerrainEdits.DigLayer, TerrainEdits.PoiLayer })
                Refresh(zone, layer, all: true);
        }

        /// <summary>Dev "lodbuild": refreshes a landscape now (changed copies only, players told).</summary>
        public static void RefreshNow(uint zone)
        {
            for (uint layer = 0; layer < TerrainEdits.LayerCount; layer++)
                Refresh(zone, layer, all: false);
        }

        /// <summary>
        /// What one refresh did (log line; tests): parents built, copies that changed, child-level cells read, wall time,
        /// and the time spent in <see cref="UpdateBlockLod"/> summed over the workers.
        /// </summary>
        internal readonly record struct RefreshStats(int Built, int Changed, int Loads, long Milliseconds, long BuildMilliseconds);

        /// <summary>The last refresh's numbers (tests).</summary>
        internal static RefreshStats LastRefresh { get; private set; }

        /// <summary>
        /// Rebuilds the copies that read the level-2 cells of one layer that changed since the last build (all of them
        /// with <paramref name="all"/>) and tells the players on the landscape which copies changed. A copy that comes
        /// out byte-identical keeps its version (no note, no fetch) and does not dirty the level above: a parent is
        /// rebuilt when any cell it reads changed (<see cref="Readers"/>), and most of those only touch it at the edge.
        /// </summary>
        private static void Refresh(uint zone, uint layer, bool all)
        {
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                Dictionary<ulong, uint> versions = TerrainEdits.Versions(zone, layer);
                Dictionary<ulong, uint> before;
                lock (sync)
                    before = !all && built.TryGetValue((zone, layer), out var b) ? b : new Dictionary<ulong, uint>();
                var dirty = new HashSet<ulong>();
                foreach ((ulong id, uint version) in versions)
                    if (all || !before.TryGetValue(id, out uint old) || old != version)
                        dirty.UnionWith(Readers(id));
                foreach (ulong id in before.Keys)
                    if (!versions.ContainsKey(id))
                        dirty.UnionWith(Readers(id));

                var changedCopies = new List<(ulong Cell, uint Version)>();
                int builtCount = 0, loads = 0;
                long buildTicks = 0;
                var workers = new List<Worker>();
                for (uint level = 3; level <= TopLevel(layer) && dirty.Count > 0; level++)
                {
                    var next = new HashSet<ulong>();
                    // The level below: the level-2 overlays, or the copies of the previous pass.
                    uint childLevel = level - 1;
                    Func<ulong, bool> exists;
                    Func<ulong, BlockData, bool> fill;
                    if (childLevel == TerrainEdits.Level)
                    {
                        exists = versions.ContainsKey;
                        fill = (id, into) => TerrainEdits.CopyCell(zone, id, layer, into);
                    }
                    else
                    {
                        exists = id =>
                        {
                            lock (sync)
                                return Of(zone, layer).TryGetValue(id, out Copy copy) && !copy.Empty;
                        };
                        fill = (id, into) =>
                        {
                            Copy copy;
                            lock (sync)
                                Of(zone, layer).TryGetValue(id, out copy);
                            if (copy == null || copy.Empty)
                                return false;
                            into.Load(copy.Saved);
                            return true;
                        };
                    }
                    // Morton order keeps the cells around consecutive parents in a worker's cache; each worker takes runs
                    // of ChunkSize parents.
                    ulong[] order = dirty.OrderBy(Morton).ToArray();
                    int threads = Math.Clamp((order.Length + ChunkSize - 1) / ChunkSize, 1, Math.Max(1, Workers));
                    while (workers.Count < threads)
                        workers.Add(new Worker());
                    int nextChunk = -1;
                    void Work(Worker w)
                    {
                        w.Cache.Reset(exists, fill);
                        for (int c; (c = System.Threading.Interlocked.Increment(ref nextChunk)) * ChunkSize < order.Length;)
                            for (int k = c * ChunkSize; k < Math.Min(order.Length, (c + 1) * ChunkSize); k++)
                                BuildCopy(zone, layer, level, order[k], versions, w, next, changedCopies);
                    }
                    if (threads == 1)
                        Work(workers[0]);
                    else
                    {
                        var started = workers.Take(threads).Select(w => new System.Threading.Thread(() =>
                        {
                            try
                            {
                                Work(w);
                            }
                            catch (Exception e)
                            {
                                w.Failure = e;
                            }
                        })
                        { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "TerrainLod" }).ToList();
                        started.ForEach(t => t.Start());
                        started.ForEach(t => t.Join());
                        if (workers.Find(w => w.Failure != null) is Worker failed)
                            throw new AggregateException(failed.Failure);
                    }
                    dirty = next;
                }
                foreach (Worker w in workers)
                {
                    builtCount += w.Built;
                    loads += w.Cache.Loads;
                    buildTicks += w.BuildTicks;
                }
                lock (sync)
                    built[(zone, layer)] = versions;
                if (!all)
                    CopiesChanged?.Invoke(zone, layer, changedCopies);
                long buildMs = buildTicks * 1000 / System.Diagnostics.Stopwatch.Frequency;
                LastRefresh = new RefreshStats(builtCount, changedCopies.Count, loads, watch.ElapsedMilliseconds, buildMs);
                if (changedCopies.Count > 0)
                    log.Info($"Terrain LOD, landscape {zone} layer {layer}: {changedCopies.Count} coarse cell(s) updated "
                        + $"({builtCount} built from {loads} cells read, {watch.ElapsedMilliseconds} ms; building {buildMs} ms "
                        + $"on {workers.Count} thread(s)).");
            }
            catch (Exception e)
            {
                log.Error(e, $"Terrain LOD refresh failed for landscape {zone} layer {layer}.");
            }
        }

        /// <summary>Parents a worker takes at a time (consecutive in Morton order).</summary>
        private const int ChunkSize = 32;

        /// <summary>One refresh thread's buffers, kept for the whole refresh.</summary>
        private sealed class Worker
        {
            public readonly Scratch Scratch = new();
            public readonly BlockCache Cache = new();
            /// <summary>The parent block, cleared before each build (only its compact and blob forms are kept).</summary>
            public readonly BlockData Parent = new();
            public int Built;
            public long BuildTicks;
            public Exception Failure;
        }

        /// <summary>
        /// Rebuilds one coarse copy and stores it when it changed: a copy that comes out byte-identical keeps its version
        /// and adds nothing to <paramref name="next"/>. Thread-safe (the store, <paramref name="next"/> and
        /// <paramref name="changedCopies"/> are written under <see cref="sync"/>).
        /// </summary>
        private static void BuildCopy(uint zone, uint layer, uint level, ulong id, Dictionary<ulong, uint> versions, Worker w,
            HashSet<ulong> next, List<(ulong Cell, uint Version)> changedCopies)
        {
            // The captured live store already has its own copy of this cell (home continent): it is the one in the
            // manifest, so ours must not answer for it.
            if (zone == TerrainStore.HomeContinent && TerrainStore.Get(id) != null)
                return;
            uint childLevel = level - 1;
            bool anyChild = false;
            foreach (ulong child in Children(id))
            {
                if (childLevel == TerrainEdits.Level)
                {
                    if (!versions.ContainsKey(child))
                        continue;
                }
                else
                    lock (sync)
                    {
                        if (!Of(zone, layer).TryGetValue(child, out Copy copy) || copy.Empty)
                            continue;
                    }
                anyChild = true;
            }
            BlockData blocks = w.Parent;
            bool hasVoxels = false;
            if (anyChild)
            {
                Array.Clear(blocks.Flags);
                Array.Clear(blocks.Materials);
                Array.Clear(blocks.Offsets);
                long start = GameClock.GetTimestamp();
                UpdateBlockLod(id, Grid(id, w.Cache), blocks, w.Scratch);
                w.BuildTicks += GameClock.GetTimestamp() - start;
                w.Built++;
                hasVoxels = Array.FindIndex(blocks.Flags, f => f != 0) >= 0;
            }
            byte[] saved = hasVoxels ? blocks.Save(System.IO.Compression.CompressionLevel.Fastest) : EmptySaved.Value;
            Copy old;
            lock (sync)
                Of(zone, layer).TryGetValue(id, out old);
            // Unchanged (a neighbour's edit that did not reach this copy, or nothing there before or now).
            if (old == null ? !hasVoxels : old.Saved.AsSpan().SequenceEqual(saved))
                return;
            byte[] blob = hasVoxels ? blocks.ToLayerBlob() : EmptyBlob.Value;
            lock (sync)
            {
                var store = Of(zone, layer);
                store.TryGetValue(id, out old);
                if (level < TopLevel(layer))
                    next.UnionWith(Readers(id));
                if (!hasVoxels)
                {
                    // Nothing left: an empty layer at a new version puts the generated ground back.
                    old.Blob = blob;
                    old.Saved = saved;
                    old.Empty = true;
                    old.Version = ContentVersion(saved, old.Version);
                    changedCopies.Add((id, old.Version));
                    return;
                }
                // From the content: the same bytes give the same version after any restart (VersionTag).
                uint version = ContentVersion(saved, old?.Version ?? 0);
                store[id] = new Copy { Blob = blob, Saved = saved, Version = version };
                changedCopies.Add((id, version));
            }
        }
    }
}
