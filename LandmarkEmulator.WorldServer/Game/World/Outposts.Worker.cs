// Outposts.Worker.cs: part of the partial class Outposts (main file: Outposts.cs).
//
// The background worker that stamps one landscape at a time: queueing a landscape (first visit, trip, retry), the
// worker loop, preparing and placing a landscape's ruins, and handing the placed outposts to the world tick. Its queues
// and locks (initialised) stay in the main file.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Outposts
    {
        /// <summary>Placed outposts handed from the background worker to the world tick (<see cref="TakeArrivals"/>).</summary>
        private sealed record Arrival(uint Zone, int Index, string Ruin, (long X, long Y, long Z) Corner, Vector3 Floor, List<VoxelTemplate.Prop> Props,
            int SlotCavern);

        // ---- the background worker: one landscape at a time ------------------------------------------------------------

        /// <summary>
        /// Queues a landscape's outposts for placement (a player is there for the first time, or a trip picked it): the
        /// background worker places them before the landscapes merely preloaded. Nothing when they are placed or queued.
        /// </summary>
        public static void Prepare(uint zone)
        {
            zone = zone == 0 ? Home : zone;
            if (!Caves.HasCaverns(zone) || Ready(zone))
                return;
            lock (workSync)
            {
                if (requested.Contains(zone) || working == zone || failed.Contains(zone))
                    return;
                requested.Add(zone);
                landStatus[zone] = "queued";
            }
            log.Info($"Outposts: landscape {zone} queued for placement (first visit or a trip).");
            StartWorker();
            wake.Release();
        }

        /// <summary>Dev "cavelands &lt;zone&gt;": queues a landscape now, also one whose placement failed before.</summary>
        public static void Retry(uint zone)
        {
            lock (workSync)
                failed.Remove(zone == 0 ? Home : zone);
            Prepare(zone);
        }

        private static void StartWorker(bool force = false)
        {
            lock (workSync)
            {
                if (worker != null || (!force && Caves.Landscapes.All(z => z == Home)))
                    return;
                // Below the world tick: the stamping takes CPU only when the server has it to spare.
                worker = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "outpost placement" };
                worker.Start();
            }
        }

        private static void Work()
        {
            while (true)
            {
                uint zone = 0;
                bool stamp = false;
                // A rotation the last shutdown stopped half way first, then rotations (below the landscapes' placement).
                if (TakeRotationWork() is Action rotation)
                {
                    RunRotation(rotation);
                    continue;
                }
                lock (workSync)
                {
                    if (requested.Count > 0)
                    {
                        zone = requested[0];
                        requested.RemoveAt(0);
                        stamp = true;
                    }
                    else if (lightPending.Count > 0)
                    {
                        zone = lightPending[0];
                        lightPending.RemoveAt(0);
                    }
                    else if (preload && Caves.Landscapes.FirstOrDefault(z => !ready.ContainsKey(z) && !failed.Contains(z)) is uint next and not 0)
                    {
                        zone = next;
                        stamp = true;
                    }
                    working = zone;
                }
                if (zone == 0)
                {
                    if (TakeRotationWork(afterPlacement: true) is Action later)
                        RunRotation(later);
                    else
                        wake.Wait(TimeSpan.FromMinutes(1));
                    continue;
                }
                try
                {
                    PrepareLandscape(zone, stamp);
                }
                catch (EnvironmentUnavailableException e)
                {
                    // A remote Environment Server is away: nothing was recorded for the stamp that failed; try again later.
                    log.Warn($"Outposts of landscape {zone}: {e.Message} Trying again in a minute.");
                    landStatus[zone] = "waiting for the Environment Server";
                    Thread.Sleep(TimeSpan.FromMinutes(1));
                    lock (workSync)
                        if (!requested.Contains(zone))
                            requested.Add(zone);
                }
                catch (Exception e)
                {
                    log.Error(e, $"Outposts of landscape {zone} could not be placed.");
                    landStatus[zone] = $"failed: {e.Message}";
                    lock (workSync)
                        failed.Add(zone);
                }
                finally
                {
                    working = 0;
                }
            }
        }

        /// <summary>
        /// Background: a landscape made ready for players — its cavern floors found (and its cave index built), its treasure
        /// chests' sites, the sight grids of ruins only it uses — and with <paramref name="stamp"/> its outposts placed.
        /// </summary>
        private static void PrepareLandscape(uint zone, bool stamp)
        {
            bool first;
            lock (workSync)
            {
                first = lightDone.Add(zone);
                lightPending.Remove(zone);
            }
            if (first)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                landStatus[zone] = "preparing";
                Caves.WarmFloors(zone);
                LootChests.PrepareLandscape(zone);
                HashSet<string> ruins;
                lock (workSync)
                    ruins = restoredRuins.TryGetValue(zone, out var set) ? new HashSet<string>(set) : new HashSet<string>();
                foreach (string ruin in ruins.Where(r => !Sight.HasRuin(r)))
                {
                    try
                    {
                        VoxelTemplate t = VoxelTemplate.Load(Path.Combine(VoxelTemplate.Folder, ruin + ".otd"));
                        Sight.AddRuin(ruin, t);
                        Remember(ruin, t);
                    }
                    catch (Exception e)
                    {
                        log.Warn($"Outpost ruin {ruin}: no sight grid ({e.Message}).");
                    }
                    GC.Collect(2, GCCollectionMode.Forced, blocking: false, compacting: false);
                }
                log.Info($"Outposts: landscape {zone} prepared (cavern floors, treasure chests, sight) in {watch.ElapsedMilliseconds} ms.");
            }
            if (stamp && !Ready(zone))
                Place(zone);
            landStatus[zone] = Ready(zone) ? "ready" : "not placed yet (on its first visit)";
        }

        /// <summary>
        /// Background: places a landscape's outposts as the home continent's are (<see cref="ChooseSlots"/>: the 35 ruins once
        /// each in live's slots; <see cref="FillCaverns"/>: a copy in every cavern still empty), keeping what its marker says
        /// was stamped already, and stamps the new ones one decoded ruin at a time: its copies stamped, saved and packed, its
        /// cells marked permanent, a marker line each (so a restart resumes), then the ruin dropped before the next. Each
        /// outpost goes live on the next world tick (<see cref="TakeArrivals"/>), its cells to the players there.
        /// </summary>
        private static void Place(uint zone)
        {
            int baseIndex = IndexBase(zone);
            List<Placed> saved = ReadMarker(zone, out bool complete);
            if (complete || baseIndex < 0)
            {
                ready[zone] = 1;
                return;
            }
            var templates = new Dictionary<string, (uint X, uint Y, uint Z)>();
            foreach (string ruin in Ruins)
                try
                {
                    templates[ruin] = ruinInfo.TryGetValue(ruin, out RuinInfo known) ? known.Size
                        : VoxelTemplate.SizeOf(Path.Combine(VoxelTemplate.Folder, ruin + ".otd"));
                }
                catch (Exception e)
                {
                    log.Warn($"Outpost ruin {ruin} unreadable: {e.Message}");
                }
            var plan = saved.Select(p => (p.Cavern, p.Ruin, p.Corner)).ToList();
            int before = plan.Count;
            var (slots, gaps) = SlotsOf(zone);
            string[] missing = templates.Keys.Where(r => plan.All(x => x.Ruin != r)).ToArray();
            if (missing.Length > 0)
                plan.AddRange(ChooseSlots(missing, templates, plan, slots, gaps, zone));
            plan.AddRange(FillCaverns(templates, plan, slots, gaps, zone));
            int next = saved.Count == 0 ? 0 : saved.Max(p => p.N) + 1;
            var fresh = new List<(int Cavern, string Ruin, (long X, long Y, long Z) Corner, int N)>();
            foreach (var p in plan.Skip(before))
            {
                if (next >= PerLandscape)
                {
                    log.Warn($"Landscape {zone}: more than {PerLandscape} outposts planned; the rest left out.");
                    break;
                }
                fresh.Add((p.Cavern, p.Ruin, p.Corner, next++));
            }
            log.Info($"Outposts: placing {fresh.Count} outpost(s) on landscape {zone} ({saved.Count} placed before), one ruin at a time "
                + "in the background.");
            Directory.CreateDirectory(editsFolder);
            string marker = Path.Combine(editsFolder, MarkerOf(zone));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int done = 0;
            double voxel = TerrainEdits.VoxelSize;
            foreach (var copies in fresh.GroupBy(f => f.Ruin))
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
                Remember(copies.Key, template);
                if (!Sight.HasRuin(copies.Key))
                    Sight.AddRuin(copies.Key, template);
                foreach (var c in copies)
                {
                    // As at home: the first standable spot of the stamped result, else above the slot's floor middle.
                    var slotFloor = TerrainEdits.ToLocal((c.Corner.X + 1 + template.Size.X / 2.0) * voxel, (c.Corner.Y + 1) * voxel, (c.Corner.Z + 1 + template.Size.Z / 2.0) * voxel);
                    Vector3 floor = StandingSpot(template, c.Corner, zone) ?? slotFloor + new Vector3(0f, 8f, 0f);
                    (List<ulong> cells, List<ulong> changed) = EnvironmentServer.Instance.StampTemplateAt(template, c.Corner.X, c.Corner.Y, c.Corner.Z, zone);
                    // Saved and packed at once, so a landscape's ruins never sit expanded together.
                    EnvironmentServer.Instance.Flush();
                    EnvironmentServer.Instance.CompactNow(true);
                    EnvironmentServer.Instance.MarkPermanent(cells, zone);
                    File.AppendAllLines(marker, new[] { MarkerLine(new Placed(c.Cavern, c.Ruin, c.Corner, c.N, floor)) });
                    arrivals.Enqueue(new Arrival(zone, baseIndex + c.N, c.Ruin, c.Corner, floor, template.Props, c.Cavern));
                    if (changed.Count > 0)
                        changedCells.Enqueue((zone, changed));
                    done++;
                    landStatus[zone] = $"stamping {done}/{fresh.Count}";
                    log.Info($"Stamped {c.Ruin} on landscape {zone} (cavern {c.Cavern}, outpost {baseIndex + c.N}): {VoxelTemplate.LastStampReport}; "
                        + $"heap {GC.GetTotalMemory(false) / 1048576} MB.");
                }
                // Dropped before the next ruin: a background collection, no long pause for the world tick.
                template = null;
                GC.Collect(2, GCCollectionMode.Forced, blocking: false, compacting: false);
            }
            File.AppendAllLines(marker, new[] { $"#complete\t{saved.Count + done}" });
            ready[zone] = 1;
            // The large-object heap is compacted at the runtime's next full collection (not forced here).
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            log.Info($"Outposts: landscape {zone} has its {saved.Count + done} outpost(s) ({done} stamped now in {watch.Elapsed.TotalMinutes:0.0} min). "
                + EnvironmentServer.Instance.MemoryReport());
        }

        /// <summary>
        /// World tick: outposts the worker placed go live (their cavern's creature group is rebuilt with the garrison, and the
        /// creature navigation drops its tiles under the new ruin, Pathing.OutpostsChanged), and their stamped cells go to the
        /// players on that landscape.
        /// </summary>
        private static void TakeArrivals()
        {
            while (arrivals.TryDequeue(out Arrival a))
                if (Add(a.Zone, a.Index, a.Ruin, a.Corner, a.Floor, a.Props, a.SlotCavern) is Outpost o)
                {
                    Pathing.OutpostsChanged(a.Zone);
                    Creatures.CavernChanged(o.Cavern);
                }
            while (changedCells.TryDequeue(out var c))
                ZoneTerrain.Broadcast(c.Cells, c.Zone);
        }
    }
}
