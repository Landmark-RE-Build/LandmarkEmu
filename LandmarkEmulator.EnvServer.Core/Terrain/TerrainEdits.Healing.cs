// TerrainEdits.Healing.cs: part of the partial class TerrainEdits (main file: TerrainEdits.cs).
//
// Regrowth of destroyed ground: the regeneration delay, cells marked permanent (server stamps), the heal pass driven by
// the heal queue (one heal per destruction, never inside build sites) and the hole surfaces rebuilt next to a healed
// hole. The heal sweep's short list of layer-0 keys (PoiKeysOf) stays in the main file with the other background short
// lists.

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainEdits
    {
        /// <summary>A heal also takes the smoothed rim a dig leaves around its sphere (SmoothOffsets: within 1.5 voxels).</summary>
        private const double HealMargin = 1.5 * VoxelSize;

        /// <summary>Dev "regendelay": changes the delay and checks again right away.</summary>
        public static void SetRegenerationDelay(TimeSpan delay)
        {
            RegenerationDelay = delay;
            nextRegeneration = DateTime.MinValue;
        }

        /// <summary>Marks cells as part of the world (server-built structures): regeneration leaves them alone.</summary>
        public static void MarkPermanent(IEnumerable<ulong> cells, uint zone)
        {
            lock (sync)
            {
                if (!permanent.TryGetValue(zone, out var set))
                    permanent[zone] = set = new HashSet<ulong>();
                set.UnionWith(cells);
            }
        }

        /// <summary>
        /// World tick (checked every few seconds): destroyed ground heals by the <see cref="HealQueue"/> — each destruction
        /// at its own due time, only its own volume, never inside build sites. Older layer-0 edits that aren't part of
        /// the world (stamps are marked permanent) still heal when untouched for <see cref="RegenerationDelay"/>, as
        /// before the layers. Returns the cells that grew back per landscape; the zone sends them to the players in range
        /// (ZoneTerrain.Regenerate). <paramref name="claimsIn"/> gives the build-site boxes (global dm) touching a box.
        /// </summary>
        public static IReadOnlyList<(uint Zone, List<ulong> Cells)> Regenerate(Func<uint, (double, double, double), (double, double, double), List<(double MinX, double MinY, double MinZ, double MaxX, double MaxY, double MaxZ)>> claimsIn)
        {
            DateTime now = GameClock.UtcNow;
            if (now < nextRegeneration)
                return Array.Empty<(uint, List<ulong>)>();
            nextRegeneration = now + RegenerationCheck;
            var regrown = new List<(uint Zone, ulong Id)>();
            List<HealQueue.Entry> due = HealQueue.TakeDue();
            if (due.Count > 0)
                lock (sync)
                {
                    foreach (HealQueue.Entry entry in due)
                        foreach (ulong cell in entry.Cells)
                            if (HealCell(entry, cell, claimsIn))
                                regrown.Add((entry.Zone, cell));
                    foreach ((uint zone, ulong cell) in RefreshOpenHoles(due, claimsIn))
                        regrown.Add((zone, cell));
                }
            HealQueue.Done(due);
            lock (sync)
                foreach ((uint zone, var overlays) in stores)
                {
                    permanent.TryGetValue(zone, out var keep);
                    // Only layer 0 can heal here: its keys (PoiKeysOf), not every cell of the landscape.
                    foreach (ulong key in PoiKeysOf(zone, overlays))
                    {
                        Overlay overlay = overlays[key];
                        // Build-site building (layer 1) is permanent; digging (layer 2) heals by the queue (above); old
                        // layer-0 edits heal when left alone.
                        ulong id = CellOf(key);
                        if (LayerOf(key) != PoiLayer || overlay.Dirty || now - overlay.LastEdit < RegenerationDelay
                            || keep?.Contains(id) == true)
                            continue;
                        (_, uint cx, uint cy, uint cz) = TerrainStore.Decode(id);
                        double ox = cx * CellSize, oy = cy * CellSize, oz = cz * CellSize;
                        var sites = claimsIn(zone, (ox, oy, oz), (ox + CellSize, oy + CellSize, oz + CellSize));
                        bool wasExpanded = overlay.Expanded;
                        BlockData cell = overlay.Blocks;
                        bool any = false;
                        for (int iz = 0; iz < BlockData.Size; iz++)
                            for (int iy = 0; iy < BlockData.Size; iy++)
                                for (int ix = 0; ix < BlockData.Size; ix++)
                                {
                                    int index = VoxelIndex(ix, iy, iz);
                                    if (cell.Flags[index] == 0)
                                        continue;
                                    double x = ox + (ix + 0.5) * VoxelSize, y = oy + (iy + 0.5) * VoxelSize, z = oz + (iz + 0.5) * VoxelSize;
                                    if (sites.Exists(s => x >= s.MinX && x <= s.MaxX && y >= s.MinY && y <= s.MaxY && z >= s.MinZ && z <= s.MaxZ))
                                        continue;
                                    cell.Flags[index] = 0;
                                    cell.Materials[index] = 0;
                                    any = true;
                                }
                        if (!any)
                        {
                            // Only build-site voxels left: nothing to regrow until it changes again.
                            overlay.LastEdit = now;
                            if (!wasExpanded)
                                overlay.Compact();
                            continue;
                        }
                        overlay.Version++;
                        MarkDirty(zone, key, overlay);
                        regrown.Add((zone, id));
                    }
                }
            if (regrown.Count > 0)
                log.Info($"Terrain regenerated in {regrown.Count} cell(s)" + (due.Count > 0 ? $" ({due.Count} heal(s) due)." : "."));
            return regrown.Distinct().GroupBy(r => r.Zone).Select(zone => (zone.Key, zone.Select(r => r.Id).ToList())).ToList();
        }

        /// <summary>
        /// One cell of a due heal: the destruction layer's voxels inside the entry's volume go back to what lies under them
        /// (the generated ground and, on build sites, the owner's building in layer 1), except those a still-pending
        /// destruction holds and, for old entries, those inside build sites (<see cref="HealQueue.Entry.Flags"/>). True
        /// when anything changed.
        /// </summary>
        private static bool HealCell(HealQueue.Entry entry, ulong cell, Func<uint, (double, double, double), (double, double, double), List<(double MinX, double MinY, double MinZ, double MaxX, double MaxY, double MaxZ)>> claimsIn)
        {
            if (!Of(entry.Zone).TryGetValue(Key(cell, DigLayer), out Overlay overlay))
                return false;
            if (permanent.TryGetValue(entry.Zone, out var keep) && keep.Contains(cell))
                return false;
            (_, uint cx, uint cy, uint cz) = TerrainStore.Decode(cell);
            double ox = cx * CellSize, oy = cy * CellSize, oz = cz * CellSize;
            var sites = claimsIn(entry.Zone, (ox, oy, oz), (ox + CellSize, oy + CellSize, oz + CellSize));
            bool wasExpanded = overlay.Expanded;
            BlockData blocks = overlay.Blocks;
            List<HealQueue.Entry> later = HealQueue.PendingIn(entry.Zone, cell);
            bool any = false;
            for (int iz = 0; iz < BlockData.Size; iz++)
                for (int iy = 0; iy < BlockData.Size; iy++)
                    for (int ix = 0; ix < BlockData.Size; ix++)
                    {
                        int index = VoxelIndex(ix, iy, iz);
                        if (blocks.Flags[index] == 0)
                            continue;
                        double x = ox + (ix + 0.5) * VoxelSize, y = oy + (iy + 0.5) * VoxelSize, z = oz + (iz + 0.5) * VoxelSize;
                        // Site voxels: only entries from before site destruction existed leave them (HealQueue.HealsInSites);
                        // later destructions keep theirs unless this entry heals regardless (HealQueue.IgnoresLater, P6205).
                        if (!entry.Holds(x, y, z, cell, HealMargin)
                            || (!entry.Has(HealQueue.HealsInSites)
                                && sites.Exists(s => x >= s.MinX && x <= s.MaxX && y >= s.MinY && y <= s.MaxY && z >= s.MinZ && z <= s.MaxZ))
                            || (!entry.Has(HealQueue.IgnoresLater)
                                && later.Exists(e => KeepsFor(e, blocks.Flags[index], ox + ix * VoxelSize, oy + iy * VoxelSize, oz + iz * VoxelSize, cell))))
                            continue;
                        blocks.Flags[index] = 0;
                        blocks.Materials[index] = 0;
                        any = true;
                    }
            if (!any)
            {
                if (!wasExpanded)
                    overlay.Compact();
                return false;
            }
            overlay.Version++;
            MarkDirty(entry.Zone, Key(cell, DigLayer), overlay);
            return true;
        }

        /// <summary>
        /// Does a still-pending destruction keep a voxel when an earlier one heals (global dm corner of the voxel)? A carved
        /// or filled voxel: when that destruction's sphere holds it (its corner, as the dig tests it; its centre too in the
        /// old dig modes). A vertex: when a corner of its cube lies in that sphere, so the open hole's surface is redone
        /// there (<see cref="RefreshOpenHoles"/>); a vertex of the healed hole anywhere else would bend the ground that
        /// came back. Cylinders and whole cells keep everything within the dig margin, as before.
        /// </summary>
        private static bool KeepsFor(HealQueue.Entry later, byte flags, double x, double y, double z, ulong cell)
        {
            double half = VoxelSize / 2;
            if (later.WholeCells || later.HalfHeight >= 0)
                return later.Holds(x + half, y + half, z + half, cell, HealMargin);
            if ((flags & 1) != 0)
                return later.Holds(x, y, z, cell, 0) || OffsetMode < SurfaceMode && later.Holds(x + half, y + half, z + half, cell, 0);
            for (int d = 0; d < 8; d++)
                if (later.Holds(x + (d & 1) * VoxelSize, y + (d >> 1 & 1) * VoxelSize, z + (d >> 2) * VoxelSize, cell, 0))
                    return true;
            return false;
        }

        /// <summary>
        /// After heals: the holes still open next to a healed one get their surface again (<see cref="SurfaceVertices"/>
        /// against the holes that are left), so where the ground came back their walls close cleanly instead of keeping
        /// vertices that leaned on the healed hole. Outside build sites only. Callers hold <see cref="sync"/>. Returns the
        /// cells changed.
        /// </summary>
        private static List<(uint Zone, ulong Cell)> RefreshOpenHoles(List<HealQueue.Entry> healed,
            Func<uint, (double, double, double), (double, double, double), List<(double MinX, double MinY, double MinZ, double MaxX, double MaxY, double MaxZ)>> claimsIn)
        {
            var changed = new List<(uint, ulong)>();
            if (OffsetMode < SurfaceMode)
                return changed;
            var done = new HashSet<(uint, double, double, double, double)>();
            foreach (HealQueue.Entry entry in healed)
            {
                if (entry.WholeCells || entry.HalfHeight >= 0)
                    continue;
                foreach (var open in HealQueue.SpheresNear(entry.Zone, (entry.X, entry.Y, entry.Z), entry.Radius, 2 * VoxelSize))
                {
                    if (!done.Add((entry.Zone, open.X, open.Y, open.Z, open.Radius)))
                        continue;
                    double reach = open.Radius + 2 * VoxelSize;
                    var sites = claimsIn(entry.Zone, (open.X - reach, open.Y - reach, open.Z - reach), (open.X + reach, open.Y + reach, open.Z + reach));
                    Func<double, double, double, bool> allowed = sites.Count == 0 ? null
                        : (x, y, z) => !sites.Exists(s => x >= s.MinX && x <= s.MaxX && y >= s.MinY && y <= s.MaxY && z >= s.MinZ && z <= s.MaxZ);
                    var cells = new HashSet<ulong>();
                    SurfaceVertices((open.X, open.Y, open.Z), open.Radius,
                        HealQueue.SpheresNear(entry.Zone, (open.X, open.Y, open.Z), open.Radius, 2 * VoxelSize), cells, entry.Zone, DigLayer, allowed);
                    foreach (ulong id in cells)
                    {
                        ulong digKey = Key(id, DigLayer);
                        Overlay overlay = Of(entry.Zone)[digKey];
                        overlay.Version++;
                        MarkDirty(entry.Zone, digKey, overlay);
                        changed.Add((entry.Zone, id));
                    }
                }
            }
            return changed;
        }
    }
}
