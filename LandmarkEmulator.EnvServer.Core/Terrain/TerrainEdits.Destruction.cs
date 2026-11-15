// TerrainEdits.Destruction.cs: part of the partial class TerrainEdits (main file: TerrainEdits.cs).
//
// Ground reverted inside a box, and the temporary destruction on build sites (0.695 Play Mode): the build-layer tests,
// the cylinder walk, destroying an area and healing it again. The heal time AreaDestructionHeal (initialised) stays in
// the main file.

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainEdits
    {
        /// <summary>
        /// Returns the ground inside a global box (world units) to its natural state: every overlay voxel whose centre
        /// lies in the box is dropped, so the client shows its own generated terrain there again. Returns the cells
        /// that changed (to broadcast).
        /// </summary>
        public static List<ulong> RevertBox(double minX, double minY, double minZ, double maxX, double maxY, double maxZ, uint zone = 0)
        {
            var changed = new List<ulong>();
            var reverted = new Dictionary<ulong, List<int>>();
            lock (sync)
            {
                foreach ((ulong key, Overlay overlay) in Of(zone))
                {
                    ulong id = CellOf(key);
                    (_, uint cx, uint cy, uint cz) = TerrainStore.Decode(id);
                    double ox = cx * CellSize, oy = cy * CellSize, oz = cz * CellSize;
                    if (ox > maxX || oy > maxY || oz > maxZ || ox + CellSize < minX || oy + CellSize < minY || oz + CellSize < minZ)
                        continue;
                    bool any = false;
                    for (int iz = 0; iz < BlockData.Size; iz++)
                    {
                        double z = oz + (iz + 0.5) * VoxelSize;
                        if (z < minZ || z > maxZ)
                            continue;
                        for (int ix = 0; ix < BlockData.Size; ix++)
                        {
                            double x = ox + (ix + 0.5) * VoxelSize;
                            if (x < minX || x > maxX)
                                continue;
                            for (int iy = 0; iy < BlockData.Size; iy++)
                            {
                                double y = oy + (iy + 0.5) * VoxelSize;
                                int index = VoxelIndex(ix, iy, iz);
                                if (y < minY || y > maxY || overlay.Blocks.Flags[index] == 0)
                                    continue;
                                overlay.Blocks.Flags[index] = 0;
                                overlay.Blocks.Materials[index] = 0;
                                if (!reverted.TryGetValue(id, out var list))
                                    reverted[id] = list = new List<int>();
                                list.Add(index);
                                any = true;
                            }
                        }
                    }
                    if (!any)
                        continue;
                    overlay.Version++;
                    MarkDirty(zone, key, overlay);
                    if (!changed.Contains(id))
                        changed.Add(id);
                }
            }
            // Natural ground again: nobody's (Voxel Vision).
            foreach ((ulong id, List<int> list) in reverted)
                VoxelOwnership.Set(zone, id, list, _ => false, 0);
            return changed;
        }

        // ---- temporary destruction on build sites (0.695 Play Mode; TASKS 2.1 / 2.6) ------------------------------------

        /// <summary>Does the build layer (1) hold a solid voxel with a material here? Callers hold <see cref="sync"/>.</summary>
        private static bool BuildSolid(uint zone, ulong id, int index)
            => Of(zone).TryGetValue(Key(id, BuildLayer), out Overlay build)
               && (build.Blocks.Flags[index] & 1) != 0 && build.Blocks.Materials[index] != 0;

        /// <summary>Does the build layer (1) set this voxel at all (solid, carved or a vertex)? Callers hold <see cref="sync"/>.</summary>
        private static bool BuildHas(uint zone, ulong id, int index)
            => Of(zone).TryGetValue(Key(id, BuildLayer), out Overlay build) && build.Blocks.Flags[index] != 0;

        /// <summary>
        /// Visits the voxels whose centres lie in a vertical cylinder (global dm centre, radius across x / z, half height up
        /// and down) — the Linking Area's shape (StoryTools.InArea) — as (cell, index, global centre). Callers hold
        /// <see cref="sync"/>.
        /// </summary>
        private static void ForCylinder((double X, double Y, double Z) c, double radius, double halfHeight,
            Action<ulong, int, double, double, double> visit)
        {
            long x0 = (long)Math.Floor((c.X - radius) / VoxelSize), x1 = (long)Math.Floor((c.X + radius) / VoxelSize);
            long y0 = (long)Math.Floor((c.Y - halfHeight) / VoxelSize), y1 = (long)Math.Floor((c.Y + halfHeight) / VoxelSize);
            long z0 = (long)Math.Floor((c.Z - radius) / VoxelSize), z1 = (long)Math.Floor((c.Z + radius) / VoxelSize);
            double r2 = radius * radius;
            for (long vx = x0; vx <= x1; vx++)
                for (long vz = z0; vz <= z1; vz++)
                {
                    double x = (vx + 0.5) * VoxelSize, z = (vz + 0.5) * VoxelSize;
                    if ((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z) > r2)
                        continue;
                    for (long vy = y0; vy <= y1; vy++)
                    {
                        double y = (vy + 0.5) * VoxelSize;
                        if (Math.Abs(y - c.Y) > halfHeight)
                            continue;
                        (ulong cell, int index) = Locate(vx, vy, vz);
                        visit(cell, index, x, y, z);
                    }
                }
        }

        /// <summary>
        /// The Linking Area's "...Destroy Voxels in this area." (577548; P6185): the building voxels (layer 1, solid) inside
        /// the area's cylinder are covered by air in the destruction layer (2), the generated ground is left alone, and one
        /// pending heal is queued for the whole area (<see cref="AreaDestructionHeal"/>; it heals inside the site and does
        /// not wait for later destructions: <see cref="HealQueue.IgnoresLater"/>, P6205). The owner's layer 1 is never
        /// written, so their build comes back exactly when the destruction heals (the developer's model: a destroy adds
        /// an empty-space volume on the top layer only, and a heal removes that volume again, P6204).
        /// <para>
        /// <b>Inferred</b> (TASKS 2.6 open question): only player-set voxels are destroyed — the developer's note that
        /// the heal covers only player-set voxels and does not bring back the terrain that was there before (P6201) is
        /// read as: the area action works on what the builder placed, so an area that reaches into the ground does not
        /// dig a pit under the
        /// site. Live may have carved the natural ground too. <paramref name="allowed"/> (global dm) keeps voxels where
        /// destruction is not allowed (row 102 / Play Mode Rules) out.
        /// </para>
        /// Returns the cells changed and the voxels destroyed.
        /// </summary>
        public static (List<ulong> Cells, int Voxels) DestroyArea(uint zone, (double X, double Y, double Z) centre, double radius,
            double halfHeight, Func<double, double, double, bool> allowed = null)
        {
            var cells = new HashSet<ulong>();
            int changed = 0;
            lock (sync)
            {
                ForCylinder(centre, radius, halfHeight, (id, index, x, y, z) =>
                {
                    if (!BuildSolid(zone, id, index) || (allowed != null && !allowed(x, y, z)))
                        return;
                    if (!Of(zone).TryGetValue(Key(id, DigLayer), out Overlay overlay))
                        Of(zone)[Key(id, DigLayer)] = overlay = new Overlay();
                    if ((overlay.Blocks.Flags[index] & 1) != 0 && overlay.Blocks.Materials[index] == 0)
                        return;   // already destroyed
                    overlay.Blocks.SetSolid(index, 0);
                    cells.Add(id);
                    changed++;
                });
                foreach (ulong id in cells)
                {
                    ulong digKey = Key(id, DigLayer);
                    Overlay overlay = Of(zone)[digKey];
                    overlay.Version++;
                    MarkDirty(zone, digKey, overlay);
                }
            }
            if (cells.Count > 0)
                HealQueue.AddCylinder(zone, centre, radius, halfHeight, cells, AreaDestructionHeal,
                    HealQueue.HealsInSites | HealQueue.IgnoresLater);
            return (cells.ToList(), changed);
        }

        /// <summary>
        /// The Linking Area's "...Heal Voxels in this area." (577549; P6185): every destruction-layer (2) voxel inside the
        /// area's cylinder is dropped, so what lies under it shows again — the owner's building, and the ground where the
        /// owner had not dug (the heal only removes the empty-space volume and touches no other layer, so it never puts
        /// terrain back into a build site, P6204; it is for player-set voxels only, P6201).
        /// The owner's own layer 1 (including space they dug) is not touched. Pending heals stay queued (a heal cancels
        /// nothing, P6205); when due they find nothing left or heal a later destruction early, as on live.
        /// Ore veins (composed under layer 2) are cleared from sites when they are placed. Returns the cells changed.
        /// </summary>
        public static (List<ulong> Cells, int Voxels) HealArea(uint zone, (double X, double Y, double Z) centre, double radius, double halfHeight)
        {
            var cells = new HashSet<ulong>();
            int changed = 0;
            lock (sync)
            {
                var store = Of(zone);
                ForCylinder(centre, radius, halfHeight, (id, index, x, y, z) =>
                {
                    if (!store.TryGetValue(Key(id, DigLayer), out Overlay overlay) || overlay.Blocks.Flags[index] == 0)
                        return;
                    overlay.Blocks.Flags[index] = 0;
                    overlay.Blocks.Materials[index] = 0;
                    cells.Add(id);
                    changed++;
                });
                foreach (ulong id in cells)
                {
                    ulong digKey = Key(id, DigLayer);
                    Overlay overlay = store[digKey];
                    overlay.Version++;
                    MarkDirty(zone, digKey, overlay);
                }
            }
            return (cells.ToList(), changed);
        }
    }
}
