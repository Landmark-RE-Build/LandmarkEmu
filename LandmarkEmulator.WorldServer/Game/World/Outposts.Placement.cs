// Outposts.Placement.cs: part of the partial class Outposts (main file: Outposts.cs).
//
// Placing and stamping the ruins: the home continent's outposts at start-up, the standing spot and cells of a ruin,
// choosing live's ruin slots (one ruin per cavern first, then copies), reverting the stamps of older markers, and
// building an outpost's props (decor, Lost Chest at a chest spot, Lost Crystal).

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Outposts
    {
        /// <summary>The home continent's outposts, placed and stamped at start-up (unchanged since e181565).</summary>
        private static void LoadHome(string editsFolder)
        {
            if (!Caves.HasCaverns(Home) || !Directory.Exists(VoxelTemplate.Folder))
                return;
            RevertOldRuins(editsFolder);
            string marker = Path.Combine(editsFolder, Marker);
            var saved = new List<(int Cavern, string Ruin, (long, long, long) Corner)>();
            // Re-stamping reverted ruins (outposts695c.txt, the voxel-order fix): the same ruins in the same slots, all of
            // them stamped again, rather than a new random choice of caverns.
            string source = marker;
            bool restamp = false;
            foreach (string old in OldVoxelMarkers)
                if (!File.Exists(marker) && File.Exists(Path.Combine(editsFolder, old + ".reverted")))
                {
                    source = Path.Combine(editsFolder, old + ".reverted");
                    restamp = true;
                }
            if (File.Exists(source))
                foreach (string line in File.ReadAllLines(source))
                {
                    string[] f = line.Split('\t');
                    if (f.Length == 5)
                        saved.Add((int.Parse(f[0]), f[1], (long.Parse(f[2]), long.Parse(f[3]), long.Parse(f[4]))));
                }
            int stampedBefore = restamp ? 0 : saved.Count;
            // Only the sizes to choose slots: a decoded template is ~0.4 MB per cell (the 35 together ~6.6 GB), so each is
            // loaded when it is stamped and dropped after.
            var templates = new Dictionary<string, (uint X, uint Y, uint Z)>();
            foreach (string ruin in Ruins)
                try
                {
                    templates[ruin] = VoxelTemplate.SizeOf(Path.Combine(VoxelTemplate.Folder, ruin + ".otd"));
                }
                catch (Exception e)
                {
                    log.Warn($"Outpost ruin {ruin} unreadable: {e.Message}");
                }
            if (templates.Count == 0)
                log.Warn($"No ruin_*.otd in {VoxelTemplate.Folder}: no outposts (the 0.695 install has 35).");
            string[] missing = templates.Keys.Where(r => saved.All(x => x.Ruin != r)).ToArray();
            var (slots, gaps) = SlotsOf(Home);
            if (missing.Length > 0)
                saved.AddRange(ChooseSlots(missing, templates, saved, slots, gaps, Home));
            saved.AddRange(FillCaverns(templates, saved, slots, gaps, Home));
            bool stampedAny = false;
            // Each ruin is decoded once for all its copies (81 outposts share the 35 ruins; a decoded ruin is up to ~0.6 GB,
            // ~1.4 s to read): its copies are stamped (new ones) or marked (stamped before), and their standing spots and
            // props taken, before the next ruin is read.
            var floors = new Vector3[saved.Count];
            var ruinProps = new List<VoxelTemplate.Prop>[saved.Count];
            foreach (IGrouping<string, int> copies in Enumerable.Range(0, saved.Count).Where(n => templates.ContainsKey(saved[n].Ruin))
                .GroupBy(n => saved[n].Ruin))
            {
                VoxelTemplate template;
                try
                {
                    template = VoxelTemplate.Load(Path.Combine(VoxelTemplate.Folder, copies.Key + ".otd"));
                }
                catch (Exception e)
                {
                    log.Warn($"Outpost ruin {copies.Key} unreadable: {e.Message}");
                    continue;
                }
                foreach (int n in copies)
                {
                    (long X, long Y, long Z) corner = saved[n].Corner;
                    double voxel = TerrainEdits.VoxelSize;
                    // The slot's floor middle (local metres): the corner plus the border voxel, half the footprint across.
                    var floor = TerrainEdits.ToLocal((corner.X + 1 + template.Size.X / 2.0) * voxel, (corner.Y + 1) * voxel, (corner.Z + 1 + template.Size.Z / 2.0) * voxel);
                    // Where a player can stand: the first air with solid ground under it in the stamped result (the ruin's own
                    // voxels where it writes them, the cave elsewhere), in the middle or the nearest column that has one. The
                    // cave floor alone can be inside the ruin's plinth (2026-10-15: players fell through outpost 0).
                    floors[n] = StandingSpot(template, corner, Home) ?? floor + new Vector3(0f, 8f, 0f);
                    List<ulong> cells;
                    if (n >= stampedBefore)
                    {
                        (cells, _) = EnvironmentServer.Instance.StampTemplateAt(template, corner.X, corner.Y, corner.Z, TerrainStore.HomeContinent);
                        log.Info($"Stamped {copies.Key} (cavern {saved[n].Cavern}): {VoxelTemplate.LastStampReport}; heap "
                            + $"{GC.GetTotalMemory(false) / 1048576} MB, process {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576} MB.");
                        // Saved and packed at once, so stamping every ruin never holds them all expanded.
                        EnvironmentServer.Instance.Flush();
                        EnvironmentServer.Instance.CompactNow(true);
                        stampedAny = true;
                    }
                    else
                        cells = CellsOf(template, corner);
                    EnvironmentServer.Instance.MarkPermanent(cells, TerrainStore.HomeContinent);
                    ruinProps[n] = template.Props;      // only the props are kept: the cells live in the terrain overlays now
                }
                // Its walls for line of sight (F4), one coarse grid shared by every copy (on every landscape).
                Sight.AddRuin(copies.Key, template);
                // What the other landscapes' restarts need of it without decoding it again (F2).
                Remember(copies.Key, template);
                // Collected before the next ruin (large-object heap compacted too), so loading all 35 never holds several.
                template = null;
                System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect(2, GCCollectionMode.Forced, true, true);
            }
            // The outposts in the marker's order (their index is in prop guids and crystal lockouts).
            var lines = new List<string>();
            for (int n = 0; n < saved.Count; n++)
            {
                (int slotCavern, string ruin, (long X, long Y, long Z) corner) = saved[n];
                if (ruinProps[n] == null)
                    continue;
                if (Add(Home, outposts.Count, ruin, corner, floors[n], ruinProps[n], slotCavern) == null)
                    continue;
                lines.Add($"{slotCavern}\t{ruin}\t{corner.X}\t{corner.Y}\t{corner.Z}");
            }
            if (stampedAny)
            {
                Directory.CreateDirectory(editsFolder);
                File.WriteAllLines(marker, lines);
            }
            // Loading the ruins' cells (permanent marks, the revert) leaves many of them expanded (~0.4 MB each): pack
            // them again (saved first: changed cells are never compacted), or the world holds hundreds of MB it doesn't
            // need until a player digs there.
            EnvironmentServer.Instance.Flush();
            EnvironmentServer.Instance.CompactNow(true);
            log.Info($"Outposts: {outposts.Count} in the Chaos Caverns ({saved.Count - stampedBefore} stamped now). {EnvironmentServer.Instance.MemoryReport()}");
        }

        /// <summary>
        /// The lowest standable point (local metres) of a stamped ruin: a voxel that is air (template air / interior air, or
        /// not written and cave air) with 2 m of air above and solid under it (template solid, or not written and cave
        /// rock). Searched in the middle column first, then rings of columns 2 m apart out to 20 m.
        /// </summary>
        private static Vector3? StandingSpot(VoxelTemplate template, (long X, long Y, long Z) corner, uint zone)
        {
            const int size = BlockData.Size;
            var cells = template.Cells.ToDictionary(c => (c.X, c.Y, c.Z));
            double voxel = TerrainEdits.VoxelSize;
            // 1 = solid, 0 = air at a template voxel.
            int State(long x, long y, long z)
            {
                if (x >= 0 && y >= 0 && z >= 0 && cells.TryGetValue(((int)(x / size), (int)(y / size), (int)(z / size)), out VoxelTemplate.Cell c))
                {
                    int i = BlockData.Index((int)(x % size), (int)(y % size), (int)(z % size));
                    if ((c.Changed[i >> 3] & (0x80 >> (i & 7))) != 0 && (c.Blocks.Flags[i] & 1) != 0)
                        return c.Blocks.Materials[i] is 0 or VoxelTemplate.InteriorAir ? 0 : 1;
                }
                return CavePieces.IsAir((corner.X + x + 0.5) * voxel, (corner.Y + y + 0.5) * voxel, (corner.Z + z + 0.5) * voxel, zone) ? 0 : 1;
            }
            long mx = template.Size.X / 2, mz = template.Size.Z / 2;
            for (int ring = 0; ring <= 10; ring++)
                for (int dx = -ring; dx <= ring; dx++)
                    for (int dz = -ring; dz <= ring; dz++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != ring)
                            continue;
                        long x = mx + dx * 5, z = mz + dz * 5;      // 5 voxels = 2 m
                        if (x < 0 || z < 0 || x >= template.Size.X || z >= template.Size.Z)
                            continue;
                        for (long y = 1; y + 5 < template.Size.Y; y++)
                            if (State(x, y - 1, z) == 1 && State(x, y, z) == 0 && State(x, y + 2, z) == 0 && State(x, y + 4, z) == 0)
                                return TerrainEdits.ToLocal((corner.X + x + 0.5) * voxel, (corner.Y + y) * voxel, (corner.Z + z + 0.5) * voxel);
                    }
            return null;
        }

        /// <summary>The level-2 cells a template covers with its corner at a voxel.</summary>
        private static List<ulong> CellsOf(VoxelTemplate template, (long X, long Y, long Z) corner)
            => CellsOf(template.Cells.Select(c => (c.X, c.Y, c.Z)), corner);

        /// <summary>The level-2 cells a template covers, from its cell positions (<see cref="VoxelTemplate.CellPositions"/>).</summary>
        private static List<ulong> CellsOf(IEnumerable<(int X, int Y, int Z)> templateCells, (long X, long Y, long Z) corner)
        {
            const int size = BlockData.Size;
            var cells = new HashSet<ulong>();
            foreach (var c in templateCells)
                for (int dx = 0; dx < 2; dx++)
                    for (int dy = 0; dy < 2; dy++)
                        for (int dz = 0; dz < 2; dz++)
                        {
                            long x = (corner.X + (long)c.X * size + dx * (size - 1)) / size, y = (corner.Y + (long)c.Y * size + dy * (size - 1)) / size,
                                z = (corner.Z + (long)c.Z * size + dz * (size - 1)) / size;
                            cells.Add(TerrainStore.CellId(TerrainEdits.Level, (uint)x, (uint)y, (uint)z));
                        }
            return cells.ToList();
        }

        /// <summary>
        /// Free slots for the ruins: exact x / z size match (template voxels × 0.4 m), largest ruins first (the big slots
        /// are few), one ruin per cavern while possible, never overlapping a chosen slot or a cavern's arrival platform.
        /// Deterministic per world (seeded by the slot list).
        /// </summary>
        private static List<(int Cavern, string Ruin, (long, long, long) Corner)> ChooseSlots(string[] ruins,
            Dictionary<string, (uint X, uint Y, uint Z)> templates, List<(int Cavern, string Ruin, (long X, long Y, long Z) Corner)> placed,
            List<(int Cavern, RuinSlots.Box Box)> slots, List<RuinSlots.Box> gaps, uint zone)
        {
            var result = new List<(int, string, (long, long, long))>();
            if (slots.Count == 0)
            {
                log.Warn($"No ruin slots in the cave placements of landscape {zone}: outposts not placed.");
                return result;
            }
            double voxel = TerrainEdits.VoxelSize;
            var taken = new List<RuinSlots.Box>(gaps);
            var cavernsUsed = new HashSet<int>(placed.Select(p => p.Cavern));
            foreach (var p in placed)
                if (templates.TryGetValue(p.Ruin, out var size))
                    taken.Add(new RuinSlots.Box((p.Corner.X + 1) * voxel, (p.Corner.Y + 1) * voxel, (p.Corner.Z + 1) * voxel,
                        (p.Corner.X + 1 + size.X) * voxel, (p.Corner.Y + 1 + size.Y) * voxel, (p.Corner.Z + 1 + size.Z) * voxel));
            var rng = new Random(slots.Count * 7919 + 35);
            foreach (string ruin in ruins.OrderByDescending(r => (long)templates[r].X * templates[r].Z).ThenBy(r => r, StringComparer.Ordinal))
            {
                var t = templates[ruin];
                double w = t.X * voxel, d = t.Z * voxel;
                var fits = slots.Where(s => Math.Abs(s.Box.MaxX - s.Box.MinX - w) < 1 && Math.Abs(s.Box.MaxZ - s.Box.MinZ - d) < 1
                    && taken.All(b => !b.Overlaps(s.Box))).ToList();
                var fresh = fits.Where(s => !cavernsUsed.Contains(s.Cavern)).ToList();
                var pool = fresh.Count > 0 ? fresh : fits;
                if (pool.Count == 0)
                {
                    log.Warn($"Outpost ruin {ruin} ({w / 10:0} × {d / 10:0} m): no free slot of its size on landscape {zone}.");
                    continue;
                }
                var slot = pool[rng.Next(pool.Count)];
                taken.Add(slot.Box);
                cavernsUsed.Add(slot.Cavern);
                result.Add((slot.Cavern, ruin, ((long)Math.Round(slot.Box.MinX / voxel) - 1, (long)Math.Round(slot.Box.MinY / voxel) - 1,
                    (long)Math.Round(slot.Box.MinZ / voxel) - 1)));
            }
            return result;
        }

        /// <summary>
        /// An outpost in every Chaos Cavern: each cavern always has an outpost (hotfix 26 Apr 2016, P4808 [P]; TASKS
        /// 6.8). The caverns are the placement file's CavernInstanceData (81 on
        /// 406, every one with 6-94 ruin slots; the 81 underground portal crystals are the same caverns). Each cavern no
        /// placed ruin sits in gets one copy of a ruin that fits one of its free slots: the ruin with the fewest copies so
        /// far, at random among those, and never a ruin the cavern already has (no cavern holds two copies of one
        /// outpost any more, P4971 [P]). Which ruin live put in which cavern isn't in the client
        /// [I]. Deterministic per world, like <see cref="ChooseSlots"/>.
        /// </summary>
        private static List<(int Cavern, string Ruin, (long, long, long) Corner)> FillCaverns(
            Dictionary<string, (uint X, uint Y, uint Z)> templates, List<(int Cavern, string Ruin, (long X, long Y, long Z) Corner)> placed,
            List<(int Cavern, RuinSlots.Box Box)> slots, List<RuinSlots.Box> gaps, uint zone)
        {
            var result = new List<(int, string, (long, long, long))>();
            if (templates.Count == 0)
                return result;
            double voxel = TerrainEdits.VoxelSize;
            var taken = new List<RuinSlots.Box>(gaps);
            foreach (var p in placed)
                if (templates.TryGetValue(p.Ruin, out var size))
                    taken.Add(new RuinSlots.Box((p.Corner.X + 1) * voxel, (p.Corner.Y + 1) * voxel, (p.Corner.Z + 1) * voxel,
                        (p.Corner.X + 1 + size.X) * voxel, (p.Corner.Y + 1 + size.Y) * voxel, (p.Corner.Z + 1 + size.Z) * voxel));
            string[] ruins = templates.Keys.OrderBy(r => r, StringComparer.Ordinal).ToArray();
            var copies = ruins.ToDictionary(r => r, r => placed.Count(p => p.Ruin == r));
            var rng = new Random(slots.Count * 7919 + 81);
            foreach (int cavern in slots.Select(s => s.Cavern).Distinct().OrderBy(c => c))
            {
                if (placed.Any(p => p.Cavern == cavern))
                    continue;
                var options = new List<(string Ruin, RuinSlots.Box Box)>();
                foreach (var s in slots.Where(s => s.Cavern == cavern && taken.All(b => !b.Overlaps(s.Box))))
                    foreach (string ruin in ruins)
                        if (Math.Abs(s.Box.MaxX - s.Box.MinX - templates[ruin].X * voxel) < 1
                            && Math.Abs(s.Box.MaxZ - s.Box.MinZ - templates[ruin].Z * voxel) < 1)
                            options.Add((ruin, s.Box));
                if (options.Count == 0)
                {
                    log.Warn($"Chaos Cavern {cavern} of landscape {zone}: no free ruin slot fits any ruin, so it has no outpost.");
                    continue;
                }
                int fewest = options.Min(o => copies[o.Ruin]);
                var pool = options.Where(o => copies[o.Ruin] == fewest).ToList();
                (string chosen, RuinSlots.Box box) = pool[rng.Next(pool.Count)];
                taken.Add(box);
                copies[chosen]++;
                result.Add((cavern, chosen, ((long)Math.Round(box.MinX / voxel) - 1, (long)Math.Round(box.MinY / voxel) - 1,
                    (long)Math.Round(box.MinZ / voxel) - 1)));
            }
            if (result.Count > 0)
                log.Info($"Outposts: {result.Count} more Chaos Cavern(s) of landscape {zone} get a ruin copy (one outpost in every cavern).");
            return result;
        }

        /// <summary>A landscape's ruin slots and arrival platforms (its Underground placement file).</summary>
        private static (List<(int Cavern, RuinSlots.Box Box)> Slots, List<RuinSlots.Box> Gaps) SlotsOf(uint zone)
        {
            uint continent = Landscapes.Get(zone)?.Continent ?? zone;
            return RuinSlots.Load(Path.Combine(VoxelTemplate.Folder, "..", "caves", $"ContinentCavePlacements[{continent}]_Underground.cpa"));
        }

        /// <summary>
        /// The ruins placed before 2026-10-15 (cavern_ruins_*, marker outposts.txt): their stamped cells go back to the
        /// natural ground once, then the marker is renamed. The new ruins are stamped afterwards.
        /// </summary>
        private static void RevertOldRuins(string editsFolder)
        {
            foreach (string name in OldMarkers)
                RevertMarker(Path.Combine(editsFolder, name));
            foreach (string name in OldVoxelMarkers)
                RevertMarker(Path.Combine(editsFolder, name), voxelCorners: true);
        }

        /// <summary>
        /// Puts one old marker's ruin boxes back to the natural ground and renames it. <paramref name="voxelCorners"/>: the
        /// marker's corners are template-voxel coordinates (outposts695c.txt), else cell coordinates.
        /// </summary>
        private static void RevertMarker(string marker, bool voxelCorners = false)
        {
            if (!File.Exists(marker))
                return;
            int reverted = 0, cells = 0;
            double size = TerrainEdits.CellSize, voxel = TerrainEdits.VoxelSize;
            foreach (string line in File.ReadAllLines(marker))
            {
                string[] f = line.Split('\t');
                if (f.Length != 5 || !uint.TryParse(f[2], out uint x) || !uint.TryParse(f[3], out uint y) || !uint.TryParse(f[4], out uint z))
                    continue;
                string path = Path.Combine(VoxelTemplate.Folder, f[1] + ".otd");
                if (!File.Exists(path) || new FileInfo(path).Length == 0)
                    continue;
                VoxelTemplate old = VoxelTemplate.Load(path);
                double unit = voxelCorners ? voxel : size;
                List<ulong> changed = EnvironmentServer.Instance.RevertBox(x * unit, y * unit, z * unit,
                    x * unit + old.Size.X * voxel, y * unit + old.Size.Y * voxel, z * unit + old.Size.Z * voxel, TerrainStore.HomeContinent);
                cells += changed.Count;
                reverted++;
                // Each reverted cell is expanded (~0.4 MB): packed after every ruin, or all of them (17,000 cells for 35
                // ruins) sit expanded at once, several GB.
                EnvironmentServer.Instance.Flush();
                EnvironmentServer.Instance.CompactNow(true);
            }
            EnvironmentServer.Instance.Flush();
            EnvironmentServer.Instance.CompactNow(true);
            File.Move(marker, marker + ".reverted", true);
            log.Info($"Outposts: reverted {reverted} old ruin stamp(s) of {Path.GetFileName(marker)}, {cells} cell(s); stamped again below.");
        }

        /// <summary>"ruin_hadder_bunker" → "Hadder Bunker".</summary>
        private static string Title(string ruin)
        {
            string s = ruin.Replace("ruin_", "").Replace('_', ' ').Trim();
            return string.Join(' ', s.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(w => w.Length > 1 && char.IsLetter(w[0]) ? char.ToUpperInvariant(w[0]) + w[1..] : w));
        }

        /// <summary>
        /// The ruin's props where it puts them: decor is shown; spawner props are never shown (they become creatures and
        /// chest spots); the Lost Crystal stands where the template has it (one per outpost; the first when a ruin has two).
        /// </summary>
        private static void BuildProps(Outpost o, IEnumerable<VoxelTemplate.Prop> props)
        {
            Vector3 corner = CornerLocal(o);
            ulong next = 0;
            Vector3? crystalAt = null;
            Quaternion crystalTurn = Quaternion.Identity;
            foreach (VoxelTemplate.Prop p in props)
            {
                Vector3 at = corner + p.Position;
                if (p.PropId == ChestSpotProp)
                    o.ChestSpots.Add(at);
                else if (p.PropId == LostCrystalProp)
                {
                    if (crystalAt == null)
                        (crystalAt, crystalTurn) = (at, p.Rotation);
                }
                else if (Creatures.PropName(p.PropId) is string name && name.Contains("Spawner", StringComparison.OrdinalIgnoreCase))
                    o.Spawners.Add((p.PropId, name, at));
                else if (p.ModelId != 0)
                    o.Props.Add(Prop(o, next++, p.ModelId, at, p.Rotation, p.Scale, 0));
            }
            o.Chest = ChestProp(o);
            Vector3 crystal = crystalAt ?? Caves.FloorNear(o.Floor + new Vector3(-6f, 2f, -4f), 10f, o.Zone) ?? o.Floor;
            o.Crystal = Prop(o, 1001, Props.ModelOf(LostCrystalProp), crystal, crystalTurn, Vector3.One, LostCrystalProp);
        }

        /// <summary>The Lost Chest at a random one of the ruin's chest spots (the cavern floor if it has none).</summary>
        private static PlayerUpdateAddLightweightProp ChestProp(Outpost o)
        {
            Vector3 at = o.ChestSpots.Count > 0 ? o.ChestSpots[random.Next(o.ChestSpots.Count)]
                : (Caves.FloorNear(o.Floor + new Vector3(9f, 2f, 7f), 10f, o.Zone) ?? o.Floor) - new Vector3(0f, 0.35f, 0f);
            return Prop(o, 1000, Props.ModelOf(LostChestProp), at, Quaternion.Identity, Vector3.One, LostChestProp);
        }

        private static Vector3 CornerLocal(Outpost o)
        {
            double voxel = TerrainEdits.VoxelSize;
            return TerrainEdits.ToLocal(o.Corner.X * voxel, o.Corner.Y * voxel, o.Corner.Z * voxel);
        }

        private static PlayerUpdateAddLightweightProp Prop(Outpost o, ulong n, uint model, Vector3 at, Quaternion rotation, Vector3 scale, uint propId) => new()
        {
            Guid = GuidBase | ((ulong)o.Index << 16) | n,
            TransientId = TransientIds.Next(),
            ModelId = model,
            Position = new Vector4(at, 1f),
            Rotation = new Vector4(rotation.X, rotation.Y, rotation.Z, rotation.W),
            Scale = new Vector4(scale, 1f),
            NameId = propId == 0 ? 0 : GameTables.PropDefs.GetEntry(propId)?.NameStringId ?? 0
        };
    }
}
