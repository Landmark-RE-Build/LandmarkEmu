// Outposts.Landscapes.cs: part of the partial class Outposts (main file: Outposts.cs).
//
// Outposts on every landscape with caves: each landscape's index space and marker file, what a restart needs of a ruin,
// reading and writing marker lines, adding an outpost, the start-up restore of the landscapes stamped before, and the
// status report.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Outposts
    {
        // ---- Every landscape (audit F2, TASKS 3.14) ----------------------------------------------------------------------

        /// <summary>Outposts one landscape can hold in its index space (81 Chaos Caverns on most islands, 82 at most).</summary>
        private const int PerLandscape = 128;

        /// <summary>
        /// The first outpost index of a landscape: 0 for the home continent (its 0-80, as before), 128 × (zone − 390) for the
        /// islands 391-416 (128-3455, never 0-127): it fits the prop guid's 16 bits and the wide lockout's 12. −1: a
        /// landscape outside 391-421 gets no outposts (none has caves).
        /// </summary>
        public static int IndexBase(uint zone)
        {
            if (zone == 0 || zone == Home)
                return 0;
            uint slot = zone - 390;    // wraps for zones below 390
            return slot >= 1 && slot < 32 ? (int)slot * PerLandscape : -1;
        }

        /// <summary>A landscape's placement marker (TerrainEdits): one line per stamped outpost, "#complete" when all are.</summary>
        private static string MarkerOf(uint zone) => $"outposts695d_{zone}.txt";

        /// <summary>Are a landscape's outposts all placed (0 = the home continent)?</summary>
        public static bool Ready(uint zone) => ready.ContainsKey(zone == 0 ? Home : zone);

        /// <summary>What a restart (and the placement of more copies) needs of a ruin, without its decoded cells.</summary>
        private sealed record RuinInfo((uint X, uint Y, uint Z) Size, List<VoxelTemplate.Prop> Props, List<(int X, int Y, int Z)> Cells);

        private static void Remember(string ruin, VoxelTemplate t)
            => ruinInfo[ruin] = new RuinInfo(t.Size, t.Props, t.Cells.Select(c => (c.X, c.Y, c.Z)).ToList());

        /// <summary>A ruin's size, props and cell positions: from the home continent's start-up, else read without its cells.</summary>
        private static RuinInfo InfoOf(string ruin)
        {
            if (ruinInfo.TryGetValue(ruin, out RuinInfo info))
                return info;
            string path = Path.Combine(VoxelTemplate.Folder, ruin + ".otd");
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
                return null;
            try
            {
                VoxelTemplate t;
                using (var stream = File.OpenRead(path))
                    t = VoxelTemplate.Load(stream, withCells: false);
                info = new RuinInfo(t.Size, t.Props, VoxelTemplate.CellPositions(path));
                ruinInfo[ruin] = info;
                return info;
            }
            catch (Exception e)
            {
                log.Warn($"Outpost ruin {ruin} unreadable: {e.Message}");
                return null;
            }
        }

        /// <summary>One line of a landscape marker: slot cavern, ruin, corner voxel, number in the landscape, standing spot.</summary>
        private sealed record Placed(int Cavern, string Ruin, (long X, long Y, long Z) Corner, int N, Vector3 Floor);

        private static List<Placed> ReadMarker(uint zone, out bool complete)
        {
            complete = false;
            var list = new List<Placed>();
            string path = Path.Combine(editsFolder ?? "", MarkerOf(zone));
            if (!File.Exists(path))
                return list;
            CultureInfo c = CultureInfo.InvariantCulture;
            foreach (string line in File.ReadAllLines(path))
            {
                if (line.StartsWith("#complete", StringComparison.Ordinal))
                {
                    complete = true;
                    continue;
                }
                string[] f = line.Split('\t');
                if (line.StartsWith('#') || f.Length < 9 || !int.TryParse(f[0], out int cavern) || !long.TryParse(f[2], out long x)
                    || !long.TryParse(f[3], out long y) || !long.TryParse(f[4], out long z) || !int.TryParse(f[5], out int n)
                    || !float.TryParse(f[6], NumberStyles.Float, c, out float fx) || !float.TryParse(f[7], NumberStyles.Float, c, out float fy)
                    || !float.TryParse(f[8], NumberStyles.Float, c, out float fz))
                    continue;
                list.Add(new Placed(cavern, f[1], (x, y, z), n, new Vector3(fx, fy, fz)));
            }
            return list;
        }

        private static string MarkerLine(Placed p)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return string.Join('\t', p.Cavern, p.Ruin, p.Corner.X, p.Corner.Y, p.Corner.Z, p.N,
                p.Floor.X.ToString("R", c), p.Floor.Y.ToString("R", c), p.Floor.Z.ToString("R", c));
        }

        /// <summary>
        /// Registers an outpost (world thread / start-up): the server's cavern of its landscape nearest to it (one outpost
        /// each), its props. Null when it has no cavern or the index is taken.
        /// </summary>
        private static Outpost Add(uint zone, int index, string ruin, (long X, long Y, long Z) corner, Vector3 floor, IEnumerable<VoxelTemplate.Prop> props,
            int slotCavern)
        {
            if (byIndex.ContainsKey(index))
                return null;
            int cavern = Caves.In(zone).Where(i => !byCavern.ContainsKey(i))
                .OrderBy(i => Vector3.DistanceSquared(Caves.Caverns[i].At, floor)).DefaultIfEmpty(-1).First();
            if (cavern < 0)
                return null;
            var o = new Outpost
            {
                Index = index,
                Zone = zone,
                Cavern = cavern,
                SlotCavern = slotCavern,
                Ruin = ruin,
                Name = Title(ruin),
                Floor = floor,
                Corner = corner
            };
            BuildProps(o, props);
            outposts.Add(o);
            byCavern[cavern] = o;
            byIndex[index] = o;
            if (!byZone.TryGetValue(zone, out List<Outpost> list))
                byZone[zone] = list = new List<Outpost>();
            list.Add(o);
            return o;
        }

        /// <summary>
        /// Start-up, after the home continent: every other landscape with caverns (Caves.Landscapes). Outposts stamped in an
        /// earlier run come back from the landscape's marker without decoding a ruin (cell positions and props only; their
        /// cells marked permanent before the first heal pass, which would otherwise regrow them); a landscape whose marker
        /// says "#complete" is ready. The rest wait for <see cref="Prepare"/> (or OutpostPreload).
        /// </summary>
        private static void LoadLandscapes()
        {
            preload = WorldConfig.Current?.OutpostPreload ?? false;
            List<uint> lands = Caves.Landscapes.Where(z => z != Home).ToList();
            if (lands.Count == 0)
                return;
            if (!Directory.Exists(VoxelTemplate.Folder))
            {
                foreach (uint zone in lands)
                    ready[zone] = 1;
                log.Warn($"No outpost ruins ({VoxelTemplate.Folder} missing): the other landscapes' Chaos Caverns have no outposts.");
                return;
            }
            int restored = 0, complete = 0, partial = 0;
            foreach (uint zone in lands)
            {
                lightPending.Add(zone);
                int baseIndex = IndexBase(zone);
                if (baseIndex < 0)
                {
                    ready[zone] = 1;
                    log.Warn($"Landscape {zone} has caverns but no outpost index space (zones 391-421 only): no outposts there.");
                    continue;
                }
                List<Placed> saved = ReadMarker(zone, out bool done);
                var cells = new HashSet<ulong>();
                var ruins = new HashSet<string>();
                foreach (Placed p in saved)
                {
                    if (p.N < 0 || p.N >= PerLandscape || InfoOf(p.Ruin) is not RuinInfo info)
                        continue;
                    cells.UnionWith(CellsOf(info.Cells, p.Corner));
                    if (Add(zone, baseIndex + p.N, p.Ruin, p.Corner, p.Floor, info.Props, p.Cavern) != null)
                    {
                        restored++;
                        ruins.Add(p.Ruin);
                    }
                }
                if (cells.Count > 0)
                    EnvironmentServer.Instance.MarkPermanent(cells, zone);
                restoredRuins[zone] = ruins;
                if (done)
                {
                    ready[zone] = 1;
                    complete++;
                    landStatus[zone] = "ready";
                }
                else if (saved.Count > 0)
                {
                    // Stopped half way (a restart while it was stamping): finished in the background.
                    requested.Add(zone);
                    partial++;
                    landStatus[zone] = "queued (unfinished)";
                }
            }
            log.Info($"Outposts on {lands.Count} more landscape(s): {complete} placed before ({restored} outposts restored), {partial} to finish; "
                + $"the rest are placed on their first visit{(preload ? ", and one after another in the background (OutpostPreload)" : "")}.");
            StartWorker();
        }

        /// <summary>Dev "cavelands": every landscape with caverns, its outposts and where its placement stands.</summary>
        public static string LandscapeReport()
        {
            var rows = Caves.Landscapes.Select(z => $"{z}: {Caves.In(z).Count()} caverns, {InZone(z).Count} outposts (index {IndexBase(z)}+), "
                + (Ready(z) ? "ready" : landStatus.GetValueOrDefault(z, "not placed yet")));
            uint now = working;
            return $"Chaos Cavern landscapes: {Caves.Landscapes.Count}, outposts {outposts.Count}, preload {preload}, worker "
                + (now != 0 ? $"on {now}" : "idle") + "; " + RotationReport() + "; " + string.Join("; ", rows);
        }
    }
}
