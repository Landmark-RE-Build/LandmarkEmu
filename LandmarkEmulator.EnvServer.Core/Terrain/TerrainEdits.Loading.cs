// TerrainEdits.Loading.cs: part of the partial class TerrainEdits (main file: TerrainEdits.cs).
//
// Start-up load of the terrain store: each landscape's cell pack (older one-file-per-cell folders packed once), the
// one-time repairs run after it (interior empty space written as air, older destruction cells adopted by the heal
// queue).

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainEdits
    {
        /// <summary>Loads saved overlays (per landscape one <see cref="CellPack"/>; older one-file-per-cell folders are packed once).</summary>
        public static void Load(string directory)
        {
            folder = directory;
            Directory.CreateDirectory(folder);
            var zones = new List<(uint Zone, string Folder)> { (Home, folder) };
            foreach (string sub in Directory.GetDirectories(folder))
                if (uint.TryParse(Path.GetFileName(sub), out uint z))
                    zones.Add((z, sub));
            foreach ((uint zone, string zoneFolder) in zones)
                LoadZone(zone, zoneFolder);
            VoxelOwnership.Load(folder);
            RepairInteriorAir();
            log.Info($"Loaded {Count} edited terrain cells on {stores.Count} landscape(s).");
            HealQueue.Load(folder);
            AdoptOldDestruction();
        }

        /// <summary>
        /// Placed designs and pastes stored before 2026-10-21 hold the copy's interior empty space as a raw material 0xFFFC
        /// (<see cref="VoxelTemplate.InteriorAir"/>) in the build layer. The client draws it as air but builds occlusion quads
        /// from it (Building.PastedMaterial has the trace), so standing inside such a design hid every terrain cell around
        /// it. At every start the build layer's cells are checked (flags and materials only, no full expansion) and each
        /// such voxel becomes air (material 0, what it looked like), at a new cell version so clients fetch the cell again
        /// and the coarse copies (TerrainLod, built after the load) follow; the voxels lose their owner (air has none).
        /// Only the build layer: stamps (layer 0) always wrote it as air and digs (layer 2) never hold it. Returns the cells
        /// repaired (<paramref name="onlyZone"/>: one landscape, for tests).
        /// </summary>
        internal static int RepairInteriorAir(uint? onlyZone = null)
        {
            var flags = new byte[BlockData.Count];
            var materials = new ushort[BlockData.Count];
            var repaired = new List<(uint Zone, ulong Cell, List<int> Indices)>();
            lock (sync)
                foreach ((uint zone, var overlays) in stores)
                    foreach ((ulong key, Overlay overlay) in overlays)
                    {
                        if (LayerOf(key) != BuildLayer || (onlyZone is uint only && zone != only))
                            continue;
                        byte[] saved = overlay.SavedBytes();
                        if (saved == null ? !HasInteriorAir(overlay.Blocks.Flags, overlay.Blocks.Materials)
                            : !BlockData.LoadSolidity(saved, flags, materials) || !HasInteriorAir(flags, materials))
                            continue;
                        BlockData blocks = overlay.Blocks;
                        var indices = new List<int>();
                        for (int i = 0; i < BlockData.Count; i++)
                            if ((blocks.Flags[i] & 1) != 0 && blocks.Materials[i] == VoxelTemplate.InteriorAir)
                            {
                                blocks.Materials[i] = 0;
                                indices.Add(i);
                            }
                        overlay.Version++;
                        MarkDirty(zone, key, overlay);
                        repaired.Add((zone, CellOf(key), indices));
                    }
            foreach ((uint zone, ulong cell, List<int> indices) in repaired)
                VoxelOwnership.Set(zone, cell, indices, _ => false, 0);
            if (repaired.Count > 0)
                log.Info($"Terrain store: interior empty space (material 0xFFFC) of placed designs written as air in {repaired.Count} cell(s) "
                    + $"({repaired.Sum(r => r.Indices.Count)} voxels).");
            return repaired.Count;
        }

        private static bool HasInteriorAir(byte[] flags, ushort[] materials)
        {
            for (int i = 0; i < BlockData.Count; i++)
                if ((flags[i] & 1) != 0 && materials[i] == VoxelTemplate.InteriorAir)
                    return true;
            return false;
        }

        /// <summary>
        /// Destruction-layer cells no pending heal covers (written before the heal queue existed) heal whole, at their file
        /// time plus the delay — what the old rule gave them (<see cref="HealQueue"/>).
        /// </summary>
        private static void AdoptOldDestruction()
        {
            int adopted = 0;
            lock (sync)
                foreach ((uint zone, var overlays) in stores)
                    foreach ((ulong key, Overlay overlay) in overlays)
                        if (LayerOf(key) == DigLayer && !HealQueue.Covers(zone, CellOf(key)))
                        {
                            HealQueue.AddWholeCells(zone, new[] { CellOf(key) }, overlay.LastEdit + RegenerationDelay);
                            adopted++;
                        }
            if (adopted > 0)
                log.Info($"Heal queue: {adopted} older destruction cell(s) added.");
        }

        private static void LoadZone(uint zone, string zoneFolder)
        {
            CellPack pack = PackOf(zone);
            if (!CellPack.ExistsIn(zoneFolder) && Directory.EnumerateFiles(zoneFolder, "*.cell").Any())
                PackCellFiles(zone, zoneFolder, pack);
            var overlays = Of(zone);
            Dictionary<ulong, CellPack.Entry> entries;
            try
            {
                entries = pack.Load();
            }
            catch (Exception e)
            {
                log.Error(e, $"Could not load the cell pack of landscape {zone} ({zoneFolder}).");
                return;
            }
            foreach ((ulong id, CellPack.Entry entry) in entries)
            {
                var overlay = Overlay.FromPack(pack, entry);
                overlays[id] = overlay;
                if (BlockData.KeepVertexOnly || LayerOf(id) == DigLayer)
                    continue;
                // Vertex-only voxels: kept (clients send them with every smooth edit); stripped only when
                // KeepVertexOnlyVoxels is off. The dig layer's are the server's own (hole walls, SurfaceVertices): kept.
                int stripped = 0;
                for (int i = 0; i < BlockData.Count; i++)
                    if (overlay.Blocks.Flags[i] == 2)
                    {
                        overlay.Blocks.Flags[i] = 0;
                        stripped++;
                    }
                if (stripped > 0)
                {
                    overlay.Version++;
                    MarkDirty(zone, id, overlay);
                    log.Info($"Cell {id:X16}: dropped {stripped} voxels without a material.");
                }
                else
                    overlay.Compact();
            }
        }

        /// <summary>
        /// One-time move of a landscape's cell files (&lt;key&gt;.cell: u32 version + packed cell) into its new cell pack,
        /// with each file's write time as the save time. The files are left where they are (the pack is read from now on;
        /// they can be deleted once the pack is known to be good).
        /// </summary>
        private static void PackCellFiles(uint zone, string zoneFolder, CellPack pack)
        {
            var started = DateTime.UtcNow;
            var batch = new List<(ulong Key, uint Version, byte[] Data, DateTime Saved)>();
            int packed = 0;
            foreach (string file in Directory.GetFiles(zoneFolder, "*.cell"))
            {
                try
                {
                    ulong id = Convert.ToUInt64(Path.GetFileNameWithoutExtension(file), 16);
                    byte[] bytes = File.ReadAllBytes(file);
                    batch.Add((id, BitConverter.ToUInt32(bytes, 0), bytes.AsSpan(4).ToArray(), File.GetLastWriteTimeUtc(file)));
                }
                catch (Exception e)
                {
                    log.Error(e, $"Could not read terrain overlay {file}; it stays out of the pack.");
                }
                if (batch.Count >= 2000)
                {
                    pack.Append(batch);
                    packed += batch.Count;
                    batch.Clear();
                }
            }
            if (batch.Count > 0)
                pack.Append(batch);
            packed += batch.Count;
            log.Info($"Landscape {zone}: {packed} cell file(s) packed into {CellPack.FileName} in {(DateTime.UtcNow - started).TotalSeconds:0} s " +
                $"(the .cell files are kept, no longer read).");
        }
    }
}
