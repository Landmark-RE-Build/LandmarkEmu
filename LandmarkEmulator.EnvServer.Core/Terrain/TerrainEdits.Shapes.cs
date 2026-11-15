// TerrainEdits.Shapes.cs: part of the partial class TerrainEdits (main file: TerrainEdits.cs).
//
// Server-made terrain shapes: the dig sphere outside build sites, the dev test ball, and the surface work behind them
// (smoothing shell, hole-wall vertices on the generated ground, vertex placement and the ground-minus-holes density).
// The tuning statics with initialisers (RimMode, OffsetMode, ShellMaterial) stay in the main file.

namespace LandmarkEmulator.EnvServer.Terrain
{
    public static partial class TerrainEdits
    {
        /// <summary>
        /// Sets every voxel within <paramref name="radius"/> (world units) of a global point to air (material 0) or to
        /// <paramref name="material"/>, then gives the new surface its vertices (<see cref="SurfaceVertices"/>). Returns the
        /// cells changed and how many voxels changed.
        /// <para>
        /// Where a voxel is: the client samples its generated ground at the voxel's CORNER (cell corner + index × 0.4 m,
        /// ContinentMapHeightmapTerrain::getContourDataRegular FUN_1440873e0) and puts the cube [i, i+1]³'s surface vertex
        /// at i + offset (ContourEx FUN_142ac4590), so a voxel is inside the sphere when its corner is (<see cref="OffsetMode"/>
        /// <see cref="SurfaceMode"/>, the default). The old modes tested the voxel's centre, half a voxel off the frame the
        /// vertices are drawn in (docs/terrain.md "How the client draws a dig").
        /// </para>
        /// <para>
        /// Temporary destruction on build sites (0.695 Play Mode; TASKS 2.1 / 2.6):
        /// <paramref name="allowed"/> (global dm voxel centre → may this voxel be destroyed?) keeps the sphere out of
        /// places where destruction is not allowed — sites in Edit Mode, sites whose Play Mode Rules block it, Linking Areas
        /// set to Blocked — so a blast at a site's edge stops at the boundary. <paramref name="carveBuilds"/> also carves
        /// building voxels (layer 1) that stand above the generated ground (the open-air skip below would leave them),
        /// without touching their ownership: the destruction lies on top in layer 2 (an empty-space volume on the top
        /// layer, dev 28 Jul 2016, P6204) and the owner's voxels come back when it heals.
        /// <paramref name="healDelay"/>: the effect's own heal time (dynamite 100 s, P6037); default
        /// <see cref="RegenerationDelay"/>.
        /// </para>
        /// </summary>
        public static (List<ulong> Cells, int Voxels) Sphere(Vector3 local, double radius, ushort material, uint zone = 0,
            Dictionary<ushort, int> oreMined = null, HashSet<ulong> oreCells = null, uint layer = DigLayer,
            Func<double, double, double, bool> allowed = null, bool carveBuilds = false, TimeSpan? healDelay = null)
        {
            (double gx, double gy, double gz) = ToGlobal(local);
            var cells = new HashSet<ulong>();
            var touched = new Dictionary<ulong, List<int>>();
            int changed = 0;
            double r2 = radius * radius;
            bool corners = OffsetMode >= SurfaceMode;
            // The point of a voxel the sphere tests: its corner (the client's sample), or its centre in the old modes.
            double at = corners ? 0 : 0.5;
            long x0 = (long)Math.Floor((gx - radius) / VoxelSize) - 1, x1 = (long)Math.Floor((gx + radius) / VoxelSize) + 1;
            long y0 = (long)Math.Floor((gy - radius) / VoxelSize) - 1, y1 = (long)Math.Floor((gy + radius) / VoxelSize) + 1;
            long z0 = (long)Math.Floor((gz - radius) / VoxelSize) - 1, z1 = (long)Math.Floor((gz + radius) / VoxelSize) + 1;
            lock (sync)
            {
                for (long vx = x0; vx <= x1; vx++)
                    for (long vy = y0; vy <= y1; vy++)
                        for (long vz = z0; vz <= z1; vz++)
                        {
                            double cx = (vx + at) * VoxelSize - gx, cy = (vy + at) * VoxelSize - gy,
                                cz = (vz + at) * VoxelSize - gz;
                            if (cx * cx + cy * cy + cz * cz > r2)
                                continue;
                            // Site rules (and every other permission test) look at the voxel's centre, as for building.
                            if (allowed != null && !allowed((vx + 0.5) * VoxelSize, (vy + 0.5) * VoxelSize, (vz + 0.5) * VoxelSize))
                                continue;
                            (ulong id, int index) = Locate(vx, vy, vz);
                            // Building under the destruction (only on build sites: layer 1 holds nothing elsewhere).
                            bool building = carveBuilds && layer == DigLayer && BuildSolid(zone, id, index);
                            if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                                Of(zone)[Key(id, layer)] = overlay = new Overlay();
                            // Already this material (a vertex-only voxel, flag 2, is still the generated ground).
                            if ((overlay.Blocks.Flags[index] & 1) != 0 && overlay.Blocks.Materials[index] == material)
                                continue;
                            // Carving only touches ground: voxels clearly in open air (well above the generated surface)
                            // stay unset, so less is sent. Near the surface everything is carved explicitly: the baked
                            // height grid is coarse, and on slopes and mountains a skipped voxel the client still has as
                            // solid left fragments of the old surface floating over the hole (and hid the mining ring).
                            // A building voxel standing in the open air is carved all the same (site destruction).
                            if (material == 0 && !building && (overlay.Blocks.Flags[index] & 1) == 0
                                && AboveGround(vx, vy, vz, zone, OpenAirMargin, at))
                                continue;
                            // Carving an untouched voxel of an ore vein: that ore is what the swing digs out.
                            if (material == 0 && oreMined != null && (overlay.Blocks.Flags[index] & 1) == 0
                                && OreVeins.OreAt(id, index, zone) is ushort ore and not 0)
                            {
                                oreMined[ore] = oreMined.GetValueOrDefault(ore) + 1;
                                oreCells?.Add(id);
                            }
                            if (corners && material == 0)
                            {
                                // Air without a vertex of its own: SurfaceVertices gives one to every voxel whose cube
                                // the new surface runs through (a centre vertex here would be a 0.4 m step).
                                overlay.Blocks.Flags[index] = 1;
                                overlay.Blocks.Materials[index] = 0;
                            }
                            else
                                overlay.Blocks.SetSolid(index, material);
                            cells.Add(id);
                            changed++;
                            // The owner keeps their building voxels (Voxel Vision): only the ground is nobody's.
                            if (building)
                                continue;
                            if (!touched.TryGetValue(id, out var list))
                                touched[id] = list = new List<int>();
                            list.Add(index);
                        }
                if (corners)
                {
                    // The other holes still open around this one (pending heals) shape the surface too.
                    var holes = layer == DigLayer ? HealQueue.SpheresNear(zone, (gx, gy, gz), radius, 2 * VoxelSize)
                        : new List<(double X, double Y, double Z, double Radius)>();
                    holes.Add((gx, gy, gz, radius));
                    SurfaceVertices((gx, gy, gz), radius, holes, cells, zone, layer, allowed);
                }
                else
                    SmoothOffsets(gx, gy, gz, radius, cells, zone, layer, allowed);
                foreach (ulong id in cells)
                {
                    ulong key = Key(id, layer);
                    Overlay overlay = Of(zone)[key];
                    overlay.Version++;
                    MarkDirty(zone, key, overlay);
                }
            }
            // Destruction heals at its own time, never postponed by later digs (HealQueue).
            if (layer == DigLayer && cells.Count > 0)
                HealQueue.Add(zone, (gx, gy, gz), radius, cells, healDelay ?? RegenerationDelay);
            // Dug ground belongs to nobody (Voxel Vision).
            foreach ((ulong id, List<int> list) in touched)
                VoxelOwnership.Set(zone, id, list, _ => false, 0);
            return (cells.ToList(), changed);
        }

        /// <summary>How far above the baked ground height a voxel must be to count as certainly air, metres.</summary>
        private const float OpenAirMargin = 2f;

        /// <summary>
        /// Is a voxel's point (<paramref name="at"/> 0.5 = its centre, 0 = its corner, the client's sample) above the
        /// generated ground (baked height grid) by more than <paramref name="margin"/> metres (default: one voxel), i.e.
        /// already air?
        /// </summary>
        private static bool AboveGround(long vx, long vy, long vz, uint zone, float margin = -1f, double at = 0.5)
        {
            float lx = (float)(((vx + at) * VoxelSize - TerrainStore.ZoneOrigin.X) / 10),
                ly = (float)(((vy + at) * VoxelSize - TerrainStore.ZoneOrigin.Y) / 10),
                lz = (float)(((vz + at) * VoxelSize - TerrainStore.ZoneOrigin.Z) / 10);
            if (margin < 0)
                margin = (float)(VoxelSize / 10);
            return TerrainHeights.HeightAt(lx, lz, zone) is float ground && ly > ground + margin;
        }

        /// <summary>
        /// Test (dev "ball"): a solid ball of <paramref name="material"/> fully described by the overlay: solid voxels
        /// inside, explicit air outside, and every voxel within 1.2 voxels of the surface given a vertex on it.
        /// </summary>
        public static List<ulong> Ball(Vector3 local, double radius, ushort material, uint zone = 0, uint layer = PoiLayer)
        {
            (double gx, double gy, double gz) = ToGlobal(local);
            var cells = new HashSet<ulong>();
            double reach = radius + VoxelSize * 1.5;
            lock (sync)
            {
                for (long vx = (long)Math.Floor((gx - reach) / VoxelSize); vx <= (long)Math.Floor((gx + reach) / VoxelSize); vx++)
                    for (long vy = (long)Math.Floor((gy - reach) / VoxelSize); vy <= (long)Math.Floor((gy + reach) / VoxelSize); vy++)
                        for (long vz = (long)Math.Floor((gz - reach) / VoxelSize); vz <= (long)Math.Floor((gz + reach) / VoxelSize); vz++)
                        {
                            double cx = (vx + 0.5) * VoxelSize - gx, cy = (vy + 0.5) * VoxelSize - gy, cz = (vz + 0.5) * VoxelSize - gz;
                            double d = Math.Sqrt(cx * cx + cy * cy + cz * cz);
                            bool inside = d <= radius, near = Math.Abs(d - radius) <= VoxelSize * 1.2;
                            if (!inside && !near)
                                continue;
                            (ulong id, int index) = Locate(vx, vy, vz);
                            if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                                Of(zone)[Key(id, layer)] = overlay = new Overlay();
                            overlay.Blocks.SetSolid(index, inside ? material : (ushort)0);
                            if (near && d > 1e-6)
                            {
                                double k = radius / d;
                                overlay.Blocks.Offsets[index * 3] = OffsetByte((gx + cx * k) / VoxelSize - vx);
                                overlay.Blocks.Offsets[index * 3 + 1] = OffsetByte((gy + cy * k) / VoxelSize - vy);
                                overlay.Blocks.Offsets[index * 3 + 2] = OffsetByte((gz + cz * k) / VoxelSize - vz);
                            }
                            cells.Add(id);
                        }
                foreach (ulong id in cells)
                {
                    ulong key = Key(id, layer);
                    Overlay overlay = Of(zone)[key];
                    overlay.Version++;
                    MarkDirty(zone, key, overlay);
                }
            }
            return cells.ToList();
        }

        /// <summary>
        /// How deep below the generated surface the smoothing shell may add solid voxels (metres) on a landscape
        /// without cave data; with it the shell goes anywhere the caves leave rock.
        /// </summary>
        private const float ShellDepth = 4f;

        private static bool CavesKnown(uint zone) => CavePieces.HasData(zone);

        /// <summary>
        /// A voxel's surface-vertex coordinate (voxel units from its corner, -1..2) as stored: round((u + 1) × 85)
        /// (client FUN_142a0d650 constants: clamp -1..2, × 85, + 0.5). 0.5 (centre) ≈ 128.
        /// </summary>
        public static byte OffsetByte(double u) => (byte)Math.Floor((Math.Clamp(u, -1, 2) + 1) * 85 + 0.5);

        /// <summary>
        /// Gives the air voxels on a carved sphere's boundary (inside, with a 6-neighbour outside) a surface offset at
        /// the nearest point of the sphere, so the client's mesher draws a round hole instead of 0.4 m steps.
        /// </summary>
        /// <remarks>
        /// Voxels <paramref name="allowed"/> refuses (global dm centre) are left alone, as in <see cref="Sphere"/>. No solid
        /// shell voxel is put where the build layer (1) has anything: on a build site the shell would otherwise cover the
        /// owner's own material or fill the owner's own dug space with ground until the heal (layer 2 lies on top).
        /// </remarks>
        private static void SmoothOffsets(double gx, double gy, double gz, double radius, HashSet<ulong> cells, uint zone = 0,
            uint layer = DigLayer, Func<double, double, double, bool> allowed = null)
        {
            if (OffsetMode == 0)
                return;
            double r2 = radius * radius;
            bool Inside(long vx, long vy, long vz)
            {
                double cx = (vx + 0.5) * VoxelSize - gx, cy = (vy + 0.5) * VoxelSize - gy, cz = (vz + 0.5) * VoxelSize - gz;
                return cx * cx + cy * cy + cz * cz <= r2;
            }
            double reach = radius + VoxelSize * 1.5;
            long x0 = (long)Math.Floor((gx - reach) / VoxelSize), x1 = (long)Math.Floor((gx + reach) / VoxelSize);
            long y0 = (long)Math.Floor((gy - reach) / VoxelSize), y1 = (long)Math.Floor((gy + reach) / VoxelSize);
            long z0 = (long)Math.Floor((gz - reach) / VoxelSize), z1 = (long)Math.Floor((gz + reach) / VoxelSize);
            bool shell = OffsetMode >= 5;
            bool NearSurface(long vx, long vy, long vz)
            {
                double cx = (vx + 0.5) * VoxelSize - gx, cy = (vy + 0.5) * VoxelSize - gy, cz = (vz + 0.5) * VoxelSize - gz;
                return Math.Abs(Math.Sqrt(cx * cx + cy * cy + cz * cz) - radius) <= VoxelSize * 1.2;
            }
            for (long vx = x0; vx <= x1; vx++)
                for (long vy = y0; vy <= y1; vy++)
                    for (long vz = z0; vz <= z1; vz++)
                    {
                        bool inside = Inside(vx, vy, vz);
                        bool boundary = NearSurface(vx, vy, vz);
                        if (!boundary || (!inside && !shell) || (inside && OffsetMode == 6))
                            continue;
                        if (allowed != null && !allowed((vx + 0.5) * VoxelSize, (vy + 0.5) * VoxelSize, (vz + 0.5) * VoxelSize))
                            continue;
                        double cx = (vx + 0.5) * VoxelSize - gx, cy = (vy + 0.5) * VoxelSize - gy, cz = (vz + 0.5) * VoxelSize - gz;
                        double length = Math.Sqrt(cx * cx + cy * cy + cz * cz);
                        if (length < 1e-6)
                            continue;
                        double k = radius / length;
                        // Surface point relative to the voxel's corner, in voxel units (0..1).
                        double ux = (gx + cx * k) / VoxelSize - vx, uy = (gy + cy * k) / VoxelSize - vy, uz = (gz + cz * k) / VoxelSize - vz;
                        // Rim: a sphere point at or above the generated ground would stick up out of the grass. Skipping such
                        // voxels (RimMode 0) left them with centre vertices: a notched rim. RimMode 1 (default) puts their
                        // vertex on the ground surface (same x/z, the ground's height) so the wall meets the terrain cleanly.
                        {
                            float sx = (float)((gx + cx * k - TerrainStore.ZoneOrigin.X) / 10), sy = (float)((gy + cy * k - TerrainStore.ZoneOrigin.Y) / 10),
                                sz = (float)((gz + cz * k - TerrainStore.ZoneOrigin.Z) / 10);
                            if (TerrainHeights.HeightAt(sx, sz, zone) is float surfaceY && sy > surfaceY - 0.25f)
                            {
                                if (RimMode == 0)
                                    continue;
                                double groundGlobalY = (surfaceY - 0.25f) * 10 + TerrainStore.ZoneOrigin.Y;
                                uy = groundGlobalY / VoxelSize - vy;
                                // A vertex more than a voxel outside its own voxel can't be drawn; such voxels are left alone.
                                if (uy < -1 || uy > 2)
                                    continue;
                            }
                        }
                        byte B(double u) => OffsetByte(u);
                        int order = OffsetMode >= 5 ? 1 : OffsetMode;
                        (byte a, byte b, byte c) = order switch
                        {
                            2 => (B(uy), B(ux), B(uz)),
                            3 => (B(uz), B(uy), B(ux)),
                            4 => (B(ux), B(uz), B(uy)),
                            _ => (B(ux), B(uy), B(uz)),
                        };
                        (ulong id, int index) = Locate(vx, vy, vz);
                        if (!Of(zone).TryGetValue(Key(id, layer), out Overlay overlay))
                        {
                            if (inside)
                                continue;
                            Of(zone)[Key(id, layer)] = overlay = new Overlay();
                        }
                        if (!inside)
                        {
                            float lx = (float)(((vx + 0.5) * VoxelSize - TerrainStore.ZoneOrigin.X) / 10),
                                ly = (float)(((vy + 0.5) * VoxelSize - TerrainStore.ZoneOrigin.Y) / 10),
                                lz = (float)(((vz + 0.5) * VoxelSize - TerrainStore.ZoneOrigin.Z) / 10);
                            // Only where the generated ground is solid: below the surface and not in the client's
                            // caves (CavePieces). Without the cave check a shell filled cave air with new voxels
                            // around every swing underground (2026-10-11).
                            if (TerrainHeights.HeightAt(lx, lz, zone) is not float ground || ly > ground - 0.6f
                                || (ly < ground - ShellDepth && !CavesKnown(zone))
                                || CavePieces.IsAir((vx + 0.5) * VoxelSize, (vy + 0.5) * VoxelSize, (vz + 0.5) * VoxelSize, zone))
                                continue;
                            // Solid shell: keep an edited voxel's material; generated ground gets either a guessed
                            // material (mode 5/6) or only a vertex (mode 7: flag 2, the client keeps its material).
                            if ((overlay.Blocks.Flags[index] & 1) != 0 && overlay.Blocks.Materials[index] == 0)
                                continue;
                            // The owner's building or digging (layer 1) under it: no ground shell over it.
                            if (layer == DigLayer && BuildHas(zone, id, index))
                                continue;
                            if ((overlay.Blocks.Flags[index] & 1) == 0)
                            {
                                {
                                    // Ground the hole's surface runs through: the biome's cave floor material where
                                    // the surface faces up (voxel below the centre), its wall material elsewhere.
                                    overlay.Blocks.SetSolid(index, ShellMaterial);
                                }
                            }
                        }
                        else if ((overlay.Blocks.Flags[index] & 1) == 0)
                            continue;
                        if ((overlay.Blocks.Flags[index] & 2) != 0 && !(overlay.Blocks.Offsets[index * 3] == BlockData.CentreOffset
                            && overlay.Blocks.Offsets[index * 3 + 1] == BlockData.CentreOffset && overlay.Blocks.Offsets[index * 3 + 2] == BlockData.CentreOffset))
                        {
                            // Overlapping holes: keep the vertex nearer the voxel centre (the union's nearer surface).
                            double Old(int k) => overlay.Blocks.Offsets[index * 3 + k] / 85.0 - 1 - 0.5;
                            double oldDistance = Old(0) * Old(0) + Old(1) * Old(1) + Old(2) * Old(2);
                            double newDistance = (ux - 0.5) * (ux - 0.5) + (uy - 0.5) * (uy - 0.5) + (uz - 0.5) * (uz - 0.5);
                            if (oldDistance < newDistance)
                                continue;
                        }
                        overlay.Blocks.Flags[index] |= 2;
                        overlay.Blocks.Offsets[index * 3] = a;
                        overlay.Blocks.Offsets[index * 3 + 1] = b;
                        overlay.Blocks.Offsets[index * 3 + 2] = c;
                        cells.Add(id);
                    }
        }

        /// <summary>
        /// The surface of a dig the way the client draws the unmodified world (docs/terrain.md "How the client draws a
        /// dig"): every cube [i, i+1]³ that has a corner inside the dug sphere and solid / air corners both gets, at its
        /// corner voxel i, the mass point of the crossings on its 12 edges as its vertex — what the client's own generator
        /// writes for its ground (ContinentMapHeightmapTerrain::SmoothContourData FUN_144086430: linear crossing of the
        /// density on each edge whose ends differ, averaged, flag 2 + offset byte). The mesher (ContourEx FUN_142ac4590)
        /// joins the vertices of the four cubes around every edge whose two voxels differ, so a cube left without one
        /// is drawn at its centre: the 0.4 m stair steps players saw in pick holes (2026-10-18).
        /// <para>
        /// The density along an edge is the ground minus every open hole: min(ground height − y, distance to each sphere
        /// centre − its radius) (dm; the baked height grid for the ground, cave air as air), so overlapping swings make
        /// one smooth shaft and the rim meets the ground. Corners whose state comes from the block layers (carved air,
        /// building, stamps) take the holes' distance only; where the estimate disagrees with the corner's state the
        /// crossing falls in the middle of the edge.
        /// </para>
        /// <para>
        /// Voxels on the solid side get a <b>vertex-only</b> voxel (flag 2, no material): the client keeps its own
        /// generated material there and only moves the vertex (getBlockContourData FUN_142aa8830; layers merge per bit,
        /// FUN_1440498d0), as its own smooth brushes (spheres, lines, fills) send them (docs/terrain.md "Vertex-only voxels").
        /// So no rock is ever added and the hole's walls keep the ground's own materials. Cubes the sphere cleared
        /// completely lose a vertex an earlier swing gave them (less to send). Voxels <paramref name="allowed"/> refuses
        /// and voxels where the build layer has anything are left alone.
        /// </para>
        /// Callers hold <see cref="sync"/>. Returns the vertices written.
        /// </summary>
        private static int SurfaceVertices((double X, double Y, double Z) centre, double radius,
            List<(double X, double Y, double Z, double Radius)> holes, HashSet<ulong> cells, uint zone, uint layer,
            Func<double, double, double, bool> allowed)
        {
            // Cubes with a corner that can be inside the sphere, and their corner samples (one more along each axis).
            long x0 = (long)Math.Floor((centre.X - radius) / VoxelSize) - 1, x1 = (long)Math.Floor((centre.X + radius) / VoxelSize);
            long y0 = (long)Math.Floor((centre.Y - radius) / VoxelSize) - 1, y1 = (long)Math.Floor((centre.Y + radius) / VoxelSize);
            long z0 = (long)Math.Floor((centre.Z - radius) / VoxelSize) - 1, z1 = (long)Math.Floor((centre.Z + radius) / VoxelSize);
            int nx = (int)(x1 - x0 + 2), ny = (int)(y1 - y0 + 2), nz = (int)(z1 - z0 + 2);
            var solid = new bool[nx * ny * nz];
            var density = new double[nx * ny * nz];
            var inside = new bool[nx * ny * nz];
            // A corner whose state the density estimate did not explain (its crossing goes mid-edge, with no plane).
            var guessed = new bool[nx * ny * nz];
            int At(int i, int j, int k) => i + nx * (j + ny * k);

            var overlays = new Dictionary<ulong, Overlay>();
            Overlay Get(ulong id, uint l)
            {
                ulong key = Key(id, l);
                if (!overlays.TryGetValue(key, out Overlay o))
                {
                    Of(zone).TryGetValue(key, out o);
                    overlays[key] = o;
                }
                return o;
            }
            var ground = new Dictionary<(long, long), double>();
            double GroundY(long sx, long sz)
            {
                if (!ground.TryGetValue((sx, sz), out double y))
                {
                    float lx = (float)((sx * VoxelSize - TerrainStore.ZoneOrigin.X) / 10), lz = (float)((sz * VoxelSize - TerrainStore.ZoneOrigin.Z) / 10);
                    ground[(sx, sz)] = y = TerrainHeights.HeightAt(lx, lz, zone) is float h ? h * 10.0 + TerrainStore.ZoneOrigin.Y : double.NaN;
                }
                return y;
            }

            for (int k = 0; k < nz; k++)
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        long sx = x0 + i, sy = y0 + j, sz = z0 + k;
                        double px = sx * VoxelSize, py = sy * VoxelSize, pz = sz * VoxelSize;
                        (ulong id, int index) = Locate(sx, sy, sz);
                        // The block layers as the client merges them: the highest layer with a material decides.
                        bool? set = null;
                        for (uint l = LayerCount; l-- > 0;)
                            if (Get(id, l) is Overlay o && (o.Blocks.Flags[index] & 1) != 0)
                            {
                                ushort m = o.Blocks.Materials[index];
                                set = m != 0 && m != VoxelTemplate.InteriorAir;
                                break;
                            }
                        double hole = double.PositiveInfinity;
                        foreach (var h in holes)
                            hole = Math.Min(hole, Math.Sqrt((px - h.X) * (px - h.X) + (py - h.Y) * (py - h.Y) + (pz - h.Z) * (pz - h.Z)) - h.Radius);
                        double own = Math.Sqrt((px - centre.X) * (px - centre.X) + (py - centre.Y) * (py - centre.Y) + (pz - centre.Z) * (pz - centre.Z));
                        int a = At(i, j, k);
                        inside[a] = own <= radius;
                        bool isSolid;
                        double value;
                        if (set is bool blockSolid)
                        {
                            isSolid = blockSolid;
                            value = hole;
                        }
                        else
                        {
                            // The generated world: solid up to the ground (the client's sample rule), except cave air.
                            double groundY = GroundY(sx, sz);
                            double g = double.IsNaN(groundY) ? double.PositiveInfinity : groundY - py;
                            bool cave = g >= 0 && CavePieces.IsAir(px, py, pz, zone);
                            isSolid = g >= 0 && !cave;
                            value = Math.Min(hole, cave ? -VoxelSize / 2 : g);
                        }
                        if (isSolid && value <= 0 || !isSolid && value > 0)
                        {
                            value = isSolid ? VoxelSize / 2 : -VoxelSize / 2;
                            guessed[a] = true;
                        }
                        solid[a] = isSolid;
                        density[a] = value;
                    }

            var crossings = new Vector3[12];
            var planePoints = new Vector3[12];
            var planeNormals = new Vector3[12];
            int written = 0;
            for (int k = 0; k < nz - 1; k++)
                for (int j = 0; j < ny - 1; j++)
                    for (int i = 0; i < nx - 1; i++)
                    {
                        bool touches = false;
                        int solids = 0;
                        for (int d = 0; d < 8; d++)
                        {
                            int c = At(i + (d & 1), j + (d >> 1 & 1), k + (d >> 2));
                            touches |= inside[c];
                            if (solid[c])
                                solids++;
                        }
                        if (!touches)
                            continue;
                        long sx = x0 + i, sy = y0 + j, sz = z0 + k;
                        if (allowed != null && !allowed((sx + 0.5) * VoxelSize, (sy + 0.5) * VoxelSize, (sz + 0.5) * VoxelSize))
                            continue;
                        (ulong id, int index) = Locate(sx, sy, sz);
                        // The owner's building or digging (layer 1) at this voxel keeps its own vertex.
                        if (layer == DigLayer && BuildHas(zone, id, index))
                            continue;
                        Of(zone).TryGetValue(Key(id, layer), out Overlay overlay);
                        if (solids == 0 || solids == 8)
                        {
                            // No surface in this cube any more: a vertex an earlier swing left here is not needed.
                            if (overlay != null && (overlay.Blocks.Flags[index] & 2) != 0)
                            {
                                overlay.Blocks.Flags[index] &= 1;
                                cells.Add(id);
                            }
                            continue;
                        }
                        // The crossings: linear in the density on each edge whose corners differ (the generator's rule).
                        int n = 0, planes = 0;
                        bool trusted = true;
                        for (int d = 0; d < 8; d++)
                            for (int bit = 1; bit <= 4; bit <<= 1)
                            {
                                if ((d & bit) != 0)
                                    continue;
                                int e = d | bit;
                                int ca = At(i + (d & 1), j + (d >> 1 & 1), k + (d >> 2)), cb = At(i + (e & 1), j + (e >> 1 & 1), k + (e >> 2));
                                if (solid[ca] == solid[cb])
                                    continue;
                                double t = Math.Clamp(density[ca] / (density[ca] - density[cb]), 0, 1);
                                var q = new Vector3((float)((d & 1) + ((e & 1) - (d & 1)) * t), (float)((d >> 1 & 1) + ((e >> 1 & 1) - (d >> 1 & 1)) * t),
                                    (float)((d >> 2) + ((e >> 2) - (d >> 2)) * t));
                                crossings[n++] = q;
                                trusted &= !guessed[ca] && !guessed[cb];
                                if (Field((sx + (double)q.X) * VoxelSize, (sy + (double)q.Y) * VoxelSize, (sz + (double)q.Z) * VoxelSize, holes, zone) is { } at
                                    && at.Gradient.LengthSquared() > 1e-12)
                                {
                                    planePoints[planes] = q;
                                    planeNormals[planes++] = Vector3.Normalize(at.Gradient);
                                }
                            }
                        long ox = sx, oy = sy, oz = sz;
                        Vector3 u = PlaceVertex(crossings, n, planePoints, planeNormals, trusted ? planes : 0,
                            c => Field((ox + (double)c.X) * VoxelSize, (oy + (double)c.Y) * VoxelSize, (oz + (double)c.Z) * VoxelSize, holes, zone));
                        byte bx = OffsetByte(u.X), by = OffsetByte(u.Y), bz = OffsetByte(u.Z);
                        if (overlay == null)
                            Of(zone)[Key(id, layer)] = overlay = new Overlay();
                        BlockData blocks = overlay.Blocks;
                        if ((blocks.Flags[index] & 2) != 0 && blocks.Offsets[index * 3] == bx && blocks.Offsets[index * 3 + 1] == by
                            && blocks.Offsets[index * 3 + 2] == bz)
                            continue;
                        blocks.Flags[index] |= 2;
                        blocks.Offsets[index * 3] = bx;
                        blocks.Offsets[index * 3 + 1] = by;
                        blocks.Offsets[index * 3 + 2] = bz;
                        cells.Add(id);
                        written++;
                    }
            return written;
        }

        /// <summary>
        /// A cube's vertex (cube-local voxel units) from its edge crossings. The mass point of the crossings is what the
        /// client's generator uses (SmoothContourData); on the small spheres of a pick (2.5 voxels) it sits a third of a
        /// voxel inside the curve. So, where the density is known (<paramref name="planes"/> &gt; 0), the vertex is moved
        /// onto the surface: first onto the tangent planes at the crossings (their least-squares point, reached from the
        /// mass point by averaged projections, as VoxelFarm's own QEF places vertices where block data meets the generated
        /// ground: getBlockContourData FUN_142aa8830 → FUN_142aa2900 … FUN_142aa5700), which gives a rim its edge where a
        /// wall meets the ground; if that point is not on the surface (thin tips, near-parallel planes), the mass point
        /// projected onto the nearest surface along the density's gradient; the mass point itself if neither is nearer.
        /// Kept within half a voxel of the cube.
        /// </summary>
        private static Vector3 PlaceVertex(Vector3[] crossings, int n, Vector3[] points, Vector3[] normals, int planes,
            Func<Vector3, (double Value, Vector3 Gradient)?> field)
        {
            var low = new Vector3(-0.5f);
            var high = new Vector3(1.5f);
            Vector3 mass = Vector3.Zero;
            for (int c = 0; c < n; c++)
                mass += crossings[c];
            mass /= n;
            if (planes == 0)
                return mass;
            // Distance to the surface (voxels) by the density and its gradient.
            double Off(Vector3 v) => field(v) is { } f && f.Gradient.Length() > 1e-6
                ? Math.Abs(f.Value) / VoxelSize / f.Gradient.Length() : double.PositiveInfinity;

            Vector3 planar = mass;
            for (int iteration = 0; iteration < 32; iteration++)
            {
                Vector3 step = Vector3.Zero;
                for (int p = 0; p < planes; p++)
                    step += normals[p] * Vector3.Dot(normals[p], planar - points[p]);
                planar -= step / planes;
            }
            planar = Vector3.Clamp(planar, low, high);
            if (Off(planar) <= 0.05)
                return planar;

            Vector3 projected = mass;
            for (int iteration = 0; iteration < 4; iteration++)
            {
                if (field(projected) is not { } f || f.Gradient.LengthSquared() < 1e-9)
                    break;
                projected -= f.Gradient * (float)(f.Value / VoxelSize / f.Gradient.LengthSquared());
            }
            projected = Vector3.Clamp(projected, low, high);
            Vector3 best = mass;
            double bestOff = Off(mass);
            foreach (Vector3 candidate in new[] { planar, projected })
                if (Off(candidate) < bestOff)
                {
                    best = candidate;
                    bestOff = Off(candidate);
                }
            return best;
        }

        /// <summary>
        /// The ground-minus-holes density at a global point (dm, positive in the ground) and the gradient of the term that
        /// makes it there: a hole's sphere (distance to its centre − its radius; radial, unit length) or the generated
        /// ground (height − y; (∂h/∂x, −1, ∂h/∂z) from the baked heights). Null when nothing is known there.
        /// </summary>
        private static (double Value, Vector3 Gradient)? Field(double x, double y, double z, List<(double X, double Y, double Z, double Radius)> holes, uint zone)
        {
            double best = double.PositiveInfinity;
            Vector3 gradient = Vector3.Zero;
            foreach (var h in holes)
            {
                double dx = x - h.X, dy = y - h.Y, dz = z - h.Z, length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (length - h.Radius < best && length > 1e-6)
                {
                    best = length - h.Radius;
                    gradient = new Vector3((float)(dx / length), (float)(dy / length), (float)(dz / length));
                }
            }
            float lx = (float)((x - TerrainStore.ZoneOrigin.X) / 10), lz = (float)((z - TerrainStore.ZoneOrigin.Z) / 10);
            if (TerrainHeights.HeightAt(lx, lz, zone) is float h0 && h0 * 10.0 + TerrainStore.ZoneOrigin.Y - y < best)
            {
                const float d = 0.2f;
                if (TerrainHeights.HeightAt(lx + d, lz, zone) is float hx1 && TerrainHeights.HeightAt(lx - d, lz, zone) is float hx0
                    && TerrainHeights.HeightAt(lx, lz + d, zone) is float hz1 && TerrainHeights.HeightAt(lx, lz - d, zone) is float hz0)
                {
                    best = h0 * 10.0 + TerrainStore.ZoneOrigin.Y - y;
                    gradient = new Vector3((hx1 - hx0) / (2 * d), -1f, (hz1 - hz0) / (2 * d));
                }
            }
            return double.IsPositiveInfinity(best) ? null : (best, gradient);
        }
    }
}
