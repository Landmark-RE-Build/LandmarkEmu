// DevCommands.Terrain.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Terrain group (the wiki's Terrain commands page, tools/wiki_reference.py). The voxel terrain:
// carving and digging, materials, cells and their layers, terrain memory, regeneration, coarse copies, ore veins, own-
// voxel walls and blocks, cavern floor checks, outpost landscapes and rotation.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Terrain group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunTerrain(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "carvefwd":
                {
                    // carvefwd <ahead m> <right m> <radius dm>: carve in front of the player (as they face), for
                    // screenshots of holes from the default camera.
                    string[] a = parts[1].Split(' ');
                    Player session = targets.FirstOrDefault();
                    if (session == null)
                        break;
                    var forward = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitZ, session.Facing);
                    forward.Y = 0;
                    forward = forward.LengthSquared() > 1e-6f ? System.Numerics.Vector3.Normalize(forward) : System.Numerics.Vector3.UnitZ;
                    var right = new System.Numerics.Vector3(forward.Z, 0, -forward.X);
                    var at = session.Position + forward * float.Parse(a[0], CultureInfo.InvariantCulture) + right * float.Parse(a[1], CultureInfo.InvariantCulture);
                    at.Y = TerrainHeights.HeightAt(at.X, at.Z, session.ZoneId) ?? at.Y;
                    var (cells, voxels) = Terrain.EnvironmentServer.Instance.Sphere(at, double.Parse(a[2], CultureInfo.InvariantCulture), 0, session.ZoneId);
                    Terrain.ZoneTerrain.Broadcast(cells, session.ZoneId);
                    log.Info($"Dug {voxels} voxels ahead at {at} (facing {forward}).");
                    break;
                }
                case "carve":
                {
                    // carve <dx> <dz> <radius dm> [dy]: carve a sphere at the ground next to the first player.
                    string[] a = parts[1].Split(' ');
                    Player session = targets.FirstOrDefault();
                    if (session == null)
                        break;
                    float x = session.Position.X + float.Parse(a[0], CultureInfo.InvariantCulture);
                    float z = session.Position.Z + float.Parse(a[1], CultureInfo.InvariantCulture);
                    float y = (TerrainHeights.HeightAt(x, z, session.ZoneId) ?? session.Position.Y)
                        + (a.Length > 3 ? float.Parse(a[3], CultureInfo.InvariantCulture) : 0f);
                    var (cells, voxels) = Terrain.EnvironmentServer.Instance.Sphere(new System.Numerics.Vector3(x, y, z),
                        double.Parse(a[2], CultureInfo.InvariantCulture), 0, session.ZoneId);
                    Terrain.ZoneTerrain.Broadcast(cells, session.ZoneId);
                    log.Info($"Dug {voxels} voxels at ({x:F1}, {y:F1}, {z:F1}).");
                    break;
                }
                case "dig":
                {
                    // dig [dx dy dz]: a pick swing at an offset from the player (default 2 m ahead, 1 m down).
                    string[] a = parts.Length > 1 ? parts[1].Split(' ') : Array.Empty<string>();
                    var digOffset = a.Length >= 3
                        ? new System.Numerics.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]))
                        : new System.Numerics.Vector3(2, -1, 0);
                    foreach (Player session in targets)
                        Abilities.Mine(session, 3253, session.Position + digOffset);
                    break;
                }
                case "cavelands":
                    // cavelands [zone]: every landscape with Chaos Caverns and where its outposts stand (Outposts,
                    // audit F2); with a zone, its outposts are queued for placement now (background, one at a time).
                    if (parts.Length > 1)
                        Outposts.Retry(uint.Parse(parts[1].Trim()));
                    log.Info("cavelands: " + Outposts.LandscapeReport());
                    break;
                case "outpostrotate":
                    // outpostrotate [zone|here] [count]: one rotation of a landscape's outposts now (Outposts.Rotation,
                    // audit F8), whatever OutpostRotationHours says: count outposts (default the configured share) get
                    // another ruin in their own cavern, in the background; outposts a player is near are skipped.
                    // Writes terrain edits and the landscape's outpost marker (back up server-data first).
                    {
                        string[] a = parts.Length > 1 ? parts[1].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                        uint zone = a.Length > 0 && a[0] != "here" ? uint.Parse(a[0]) : targets.FirstOrDefault()?.ZoneId ?? 0;
                        int count = a.Length > 1 ? int.Parse(a[1]) : 0;
                        log.Info("outpostrotate: " + Outposts.QueueRotation(zone, count));
                    }
                    break;
                case "matname":
                {
                    // matname <n>: VoxelMaterials rows with ID n and with ARRAY_INDEX n (name, item).
                    string n = parts[1].Trim();
                    string gameData = LandmarkEmulator.Shared.Configuration.SharedConfiguration.Configuration["GameDataPath"] ?? "gameData";
                    foreach (VoxelMaterialNameRow row in MaterialRows(gameData, n))
                    {
                        string name = LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(uint.Parse(row.NameStringId)) ?? "?";
                        log.Info($"Material ID {row.Id} index {row.ArrayIndex}: {name}, item {row.ItemId}");
                    }
                    break;
                }
                case "vertexonly":
                    // vertexonly on|off: keep the vertex-only voxels of client build diffs (round surfaces).
                    BlockData.KeepVertexOnly = parts.Length > 1 && parts[1].Trim() == "on";
                    log.Info($"Vertex-only voxels from build diffs: {(BlockData.KeepVertexOnly ? "kept" : "dropped")}.");
                    break;
                case "veinsweep":
                    // veinsweep: moves every vein that touches a build site out of it (sites placed before
                    // OreVeins.ClearSite existed, or veins generated before the site rule).
                    foreach (var claim in Claims.All())
                        Terrain.ZoneTerrain.ClearVeinsInSite(claim.ZoneId, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));
                    break;
                case "lodbuild":
                    // lodbuild: refreshes the coarse copies of the edits on the player's landscape now
                    // (TerrainLod; normally automatic once edits have been quiet for 20 s).
                    foreach (Player session in targets)
                    {
                        Terrain.EnvironmentServer.Instance.RefreshLodCopies(session.ZoneId);
                        break;
                    }
                    break;
                case "wall":
                {
                    // wall <dx> <dz> <length m> <height m> <x|z> [door m] [material]: a wall of the player's own voxels
                    // (the paste path, like ownblock: overlay + ownership, sent to everyone in range), 0.8 m thick,
                    // starting at that offset from the player and running along +x or +z from the ground up (each
                    // column's generated ground), with a doorway of that width (2.4 m tall) in its middle. Material 0
                    // takes the same wall away again (its voxels cleared: the generated ground shows). For the
                    // site-pathing test (story creatures must go through the doorway / around the wall).
                    string[] a = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    float F(int i) => float.Parse(a[i], CultureInfo.InvariantCulture);
                    float wdx = F(0), wdz = F(1), length = F(2), height = F(3);
                    bool alongX = a[4].Equals("x", StringComparison.OrdinalIgnoreCase);
                    float door = a.Length > 5 ? F(5) : 0f;
                    ushort material = a.Length > 6 ? ushort.Parse(a[6]) : (ushort)79;
                    const float thick = 0.8f, doorHeight = 2.4f;
                    double size = TerrainEdits.VoxelSize;
                    const int S = BlockData.Size;
                    foreach (Player session in targets)
                    {
                        var origin = session.Position + new System.Numerics.Vector3(wdx, 0f, wdz);
                        var byCell = new Dictionary<ulong, List<TerrainEdits.VoxelValue>>();
                        byte c = BlockData.CentreOffset;
                        for (float u = 0f; u < length; u += 0.4f)
                            for (float w = 0f; w < thick; w += 0.4f)
                            {
                                var column = origin + (alongX ? new System.Numerics.Vector3(u, 0f, w) : new System.Numerics.Vector3(w, 0f, u));
                                float ground = TerrainHeights.HeightAt(column.X, column.Z, session.ZoneId) ?? session.Position.Y;
                                bool inDoor = door > 0f && MathF.Abs(u - length / 2f) < door / 2f;
                                for (float h = inDoor ? doorHeight : -0.4f; h < height; h += 0.4f)
                                {
                                    (double gx, double gy, double gz) = TerrainEdits.ToGlobal(column with { Y = ground + h });
                                    long vx = (long)Math.Floor(gx / size), vy = (long)Math.Floor(gy / size), vz = (long)Math.Floor(gz / size);
                                    ulong cell = TerrainStore.CellId(TerrainEdits.Level, (uint)(vx / S), (uint)(vy / S), (uint)(vz / S));
                                    int index = TerrainEdits.VoxelIndex((int)(vx % S), (int)(vy % S), (int)(vz % S));
                                    if (!byCell.TryGetValue(cell, out var list))
                                        byCell[cell] = list = new List<TerrainEdits.VoxelValue>();
                                    if (list.All(v => v.Index != index))
                                        list.Add(material == 0 ? new TerrainEdits.VoxelValue(index, 0, 0, 0, 0, 0)
                                            : new TerrainEdits.VoxelValue(index, 3, material, c, c, c));
                                }
                            }
                        foreach ((ulong cell, var list) in byCell)
                            Terrain.EnvironmentServer.Instance.Write(cell, list, session.ZoneId, session.PlayerGuid);
                        Terrain.ZoneTerrain.Broadcast(byCell.Keys.ToList(), session.ZoneId);
                        log.Info($"wall: {session.CharacterName} {(material == 0 ? "cleared" : "built")} a {length:0.#} m × {height:0.#} m wall along {(alongX ? "+x" : "+z")} from "
                            + $"{origin} ({byCell.Values.Sum(l => l.Count)} voxels in {byCell.Count} cell(s)){(door > 0 ? $", doorway {door:0.#} m wide in the middle" : "")}.");
                    }
                    break;
                }
                case "terrainmem":
                    // terrainmem: edited terrain cells held, how many expanded, compact bytes.
                    log.Info(Terrain.EnvironmentServer.Instance.MemoryReport());
                    break;
                case "ownblock":
                {
                    // ownblock [material] [edge voxels]: a cube built 3 m east of the player as the player's own
                    // voxels (the paste path: overlay + Voxel Vision ownership), sent to everyone in range.
                    string[] a = parts.Length > 1 ? parts[1].Split(' ') : new string[0];
                    ushort material = a.Length > 0 ? ushort.Parse(a[0]) : (ushort)79;
                    int edge = a.Length > 1 ? int.Parse(a[1]) : 4;
                    foreach (Player session in targets)
                    {
                        (double gx, double gy, double gz) = TerrainEdits.ToGlobal(session.Position + new System.Numerics.Vector3(3f, 0.5f, 0f));
                        double size = TerrainEdits.VoxelSize;
                        long vx0 = (long)Math.Floor(gx / size), vy0 = (long)Math.Floor(gy / size), vz0 = (long)Math.Floor(gz / size);
                        var byCell = new Dictionary<ulong, List<TerrainEdits.VoxelValue>>();
                        for (long vx = vx0; vx < vx0 + edge; vx++)
                            for (long vy = vy0; vy < vy0 + edge; vy++)
                                for (long vz = vz0; vz < vz0 + edge; vz++)
                                {
                                    const int S = BlockData.Size;
                                    ulong cell = TerrainStore.CellId(TerrainEdits.Level, (uint)(vx / S), (uint)(vy / S), (uint)(vz / S));
                                    int index = TerrainEdits.VoxelIndex((int)(vx % S), (int)(vy % S), (int)(vz % S));
                                    if (!byCell.TryGetValue(cell, out var list))
                                        byCell[cell] = list = new List<TerrainEdits.VoxelValue>();
                                    byte c = BlockData.CentreOffset;
                                    list.Add(new TerrainEdits.VoxelValue(index, 3, material, c, c, c));
                                }
                        foreach ((ulong cell, var list) in byCell)
                            Terrain.EnvironmentServer.Instance.Write(cell, list, session.ZoneId, session.PlayerGuid);
                        Terrain.ZoneTerrain.Broadcast(byCell.Keys.ToList(), session.ZoneId);
                        foreach (ulong cell in byCell.Keys)
                            log.Info($"{session.CharacterName}: ownblock cell {cell:X16}: " + string.Join(", ",
                                Terrain.EnvironmentServer.Instance.OwnershipCensus(session.ZoneId, cell).Select(kv => $"{kv.Key} owns {kv.Value}")));
                    }
                    break;
                }
                case "cavecheck":
                {
                    // cavecheck [zone|all]: does every cavern entry point of the landscape have a floor (Caves.CheckFloors), and
                    // where do its cavern graveyards' arrivals stand: on the plinth, the client's own floor under them, their
                    // depth below the ground, how many random trips may use (Graveyards.CheckReport). all = every landscape
                    // with cavern graveyards, in the background.
                    string which = parts.Length > 1 ? parts[1].Trim() : "";
                    if (which.Equals("all", StringComparison.OrdinalIgnoreCase))
                    {
                        List<uint> lands = Caves.GraveyardLandscapes.ToList();
                        System.Threading.Tasks.Task.Run(() =>
                        {
                            foreach (uint land in lands)
                                log.Info("cavecheck: " + Graveyards.CheckReport(land));
                        });
                        log.Info($"cavecheck: checking the cavern graveyards of {lands.Count} landscape(s) in the background.");
                        break;
                    }
                    uint zone = which.Length > 0 ? uint.Parse(which) : 0;
                    log.Info("cavecheck: " + Caves.CheckFloors(zone));
                    log.Info("cavecheck: " + Graveyards.CheckReport(zone == 0 ? TerrainStore.HomeContinent : zone));
                    break;
                }
                case "cellstats":
                {
                    // cellstats [x y z]: what the stored layers of the cell at the player (or a local point) hold.
                    string[] a = parts.Length > 1 ? parts[1].Split(' ') : Array.Empty<string>();
                    foreach (Player session in targets)
                    {
                        var at = a.Length >= 3 ? new System.Numerics.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2])) : session.Position;
                        log.Info($"cellstats {at}: {Terrain.EnvironmentServer.Instance.Describe(at, session.ZoneId)}");
                    }
                    break;
                }
                case "clearcell":
                    // clearcell <hex cell id>: drop every override in one terrain cell on the player's landscape.
                    foreach (Player session in targets)
                    {
                        ulong cell = Convert.ToUInt64(parts[1], 16);
                        Terrain.EnvironmentServer.Instance.ClearCell(cell, session.ZoneId);
                        Terrain.ZoneTerrain.Broadcast(new[] { cell }, session.ZoneId);
                    }
                    break;
                case "veins":
                {
                    // veins <radius>: shows every vein within the radius (the Holoseeker's overlay); veins 0 clears it.
                    foreach (Player session in targets)
                        if (float.Parse(parts[1]) > 0)
                            log.Info($"{Terrain.VeinOverlay.Send(session, Terrain.VeinOverlay.Holoseeker, float.Parse(parts[1]))} vein cells shown.");
                        else
                            Terrain.VeinOverlay.End(session, Terrain.VeinOverlay.Holoseeker);
                    break;
                }
                case "regendelay":
                    // regendelay <seconds>: terrain regeneration delay (default 1200), checked again now.
                    Terrain.EnvironmentServer.Instance.SetRegenerationDelay(TimeSpan.FromSeconds(double.Parse(parts[1])));
                    break;
                case "nearvein":
                    // nearvein [radius]: the nearest ore veins (kind, nearest point, distance); "nearvein go" stands
                    // the player 2 m from the nearest one.
                    foreach (Player session in targets)
                    {
                        var near = Terrain.EnvironmentServer.Instance.VeinsNear(session.Position, parts.Length > 1 && parts[1] == "go" ? 400f : 80f, session.ZoneId);
                        foreach (var (vein, at, distance) in near.Take(6))
                            log.Info($"vein {vein.Info.Definition.Name} ({vein.Points.Count} points, {vein.Cells.Count} cells) at {at} {distance:F1} m");
                        if (parts.Length > 1 && parts[1] == "go" && near.FirstOrDefault(n => !n.Vein.Cave) is { Vein: not null } surface)
                        {
                            // Stand on the ground 3 m from where the vein comes out of it.
                            var p0 = surface.Vein.Points[0];
                            var start = TerrainEdits.ToLocal(p0.X, p0.Y, p0.Z);
                            Teleport.To(session, start + new System.Numerics.Vector3(0, 2f, 3f));
                            log.Info($"nearvein go: {surface.Vein.Info.Definition.Name} starts at {start}");
                        }
                    }
                    break;
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }

        /// <summary>
        /// The VoxelMaterials rows of <paramref name="gameData"/> the dev command matname lists: ID or ARRAY_INDEX equal to
        /// <paramref name="n"/> (as text), and the row long enough for ITEM_ID. Step S10 of the rework: read with the
        /// typed client-table reader (columns by header name, every cell kept as text; cells 0, 1, 2 and 40 by index
        /// before); the header line and '#' comment lines are no longer compared with <paramref name="n"/>.
        /// </summary>
        internal static IEnumerable<VoxelMaterialNameRow> MaterialRows(string gameData, string n)
            => ClientTable<VoxelMaterialNameRow>.Load(gameData).Rows.Where(r => r.ItemId != null && (r.Id == n || r.ArrayIndex == n));

        /// <summary>A row of the client's VoxelMaterials.txt as matname reads it: the cells as text (lenient: a row too
        /// short for a column has null there).</summary>
        [ClientTable("VoxelMaterials.txt", Lenient = true)]
        internal sealed class VoxelMaterialNameRow
        {
            public string Id { get; set; }
            public string ArrayIndex { get; set; }
            public string NameStringId { get; set; }
            public string ItemId { get; set; }
        }
    }
}
