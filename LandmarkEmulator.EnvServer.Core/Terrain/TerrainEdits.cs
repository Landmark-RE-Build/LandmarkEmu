namespace LandmarkEmulator.EnvServer.Terrain
{
    /// <summary>
    /// Player changes to the terrain, kept as voxel overlays per level-2 cell (16 m, 40³ voxels of 0.4 m). Clients
    /// composite the overlay over the terrain they generate themselves and mesh it, so the server never needs the
    /// whole world: only what players changed. A voxel with material 0 is air (mined away).
    /// <para>Voxel index order (verified in game): y fastest, then x, then z.</para>
    /// </summary>
    public static partial class TerrainEdits
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public const uint Level = 2;
        /// <summary>Cell edge and voxel edge in world units (dm).</summary>
        public const double CellSize = 160, VoxelSize = CellSize / BlockData.Size;
        /// <summary>
        /// Block layers, as the client names them (FUN_143bb4ef0) and as the live manifest used them: 0 "Cell Poi" -
        /// server world stamps (Spire, outposts); 1 "Cell Permanent" - player building on build sites (the client
        /// commits its own edits of a level-2 cell into layer level - 1 = 1, FUN_143f5d2c0, and caches them there);
        /// 2 "Cell Timed Persistent" - digging outside build sites, which heals (with the ore veins under it);
        /// 3 "Cell Transient" - unused. A CellsUpdate carries every layer of a cell; a layer it leaves out keeps the
        /// client's old copy, so all three are always sent (empty where the server has nothing).
        /// </summary>
        public const uint PoiLayer = 0, BuildLayer = 1, DigLayer = 2;
        public const uint LayerCount = 3;

        /// <summary>
        /// The store key of a cell's layer: the cell id with the layer in bits 56-57 (unused by level-2+ cell ids:
        /// x needs 18 bits, ending at bit 53; TerrainStore.Decode masks them out). Layer 0 keys equal the cell id, so
        /// files saved before layers load as layer 0.
        /// </summary>
        public static ulong Key(ulong cell, uint layer) => cell | ((ulong)layer << 56);
        public static ulong CellOf(ulong key) => key & ~(3UL << 56);
        public static uint LayerOf(ulong key) => (uint)(key >> 56) & 3;

        /// <summary>
        /// One edited cell. Expanded, a cell is 384 KB (flags, u16 materials, 3-byte offsets for 40³ voxels); most are
        /// nearly empty and compress to a few KB. So a cell is kept compact (<see cref="BlockData.Save"/>'s zlib form)
        /// and expanded only when touched (<see cref="Blocks"/>); <see cref="CompactIdle"/> packs cells again once they
        /// have been idle for <see cref="IdleBeforeCompact"/>, and keeps at most <see cref="MaxExpanded"/> expanded.
        /// A saved cell idle for <see cref="IdleBeforeSpill"/> also drops its compact bytes (<see cref="Spill"/>): its
        /// file has them, and the next use reads them back. Every access happens under <see cref="sync"/>.
        /// </summary>
        private class Overlay
        {
            private BlockData blocks;
            private byte[] packed;
            /// <summary>Out of memory (<see cref="Spill"/>): the voxels are read back from <see cref="Pack"/> at <see cref="Stored"/>.</summary>
            private bool spilled;

            /// <summary>The cell's voxels, expanded on first use since it was last compacted (or spilled).</summary>
            public BlockData Blocks
            {
                get
                {
                    if (blocks == null)
                    {
                        blocks = new BlockData();
                        if (packed == null && spilled)
                            packed = ReadSpilled();
                        spilled = false;
                        if (packed != null)
                            blocks.Load(packed);
                        packed = null;
                        lock (resident)
                        {
                            packedCells.Remove(this);
                            expandedCells.Add(this);
                        }
                    }
                    LastUse = GameClock.TickCount64;   // cheap: read per voxel in the edit loops
                    return blocks;
                }
            }

            public bool Expanded => blocks != null;
            /// <summary>When the cell was last touched (GameClock.TickCount64, ms).</summary>
            public long LastUse { get; private set; }

            /// <summary>Back to the compact form (Fastest zlib; the files keep the Optimal one).</summary>
            public void Compact()
            {
                if (blocks == null)
                    return;
                packed = blocks.Save(System.IO.Compression.CompressionLevel.Fastest);
                blocks = null;
                lock (resident)
                {
                    expandedCells.Remove(this);
                    packedCells.Add(this);
                }
            }

            /// <summary>A cell straight from its saved form (stays compact until used; idle from now).</summary>
            public static Overlay FromSaved(byte[] saved)
            {
                var overlay = new Overlay { packed = saved, LastUse = GameClock.TickCount64 };
                if (saved != null)
                    lock (resident)
                        packedCells.Add(overlay);
                return overlay;
            }

            /// <summary>
            /// Its landscape's cell pack holds what memory holds as of the last save (<see cref="Pack"/> at
            /// <see cref="Stored"/>): set when loaded and when <see cref="Flush"/> has appended it; cleared when the cell was
            /// dropped. Spilling also waits <see cref="SavedBeforeSpill"/> after the last save, so an append still in
            /// progress is never relied on.
            /// </summary>
            public bool OnDisk { get; set; }
            public CellPack Pack { get; set; }
            public CellPack.Entry Stored { get; set; }

            /// <summary>A cell as its pack holds it, not read yet (read on first use).</summary>
            public static Overlay FromPack(CellPack pack, CellPack.Entry entry) => new()
            {
                Pack = pack, Stored = entry, spilled = true, OnDisk = true, Version = entry.Version, LastEdit = entry.Saved,
                LastUse = GameClock.TickCount64
            };

            /// <summary>Drops the compact bytes of a saved cell; its pack record holds the same voxels.</summary>
            public void Spill()
            {
                if (blocks != null || packed == null || Dirty || !OnDisk || Pack == null)
                    return;
                packed = null;
                spilled = true;
                lock (resident)
                    packedCells.Remove(this);
            }

            /// <summary>The voxels of a spilled cell from its pack record (an unreadable record reads as an empty cell).</summary>
            private byte[] ReadSpilled()
            {
                try
                {
                    return Pack.Read(Stored);
                }
                catch (Exception e) when (e is IOException or ObjectDisposedException)
                {
                    log.Warn($"Spilled terrain cell at {Stored.Offset} unreadable ({e.Message}): read as empty.");
                    return null;
                }
            }

            /// <summary>
            /// The compact (saved) form without expanding the cell: the in-memory copy, or a spilled cell's pack record
            /// (read, not kept); null when expanded (read <see cref="Blocks"/> instead) or unreadable. Under the store's lock.
            /// </summary>
            public byte[] SavedBytes() => blocks != null ? null : packed ?? (spilled ? ReadSpilled() : null);

            public bool Spilled => spilled;
            public int CompactBytes => packed?.Length ?? 0;
            private uint version;

            /// <summary>Bumps <see cref="ChangeStamp"/> on every change, so <see cref="TerrainLod"/> knows when to look.</summary>
            public uint Version
            {
                get => version;
                set
                {
                    version = value;
                    System.Threading.Interlocked.Increment(ref changeStamp);
                }
            }

            /// <summary>
            /// Changed since its last save. Set only by <see cref="SetDirty"/> (through TerrainEdits.MarkDirty / ClearDirty),
            /// which keeps the <see cref="dirty"/> index in step: a cell flagged without the index would never be saved.
            /// </summary>
            public bool Dirty { get; private set; }

            /// <summary>Flags the cell and updates <see cref="dirty"/> together (caller holds <see cref="sync"/>).</summary>
            public void SetDirty(uint zone, ulong key, bool value)
            {
                Dirty = value;
                if (value)
                    dirty.Add((zone, key));
                else
                    dirty.Remove((zone, key));
            }
            /// <summary>When the cell last changed (set when it is saved; at load, the file's time).</summary>
            public DateTime LastEdit { get; set; } = GameClock.UtcNow;
        }

        private static readonly object sync = new();
        /// <summary>
        /// Overlays per landscape (StaticZoneData zone id). The home continent's are saved in the TerrainEdits folder
        /// itself (as before landscapes), other landscapes' in TerrainEdits/&lt;zone&gt;/.
        /// </summary>
        private static readonly Dictionary<uint, Dictionary<ulong, Overlay>> stores = new();
        /// <summary>
        /// Keys of overlays with <see cref="Overlay.Dirty"/> set. <see cref="Flush"/> walks this instead of every cell
        /// (hundreds of thousands of outpost stamps would otherwise cost a full core every tick while idle).
        /// </summary>
        private static readonly HashSet<(uint Zone, ulong Key)> dirty = new();

        /// <summary>
        /// Cells held expanded / held compact in memory (kept by <see cref="Overlay"/> itself, under <see cref="resident"/>):
        /// <see cref="CompactNow"/> and <see cref="SpillIdle"/> walk these instead of every cell every 5 s.
        /// </summary>
        private static readonly HashSet<Overlay> expandedCells = new(), packedCells = new();
        private static readonly object resident = new();

        /// <summary>
        /// Bumped by every cell <see cref="Overlay.Version"/> change. <see cref="TerrainLod"/> compares its copies' versions
        /// with every cell only when this moved (it used to build a new dictionary of every cell's version every 5 s).
        /// </summary>
        private static long changeStamp;

        /// <summary>See <see cref="changeStamp"/>.</summary>
        internal static long ChangeStamp => System.Threading.Interlocked.Read(ref changeStamp);

        /// <summary>
        /// Per landscape: its layer-0 (world stamp) keys, for the heal sweep in <see cref="Regenerate"/>, and the store's
        /// cell count they were taken at. Cells are never removed from a store, so a count that moved means new cells
        /// (edits, a restart's load, the layer move) and the list is taken again; the sweep cannot miss one.
        /// </summary>
        private static readonly Dictionary<uint, (int Count, List<ulong> Keys)> poiKeys = new();

        /// <summary>Tests: whether a cell layer is held expanded / held compact in memory (<see cref="expandedCells"/>).</summary>
        internal static (bool Expanded, bool Packed) Residency(ulong cell, uint zone, uint layer = BuildLayer)
        {
            lock (sync)
            {
                if (!Of(zone).TryGetValue(Key(cell, layer), out Overlay overlay))
                    return (false, false);
                lock (resident)
                    return (expandedCells.Contains(overlay), packedCells.Contains(overlay));
            }
        }

        /// <summary>Tests: how many layer-0 keys the heal sweep goes through on a landscape (<see cref="PoiKeysOf"/>).</summary>
        internal static int HealSweepCount(uint zone)
        {
            lock (sync)
                return PoiKeysOf(zone == 0 ? Home : zone, Of(zone)).Count;
        }

        /// <summary>The layer-0 keys of a landscape's store (<see cref="poiKeys"/>). Callers hold <see cref="sync"/>.</summary>
        private static List<ulong> PoiKeysOf(uint zone, Dictionary<ulong, Overlay> overlays)
        {
            if (!poiKeys.TryGetValue(zone, out var cached) || cached.Count != overlays.Count)
                poiKeys[zone] = cached = (overlays.Count, overlays.Keys.Where(k => LayerOf(k) == PoiLayer).ToList());
            return cached.Keys;
        }
        private static string folder;

        private static uint Home => TerrainStore.HomeContinent;

        /// <summary>A landscape's overlays (0 = the home continent). Callers hold <see cref="sync"/>.</summary>
        private static Dictionary<ulong, Overlay> Of(uint zone)
        {
            zone = zone == 0 ? Home : zone;
            if (!stores.TryGetValue(zone, out var store))
                stores[zone] = store = new Dictionary<ulong, Overlay>();
            return store;
        }

        private static string FolderOf(uint zone) => zone == Home ? folder : Path.Combine(folder, zone.ToString());

        /// <summary>Each landscape's cell pack (<see cref="CellPack"/>: TerrainEdits/cells.pack, TerrainEdits/&lt;zone&gt;/cells.pack).</summary>
        private static readonly Dictionary<uint, CellPack> packs = new();

        private static CellPack PackOf(uint zone)
        {
            zone = zone == 0 ? Home : zone;
            lock (packs)
            {
                if (!packs.TryGetValue(zone, out CellPack pack))
                    packs[zone] = pack = new CellPack(FolderOf(zone));
                return pack;
            }
        }

        public static int Count
        {
            get { lock (sync) return stores.Values.Sum(s => s.Count); }
        }

        /// <summary>How many overlays are waiting for <see cref="Flush"/> (tests; under <see cref="sync"/>).</summary>
        public static int DirtyCount
        {
            get { lock (sync) return dirty.Count; }
        }

        public static int VoxelIndex(int x, int y, int z) => y + BlockData.Size * (x + BlockData.Size * z);

        /// <summary>Caller holds <see cref="sync"/>. Indexes the overlay for <see cref="Flush"/>.</summary>
        private static void MarkDirty(uint zone, ulong key, Overlay overlay)
            => overlay.SetDirty(zone == 0 ? Home : zone, key, true);

        /// <summary>Caller holds <see cref="sync"/>.</summary>
        private static void ClearDirty(uint zone, ulong key, Overlay overlay)
            => overlay.SetDirty(zone == 0 ? Home : zone, key, false);

        /// <summary>A cell idle this long is packed again; at most this many stay expanded (least recently used go first).</summary>
        private static readonly TimeSpan IdleBeforeCompact = TimeSpan.FromSeconds(30);
        private const int MaxExpanded = 64;
        private static DateTime nextCompact;

        /// <summary>
        /// A saved, compact cell untouched this long leaves memory (<see cref="Overlay.Spill"/>). Every landscape a
        /// player visits keeps its Chaos Cavern outposts as edited cells (about 45,000 cells / 470 MB compact for the
        /// home continent and one island, F2 test 2026-10-17), so without this the store grew by ~240 MB per landscape
        /// visited and never shrank. At most <see cref="MaxSpillPerPass"/> cells per pass (no file access: a spill only
        /// drops bytes; <see cref="Overlay.OnDisk"/> says the file has them).
        /// </summary>
        private static readonly TimeSpan IdleBeforeSpill = TimeSpan.FromMinutes(10);
        /// <summary>A cell saved this recently isn't spilled: its file write (after the lock in Flush) may still be going on.</summary>
        private static readonly TimeSpan SavedBeforeSpill = TimeSpan.FromMinutes(1);
        private const int MaxSpillPerPass = 4000;

        /// <summary>
        /// Packs expanded cells that are idle (and saved), and the least recently used ones beyond
        /// <see cref="MaxExpanded"/>; spills saved cells idle for <see cref="IdleBeforeSpill"/>; every few seconds from
        /// the tick.
        /// </summary>
        private static void CompactIdle()
        {
            DateTime now = GameClock.UtcNow;
            if (now < nextCompact)
                return;
            nextCompact = now.AddSeconds(5);
            CompactNow(false);
            SpillIdle(now);
        }

        /// <summary>Spills saved cells idle for <see cref="IdleBeforeSpill"/> (only with a store folder: the files hold them).</summary>
        private static void SpillIdle(DateTime now)
        {
            if (folder == null)
                return;
            long tick = GameClock.TickCount64;
            int spilled = 0;
            List<Overlay> candidates;
            lock (resident)
                candidates = packedCells.ToList();   // only cells held compact in memory can spill
            lock (sync)
                foreach (Overlay o in candidates)
                {
                    if (o.Expanded || o.Dirty || o.Spilled || !o.OnDisk || o.CompactBytes == 0
                        || tick - o.LastUse < (long)IdleBeforeSpill.TotalMilliseconds || now - o.LastEdit < SavedBeforeSpill)
                        continue;
                    o.Spill();
                    if (++spilled >= MaxSpillPerPass)
                        goto done;
                }
            done:
            if (spilled > 0)
                log.Debug($"Terrain store: {spilled} idle cell(s) spilled to their files.");
        }

        /// <summary>
        /// Packs the saved, expanded cells that have been idle (or, with <paramref name="all"/>, every saved one), and
        /// the least recently used beyond <see cref="MaxExpanded"/>.
        /// </summary>
        public static void CompactNow(bool all)
        {
            long now = GameClock.TickCount64;
            lock (sync)
            {
                List<Overlay> expanded;
                int over;
                lock (resident)
                {
                    expanded = expandedCells.Where(o => !o.Dirty).OrderBy(o => o.LastUse).ToList();
                    over = expandedCells.Count - MaxExpanded;
                }
                foreach (Overlay o in expanded)
                    if (all || over-- > 0 || now - o.LastUse >= (long)IdleBeforeCompact.TotalMilliseconds)
                        o.Compact();
            }
        }

        /// <summary>Dev: cells held, how many expanded, and the compact bytes.</summary>
        public static string MemoryReport()
        {
            lock (sync)
            {
                var all = stores.Values.SelectMany(s => s.Values).ToList();
                int expanded = all.Count(o => o.Expanded), spilled = all.Count(o => o.Spilled);
                long compact = all.Sum(o => (long)o.CompactBytes);
                return $"{all.Count} edited cells: {expanded} expanded (~{expanded * 384 / 1024} MB), " +
                    $"{all.Count - expanded - spilled} compact ({compact / 1024} KB), {spilled} on disk only";
            }
        }

        /// <summary>
        /// Kept for the Environment Server's settings (it sets it on). Since the cell packs (<see cref="CellPack"/>) cells
        /// are appended and flushed whole, and a record cut by a crash is dropped at load, in both processes.
        /// </summary>
        public static bool AtomicWrites;

        /// <summary>After a failed save: the next attempt (the dirty cells stay dirty until then), and the next error logged.</summary>
        private static DateTime flushRetryAt, nextFlushWarning;
        private static readonly TimeSpan FlushRetry = TimeSpan.FromSeconds(5);

        /// <summary>Writes changed overlays to disk (called on the server tick, so bursts of edits coalesce).</summary>
        public static void Flush()
        {
            VoxelOwnership.Flush();
            CompactIdle();
            List<(uint Zone, ulong Id, uint Version, byte[] Data)> pending = null;
            DateTime now = GameClock.UtcNow;
            // A save failed a moment ago (disk full): wait a little before compressing and writing every dirty cell again.
            if (now < flushRetryAt && folder != null)
                return;
            lock (sync)
            {
                // O(dirty), not O(all edited cells): idle ticks must not walk outpost stamps every millisecond.
                if (dirty.Count == 0)
                    return;
                foreach ((uint zone, ulong id) in dirty.ToList())
                {
                    if (!Of(zone).TryGetValue(id, out Overlay overlay) || !overlay.Dirty)
                    {
                        dirty.Remove((zone, id));
                        continue;
                    }
                    ClearDirty(zone, id, overlay);
                    overlay.LastEdit = now;
                    if (Array.TrueForAll(overlay.Blocks.Flags, f => f == 0))
                    {
                        // Nothing left (regenerated, healed): no file, so the next start doesn't list the cell.
                        (pending ??= new()).Add((zone, id, overlay.Version, null));
                        continue;
                    }
                    (pending ??= new()).Add((zone, id, overlay.Version, overlay.Blocks.Save()));
                }
            }
            if (pending == null || folder == null)
                return;
            // One append per landscape (Props of a save burst coalesce on the tick); a dropped cell gets a tombstone.
            foreach (var group in pending.GroupBy(p => p.Zone))
            {
                CellPack pack = PackOf(group.Key);
                var records = group.Select(p => (p.Id, p.Version, p.Data, now)).ToList();
                CellPack.Entry[] stored;
                try
                {
                    stored = pack.Append(records);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or ObjectDisposedException)
                {
                    // The cells were marked clean above, before the write. Until 2026-10-18 a failed append (disk full: the
                    // dev PC's disk filled twice) left them clean: never written again unless edited again, and after ten
                    // idle minutes SpillIdle dropped their bytes (OnDisk still pointed at the older record), so the edits
                    // were lost from memory as well as from disk. Now they are marked dirty again and the next Flush tries
                    // again (CellPack.Append cuts a half-written append off, so the file stays readable).
                    lock (sync)
                    {
                        var overlays = Of(group.Key);
                        foreach (var record in records)
                            if (overlays.TryGetValue(record.Id, out Overlay overlay))
                                MarkDirty(group.Key, record.Id, overlay);
                    }
                    flushRetryAt = now + FlushRetry;
                    if (now >= nextFlushWarning)
                    {
                        nextFlushWarning = now.AddMinutes(1);
                        log.Error($"Terrain store: {records.Count} cell(s) of landscape {group.Key} could not be saved ({e.Message}); "
                            + "they stay in memory and are saved again on the next flush.");
                    }
                    continue;
                }
                lock (sync)
                {
                    var overlays = Of(group.Key);
                    for (int i = 0; i < records.Count; i++)
                        if (overlays.TryGetValue(records[i].Id, out Overlay overlay))
                        {
                            overlay.OnDisk = records[i].Data != null;
                            overlay.Pack = pack;
                            overlay.Stored = stored[i];
                        }
                }
            }
        }

        /// <summary>
        /// How long after its last change dug terrain outside build sites takes to grow back. Landmark wiki
        /// ("Gathering"): destroyed land heals by itself after about 20 minutes;
        /// gathering happens on unclaimed land, build sites keep their changes.
        /// </summary>
        public static TimeSpan RegenerationDelay = TimeSpan.FromMinutes(20);
        /// <summary>How often due heals are looked for (only the queue's head is read).</summary>
        private static readonly TimeSpan RegenerationCheck = TimeSpan.FromSeconds(5);
        private static DateTime nextRegeneration = DateTime.MinValue;

        /// <summary>Cells that never regenerate (the Spire's stamped base), per landscape.</summary>
        private static readonly Dictionary<uint, HashSet<ulong>> permanent = new();

        /// <summary>
        /// Hole rims (dev "rimmode"): 1 = rim voxels whose sphere point lies above the ground get their vertex on the
        /// ground surface (default); 0 = they are left alone (centre vertices: notched, blocky rims). Compared side by
        /// side on a flat beach (2026-10-11, the holes told apart by a marker hole): 1 gave the cleaner rim.
        /// </summary>
        public static int RimMode = 1;

        /// <summary>
        /// How a dig's surface is written (dev "digmode"): <see cref="SurfaceMode"/> (8, the default) = the client's own
        /// surface (<see cref="SurfaceVertices"/>); 5 = the old solid shell of guessed material (<see cref="SmoothOffsets"/>,
        /// 6 / 7 its variants, 1-4 its offset byte orders); 0 = no vertices (plain voxel steps). Kept for side-by-side checks.
        /// </summary>
        public static int OffsetMode = SurfaceMode;

        /// <summary><see cref="OffsetMode"/> of the client-surface dig (corner samples, vertex-only walls).</summary>
        public const int SurfaceMode = 8;

        /// <summary>
        /// Material of the solid voxels that line a dug hole (so its walls are round, not the generated cubes): set by
        /// the digger from what the dig yields (VoxelMaterials ARRAY_INDEX; default Ancient Forest Dirt Lowland).
        /// </summary>
        public static ushort ShellMaterial = 297;

        /// <summary>
        /// How long a Linking Area's "...Destroy Voxels in this area." lasts: 10000 seconds, a number the developer
        /// said was picked without a reason (28 Jul 2016, P6203).
        /// </summary>
        public static readonly TimeSpan AreaDestructionHeal = TimeSpan.FromSeconds(10000);

        /// <summary>
        /// The last edit of a layer that came with NewVersion 0: who made it and the version the server gave the layer then
        /// (<see cref="Commit"/>). Keyed by the landscape's store and the layer key. Caller holds <see cref="sync"/>.
        /// </summary>
        private static readonly Dictionary<(Dictionary<ulong, Overlay> Store, ulong Key), (ulong Owner, uint Version)> lastZeroEdit = new();

        /// <summary>The voxel indices set in an 8000-byte changed mask (MSB first), skipping empty bytes.</summary>
        /// <summary>
        /// Diagnostic: how the server's copy of a layer differs from the cell an edit sent (voxels with other flags /
        /// material / vertex offsets, and how many lie outside the changed mask). The sent cell holds the edit's voxels,
        /// not the whole layer, so voxels only the server has (earlier edits) are expected; a voxel the client sent that
        /// the server lacks or holds differently would mean a relog or another player sees something else.
        /// </summary>
        /// <summary>Per (client flags, server flags) pair of voxels that differ outside the changed mask (diagnostic).</summary>
        public static readonly Dictionary<(int Client, int Server), int> LastOutside = new();

        public static (int Flags, int Materials, int Offsets, int OutsideMask) Compare(ulong id, uint zone, BlockData client,
            byte[] changed, uint layer = BuildLayer)
        {
            int f = 0, m = 0, o = 0, outside = 0;
            lock (sync)
            {
                Of(zone).TryGetValue(Key(id, layer), out Overlay overlay);
                BlockData server = overlay?.Blocks;
                for (int i = 0; i < BlockData.Count; i++)
                {
                    byte cf = client.Flags[i], sf = server?.Flags[i] ?? 0;
                    bool diff = false;
                    if ((cf & 3) != (sf & 3)) { f++; diff = true; }
                    else
                    {
                        if ((cf & 1) != 0 && client.Materials[i] != server.Materials[i]) { m++; diff = true; }
                        if ((cf & 2) != 0 && (client.Offsets[i * 3] != server.Offsets[i * 3] || client.Offsets[i * 3 + 1] != server.Offsets[i * 3 + 1]
                            || client.Offsets[i * 3 + 2] != server.Offsets[i * 3 + 2])) { o++; diff = true; }
                    }
                    if (diff && (changed[i >> 3] & (1 << (7 - (i & 7)))) == 0)
                    {
                        outside++;
                        lock (LastOutside)
                            LastOutside[(cf & 3, sf & 3)] = LastOutside.GetValueOrDefault((cf & 3, sf & 3)) + 1;
                    }
                }
            }
            return (f, m, o, outside);
        }

        private static readonly BlockData Empty = new();
    }
}
