// TerrainEdits.Versions.cs: part of the partial class TerrainEdits (main file: TerrainEdits.cs).
//
// Cell layer versions and what is built from them: the landscapes and layers held, cell reads for TerrainLod, the
// CellsUpdate packet of a cell, the zone-in manifest entries, the version research samples, new building-layer versions
// after design changes and the one-time move to layers.

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainEdits
    {
        /// <summary>The landscapes that have edits.</summary>
        public static List<uint> Zones()
        {
            lock (sync)
                return stores.Where(z => z.Value.Count > 0).Select(z => z.Key).ToList();
        }

        /// <summary>Every edited cell of one layer of a landscape with its version (cheap: nothing is expanded).</summary>
        internal static Dictionary<ulong, uint> Versions(uint zone, uint layer)
        {
            lock (sync)
                return Of(zone).Where(c => LayerOf(c.Key) == layer).ToDictionary(c => CellOf(c.Key), c => c.Value.Version);
        }

        /// <summary>Reads one edited cell layer's voxels under the store lock (packed again afterwards if it was).</summary>
        internal static void WithCell(uint zone, ulong id, uint layer, Action<BlockData> read)
        {
            lock (sync)
            {
                if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                    return;
                bool wasExpanded = overlay.Expanded;
                read(overlay.Blocks);
                if (!wasExpanded)
                    overlay.Compact();
            }
        }

        /// <summary>
        /// Copies one edited cell layer's voxels into <paramref name="into"/> (every voxel overwritten), or returns false
        /// when the layer has no overlay there (<paramref name="into"/> untouched). An overlay whose bytes cannot be read
        /// is copied as empty. The store's lock is held only to pick up the arrays (an expanded cell is copied) or the
        /// compact bytes (decompressed after the lock is released); the overlay itself is neither expanded nor packed again,
        /// unlike <see cref="WithCell"/>. For <see cref="TerrainLod"/>, which reads the cells next to the ones it builds
        /// from (VoxelFarm's LOD rule looks up to 3 voxels into the neighbours) into blocks it reuses.
        /// </summary>
        internal static bool CopyCell(uint zone, ulong id, uint layer, BlockData into)
        {
            byte[] saved;
            lock (sync)
            {
                if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                    return false;
                if (overlay.Expanded)
                {
                    BlockData blocks = overlay.Blocks;
                    Array.Copy(blocks.Flags, into.Flags, BlockData.Count);
                    Array.Copy(blocks.Materials, into.Materials, BlockData.Count);
                    Array.Copy(blocks.Offsets, into.Offsets, BlockData.Count * 3);
                    return true;
                }
                saved = overlay.SavedBytes();
            }
            try
            {
                if (saved != null)
                {
                    into.Load(saved);
                    return true;
                }
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
            {
                log.Warn($"Terrain cell {id:X16} layer {layer} on landscape {zone} unreadable for the LOD copies ({e.Message}): read as empty.");
            }
            Array.Clear(into.Flags);
            Array.Clear(into.Materials);
            Array.Clear(into.Offsets);
            return true;
        }

        /// <summary>One number for "what the server would send for this cell now" (all layers; for de-duplication).</summary>
        public static uint CurrentVersion(ulong cellId, uint zone)
        {
            uint sum = 0;
            for (uint layer = 0; layer < LayerCount; layer++)
                sum += LayerVersion(cellId, zone, layer);
            return sum;
        }

        /// <summary>The version a CellsUpdate carries for one layer of a cell (0 = the server has nothing there).</summary>
        public static uint LayerVersion(ulong cellId, uint zone, uint layer)
        {
            if (TerrainStore.Decode(cellId).Level > Level)
                return TerrainLod.VersionOf(cellId, zone == 0 ? Home : zone, layer);
            lock (sync)
                return VersionOf(cellId, zone, layer);
        }

        private static int versionSamples;

        /// <summary>
        /// Research (2026-10-13): saves a few cells whose layer-1 version the client holds differently from ours, with
        /// the client's number, to TerrainEdits/version-samples, to test whether the client's version (CRC32 of the
        /// layer compressed by CompressBlockData, FUN_143f85d50) can be reproduced from the server's data.
        /// </summary>
        public static void SampleVersion(ulong cellId, uint zone, uint[] held)
        {
            if (folder == null || versionSamples >= 20 || held[BuildLayer] == 0)
                return;
            byte[] raw;
            lock (sync)
            {
                if (!Of(zone).TryGetValue(Key(cellId, BuildLayer), out Overlay overlay) || overlay.Version == held[BuildLayer])
                    return;
                raw = overlay.Blocks.Serialize();
            }
            versionSamples++;
            string dir = Path.Combine(folder, "version-samples");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, $"{cellId:X16}_{held[BuildLayer]}.raw"), raw);
        }

        /// <summary>
        /// Every layer's version of a level-2 cell (edit overlay, plus the vein layer's for layer 2), read together under
        /// the store lock: what the zone sends in manifest notes for a changed cell (ZoneTerrain.Broadcast / Announce).
        /// </summary>
        public static uint[] LayerVersions(ulong cellId, uint zone)
        {
            var versions = new uint[LayerCount];
            lock (sync)
                for (uint layer = 0; layer < LayerCount; layer++)
                    versions[layer] = VersionOf(cellId, zone, layer);
            return versions;
        }

        /// <summary>
        /// Edit overlay version, plus the vein layer's for layer 2 (both only grow). A dug cell without ore gets the
        /// landscape's vein version base instead (<see cref="OreVeins.DigVersionBase"/>, 0 on the classic islands): where the
        /// vein layout changed (the Pioneer lands), a cell whose ore went away but whose overlay stayed would otherwise give
        /// the overlay's version alone, which can equal an old overlay + ore version the client's mesh cache holds (it then
        /// draws the old lump or hole). Neither overlay nor ore: 0.
        /// </summary>
        private static uint VersionOf(ulong cellId, uint zone, uint layer)
        {
            bool edited = Of(zone).TryGetValue(Key(cellId, layer), out Overlay overlay);
            if (layer != DigLayer)
                return edited ? overlay.Version : 0;
            uint ore = OreVeins.VersionOf(cellId, zone);
            if (!edited)
                return ore;
            return overlay.Version + (ore != 0 ? ore : OreVeins.DigVersionBase(zone));
        }

        /// <summary>
        /// CellsUpdate (block data, version 0) for a cell: every layer, with its own version, empty where the server
        /// has nothing (a layer left out of the packet keeps the client's old copy, FUN_143f5ce70 → FUN_143f1af90).
        /// Null when the server has nothing at all for the cell, unless <paramref name="always"/>.
        /// </summary>
        public static byte[] BuildUpdate(ulong cellId, uint zone = 0, bool always = false)
        {
            if (TerrainStore.Decode(cellId).Level > Level)
                return TerrainLod.BuildUpdate(cellId, zone == 0 ? Home : zone);
            var layers = new List<(uint Layer, uint Version, byte[] Blob)>();
            bool any = false;
            // Placed Player Studio designs in the building layer (Voxel Vision's "Templates"): the client reads their
            // VoxelTemplateLookup after the layer's block data (FUN_144049ef0 → FUN_14406dca0). Built before the store
            // lock: it reads the ownership grids, which have their own.
            byte[] instances = TemplateInstanceLookup.BlobFor(zone, cellId, (cell, placer) => VoxelOwnership.OwnedIn(zone, cell, placer));
            lock (sync)
            {
                for (uint layer = 0; layer < LayerCount; layer++)
                {
                    Of(zone).TryGetValue(Key(cellId, layer), out Overlay overlay);
                    bool ore = layer == DigLayer && OreVeins.Known(cellId, zone);
                    BlockData blocks = overlay?.Blocks;
                    if (ore)
                    {
                        // Ore veins lie under the digging: voxels the dig layer doesn't set get the vein's ore.
                        var composed = new BlockData();
                        if (blocks != null)
                        {
                            Array.Copy(blocks.Flags, composed.Flags, BlockData.Count);
                            Array.Copy(blocks.Materials, composed.Materials, BlockData.Count);
                            Array.Copy(blocks.Offsets, composed.Offsets, BlockData.Count * 3);
                        }
                        OreVeins.Compose(cellId, zone, composed);
                        blocks = composed;
                    }
                    if (blocks != null)
                        any = true;
                    byte[] blob = layer == BuildLayer && blocks != null && instances != null
                        ? TerrainStore.Pack(blocks.Serialize().Concat(instances).ToArray())
                        : (blocks ?? Empty).ToLayerBlob();
                    layers.Add((layer, VersionOf(cellId, zone, layer), blob));
                }
            }
            return any || always ? TerrainStore.BuildBlocksUpdate(cellId, layers) : null;
        }

        /// <summary>
        /// A new version for the building layer of each listed cell that has one (its placed designs changed,
        /// <see cref="TemplateInstanceLookup.Replace"/>), so clients holding the old copy fetch it again. Returns those cells.
        /// </summary>
        public static List<ulong> TouchBuildLayers(uint zone, IEnumerable<ulong> cells)
        {
            var touched = new List<ulong>();
            lock (sync)
                foreach (ulong cell in cells.Distinct())
                {
                    ulong key = Key(cell, BuildLayer);
                    if (!Of(zone).TryGetValue(key, out Overlay overlay))
                        continue;
                    overlay.Version++;
                    MarkDirty(zone, key, overlay);
                    touched.Add(cell);
                }
            return touched;
        }

        /// <summary>Manifest entries (cell, layer version) of one layer, for the zone-in modified-cell manifest.</summary>
        public static List<(ulong Cell, uint Version)> ManifestEntries(uint zone, uint layer)
        {
            var entries = new Dictionary<ulong, uint>();
            lock (sync)
            {
                foreach ((ulong key, Overlay overlay) in Of(zone))
                    if (LayerOf(key) == layer)
                        entries[CellOf(key)] = overlay.Version;
                if (layer == DigLayer)
                {
                    // Same sum as VersionOf: overlay + ore, or overlay + the vein version base where the cell has no ore.
                    var ore = OreVeins.Entries(zone);
                    uint versionBase = OreVeins.DigVersionBase(zone);
                    if (versionBase != 0)
                    {
                        var oreCells = new HashSet<ulong>(ore.Select(e => e.Cell));
                        foreach (ulong id in entries.Keys.ToList())
                            if (!oreCells.Contains(id))
                                entries[id] += versionBase;
                    }
                    foreach ((ulong id, uint version) in ore)
                        entries[id] = entries.GetValueOrDefault(id) + version;
                }
            }
            foreach ((ulong id, uint version) in TerrainLod.Entries(zone == 0 ? Home : zone, layer))
                entries[id] = version;
            return entries.Select(e => (e.Key, e.Value)).ToList();
        }

        /// <summary>
        /// One-time move to layers (2026-10-13): before, every edit was one layer-0 overlay. Voxels inside build sites
        /// are building and move to layer 1 (the layer the client keeps its own edits in); everything else stays in
        /// layer 0 and heals as before. Stamped (permanent) cells stay layer 0. A marker file keeps it to one run.
        /// </summary>
        private static bool migrationChecked;

        public static void MigrateToLayers(Func<uint, (double, double, double), (double, double, double),
            List<(double MinX, double MinY, double MinZ, double MaxX, double MaxY, double MaxZ)>> claimsIn)
        {
            if (folder == null || migrationChecked)
                return;
            migrationChecked = true;
            string marker = Path.Combine(folder, "layers.v2");
            if (File.Exists(marker))
                return;
            int moved = 0, cellsMoved = 0;
            lock (sync)
                foreach ((uint zone, var overlays) in stores)
                {
                    permanent.TryGetValue(zone, out var keep);
                    foreach ((ulong key, Overlay overlay) in overlays.ToList())
                    {
                        if (LayerOf(key) != PoiLayer || keep?.Contains(key) == true)
                            continue;
                        (_, uint cx, uint cy, uint cz) = TerrainStore.Decode(key);
                        double ox = cx * CellSize, oy = cy * CellSize, oz = cz * CellSize;
                        var sites = claimsIn(zone, (ox, oy, oz), (ox + CellSize, oy + CellSize, oz + CellSize));
                        if (sites.Count == 0)
                            continue;
                        bool wasExpanded = overlay.Expanded;
                        BlockData from = overlay.Blocks;
                        Overlay target = null;
                        for (int iz = 0; iz < BlockData.Size; iz++)
                            for (int ix = 0; ix < BlockData.Size; ix++)
                                for (int iy = 0; iy < BlockData.Size; iy++)
                                {
                                    int i = VoxelIndex(ix, iy, iz);
                                    if (from.Flags[i] == 0)
                                        continue;
                                    double x = ox + (ix + 0.5) * VoxelSize, y = oy + (iy + 0.5) * VoxelSize, z = oz + (iz + 0.5) * VoxelSize;
                                    if (!sites.Exists(b => x >= b.MinX && x <= b.MaxX && y >= b.MinY && y <= b.MaxY && z >= b.MinZ && z <= b.MaxZ))
                                        continue;
                                    if (target == null && !overlays.TryGetValue(Key(key, BuildLayer), out target))
                                        overlays[Key(key, BuildLayer)] = target = new Overlay();
                                    target.Blocks.Flags[i] = from.Flags[i];
                                    target.Blocks.Materials[i] = from.Materials[i];
                                    target.Blocks.Offsets[i * 3] = from.Offsets[i * 3];
                                    target.Blocks.Offsets[i * 3 + 1] = from.Offsets[i * 3 + 1];
                                    target.Blocks.Offsets[i * 3 + 2] = from.Offsets[i * 3 + 2];
                                    from.Flags[i] = 0;
                                    from.Materials[i] = 0;
                                    moved++;
                                }
                        if (target == null)
                        {
                            if (!wasExpanded)
                                overlay.Compact();
                            continue;
                        }
                        cellsMoved++;
                        target.Version = overlay.Version + 1;
                        MarkDirty(zone, Key(key, BuildLayer), target);
                        overlay.Version++;
                        MarkDirty(zone, key, overlay);
                    }
                }
            File.WriteAllText(marker, "Build-site voxels moved from layer 0 to layer 1.");
            log.Info($"Terrain layers: moved {moved} build-site voxels in {cellsMoved} cell(s) to layer 1.");
        }
    }
}
