// Props.Queries.cs: part of the partial class Props (main file: Props.cs).
//
// Read-only lookups over the placed props: by guid, by owner, near a player, in a box or a build site, path obstacles
// for creature pathing, the stations and chests a prop provides, the prop definitions' names and models, and the
// client tables' rows (ClientRows).

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    public static partial class Props
    {
        /// <summary>
        /// The rows of a client table of the game data folder (GameDataPath) through <see cref="ClientTable{T}"/>
        /// (step S10 of the rework; columns by header name, invariant numbers), with GameDataFiles.Rows's rules for the
        /// file itself: a missing table gives no rows (a warning), and so does one that cannot be read (an error; with
        /// the typed reader also a header without a mapped column).
        /// </summary>
        internal static IReadOnlyList<T> ClientRows<T>() where T : class, new()
        {
            string file = ClientTable<T>.DeclaredFileName;
            string path = GameDataFiles.PathOf(file);
            if (!File.Exists(path))
            {
                log.Warn($"Game data table {file} not found at {path}.");
                return Array.Empty<T>();
            }
            try
            {
                return ClientTable<T>.Load(Path.GetDirectoryName(path) ?? "", file).Rows;
            }
            catch (Exception e) when (e is ClientTableException or IOException or UnauthorizedAccessException)
            {
                log.Error(e, $"Could not read game data table {file}.");
                return Array.Empty<T>();
            }
        }

        /// <summary>
        /// The placed props (anyone's) that stand in a selection box (local metres, <see cref="StandingIn"/>), free
        /// placements left out, as design props whose offset is the pivot's from <paramref name="gridZero"/> (the
        /// clipboard's grid point 0, Building.ClipboardGridZero), so a copied prop keeps its place relative to the copied
        /// voxels.
        /// </summary>
        public static List<DesignProp> InBox(uint zone, Vector3 min, Vector3 max, Vector3 gridZero)
            => StandingIn(zone, min, max).Where(p => !p.Free)
                .Select(p => new DesignProp(p.PropId, PivotOf(p) - gridZero,
                    p.Spawn.Rotation, p.Spawn.Scale, p.Spawn.TintAlias ?? "", p.CustomName ?? "", p.Text ?? ""))
                .ToList();

        /// <summary>
        /// The placed props (anyone's) that stand in a selection box (local metres, Building.HoldsProp: the point 2 cm up the
        /// prop's own up axis from its pivot, half-open per axis, so a prop on a face of the box goes with the side its body
        /// is on): what a selection Copy / Save Design copies (<see cref="InBox"/>, free placements left out) and a Delete /
        /// Cut takes down (<see cref="DisassembleInBox"/>, those the player may remove), one test for both.
        /// </summary>
        internal static List<PlacedProp> StandingIn(uint zone, Vector3 min, Vector3 max)
        {
            lock (sync)
                return props.Where(p => p.Placed && p.Zone == zone && Building.HoldsProp(min, max, PivotOf(p), p.Spawn.Rotation)).ToList();
        }

        private static Vector3 PivotOf(PlacedProp p) => new(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z);

        /// <summary>
        /// The placed props in a box (local metres) that block creature paths (Game/World/Pathing site grids, OPEN-LEADS L133;
        /// props, large trees most of all, got a much smaller collision area so creatures path past them more easily, 7
        /// Jun 2016, P5781): those whose model has a Models.txt PATH_BLOCK_RADIUS
        /// (<see cref="ModelFootprints"/>), the radius × the prop's scale around its PATH_BLOCK_OFFSET (turned with the prop).
        /// Left out: props still being positioned, free game markers and Linking Areas (<see cref="PlacedProp.Free"/>),
        /// creature spawners (the creature stands on its spawner), moving platforms and their docks (creatures may stand on
        /// them) and pack parts. Which models block is the client's table [P]; that live's server used that column for its
        /// mesh is [I] (the column's name; P5781 names props as path blockers).
        /// </summary>
        public static List<Pathing.Obstacle> PathObstaclesIn(uint zone, Vector3 min, Vector3 max)
        {
            var list = new List<Pathing.Obstacle>();
            lock (sync)
                foreach (PlacedProp p in props)
                {
                    if (!p.Placed || p.Free || p.Zone != zone || p.PackGroup != 0 || p.AwaitingPlacement)
                        continue;
                    Vector4 at = p.Spawn.Position;
                    if (at.X < min.X || at.X > max.X || at.Y < min.Y || at.Y > max.Y || at.Z < min.Z || at.Z > max.Z)
                        continue;
                    if (ModelFootprints.Of(p.Spawn.ModelId) is not (float radius, Vector3 offset) || radius <= 0f
                        || platformParts.Contains(p.PropId) || platformDocks.Contains(p.PropId) || IsSpawner(p.PropId))
                        continue;
                    float scale = p.Spawn.Scale.X > 0f ? p.Spawn.Scale.X : 1f;
                    var turn = new Quaternion(p.Spawn.Rotation.X, p.Spawn.Rotation.Y, p.Spawn.Rotation.Z, p.Spawn.Rotation.W);
                    Vector3 centre = new Vector3(at.X, at.Y, at.Z) + Vector3.Transform(offset * scale, turn.LengthSquared() > 0.0001f ? Quaternion.Normalize(turn) : Quaternion.Identity);
                    list.Add(new Pathing.Obstacle(p.Spawn.Guid, centre, radius * scale, at.Y));
                }
            return list;
        }

        /// <summary>A prop definition's name text (for the skipped-props list).</summary>
        public static uint NameIdOf(uint propId) => GameTables.PropDefs.GetEntry(propId)?.NameStringId ?? 0;

        /// <summary>Admin monitor (/admin/monitor): placed props per landscape.</summary>
        public static Dictionary<uint, int> PlacedByZone()
        {
            lock (sync)
                return props.Where(p => p.Placed).GroupBy(p => p.Zone).ToDictionary(g => g.Key, g => g.Count());
        }

        /// <summary>A placed prop's rotation (its spawn's quaternion), or null when there is no such prop.</summary>
        public static Quaternion? RotationOf(ulong guid)
        {
            lock (sync)
                return props.FirstOrDefault(p => p.Placed && p.Spawn.Guid == guid) is PlacedProp p
                    ? new Quaternion(p.Spawn.Rotation.X, p.Spawn.Rotation.Y, p.Spawn.Rotation.Z, p.Spawn.Rotation.W) : null;
        }

        /// <summary>A prop's internal name from the prop dump (e.g. "Spawner: Ruins: Barren Melee (100 Limit)"), or null.</summary>
        public static string InternalName(uint propId) => propInternalNames.TryGetValue(propId, out string n) ? n : null;

        public static uint ModelOf(uint propId) => propModels.TryGetValue(propId, out uint model) ? model : 0;

        /// <summary>
        /// Where a placed prop stands, or null when there is no such prop.
        /// </summary>
        /// <summary>Placed props of some prop definitions on a landscape: (guid, prop id, position, custom name).</summary>
        public static List<(ulong Guid, uint PropId, Vector3 Position, string Name)> PlacedOf(uint zone, ISet<uint> propIds)
        {
            lock (sync)
                return props.Where(p => p.Placed && p.Zone == zone && propIds.Contains(p.PropId))
                    .Select(p => (p.Spawn.Guid, p.PropId, new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z),
                        p.CustomName ?? ""))
                    .ToList();
        }

        /// <summary>
        /// Placed props of some prop definitions (null: all) on every landscape: (guid, prop id, zone, position, custom name).
        /// </summary>
        public static List<(ulong Guid, uint PropId, uint Zone, Vector3 Position, string Name)> PlacedAll(ISet<uint> propIds)
        {
            lock (sync)
                return props.Where(p => p.Placed && p.Zone != StowedZone && (propIds == null || propIds.Contains(p.PropId)))
                    .Select(p => (p.Spawn.Guid, p.PropId, p.Zone, new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z),
                        p.CustomName ?? ""))
                    .ToList();
        }

        public static System.Numerics.Vector3? PositionOf(ulong guid)
        {
            lock (sync)
            {
                PlacedProp prop = props.FirstOrDefault(p => p.Spawn.Guid == guid);
                return prop == null ? null : new Vector3(prop.Spawn.Position.X, prop.Spawn.Position.Y, prop.Spawn.Position.Z);
            }
        }

        /// <summary>The nearest placed chest within 20 m of a player on their landscape (0 = none).</summary>
        public static ulong NearestChest(Player session)
        {
            lock (sync)
                return props.Where(p => p.Zone == session.ZoneId && Chests.Slots(p.PropId) > 0)
                    .Select(p => (p, d: Vector3.Distance(new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z), session.Position)))
                    .Where(x => x.d < 20f).OrderBy(x => x.d).Select(x => x.p.Spawn.Guid).FirstOrDefault();
        }

        /// <summary>The nearest placed prop within 20 m of a player on their landscape (0 = none; dev "propmenu").</summary>
        public static ulong NearestPlaced(Player session)
        {
            lock (sync)
                return props.Where(p => p.Placed && p.Zone == session.ZoneId)
                    .Select(p => (p, d: Vector3.Distance(new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z), session.Position)))
                    .Where(x => x.d < 20f).OrderBy(x => x.d).Select(x => x.p.Spawn.Guid).FirstOrDefault();
        }

        /// <summary>Placed chests standing inside a build site (its "Chests" count, <see cref="PropLimits"/>).</summary>
        public static int ChestsOn(uint zone, ulong site) => CountChestsOn(zone, site);

        /// <summary>Placed chests standing inside a build site.</summary>
        private static int CountChestsOn(uint zone, ulong site)
        {
            List<PlacedProp> chests;
            lock (sync)
                chests = props.Where(p => p.Placed && p.Zone == zone && Chests.Slots(p.PropId) > 0).ToList();
            return chests.Count(p => Claims.ClaimAt(zone, new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z)) == site);
        }

        /// <summary>A placed prop by guid, or null.</summary>
        /// <summary>Every prop a player placed (copies of the list, any landscape).</summary>
        /// <summary>Placed props within <paramref name="range"/> metres of a player, nearest first.</summary>
        public static List<PlacedProp> PlacedNear(Player session, float range)
        {
            var me = session.Position;
            lock (sync)
                return props.Where(p => p.Zone == session.ZoneId
                        && Vector3.Distance(new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z), me) <= range)
                    .OrderBy(p => Vector3.Distance(new Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z), me)).ToList();
        }

        public static List<PlacedProp> OwnedBy(ulong ownerGuid)
        {
            lock (sync)
                return props.Where(p => p.OwnerGuid == ownerGuid).ToList();
        }

        /// <summary>
        /// A placed Mailbox (PropDefs 489): clicking it opens the player's own inbox, as the Spire's does (wiki
        /// "Mailbox": mail can be read anywhere, the mailbox just makes checking it more fun).
        /// </summary>
        public static bool IsMailbox(ulong guid) => Find(guid)?.PropId == 489;

        /// <summary>
        /// A placed Crimson Parlor (PropDefs 2942): clicking it opens the barber window, as the Spire's does — 7 Jun 2016,
        /// P5725: now at every spire hub, and as a prop for build sites (TASKS 3.3).
        /// </summary>
        public static bool IsParlor(ulong guid) => Find(guid)?.PropId == 2942;

        public static PlacedProp Find(ulong guid)
        {
            lock (sync)
                return byGuid.TryGetValue(guid, out PlacedProp p) ? p : null;
        }

        /// <summary>The crafting station a placed prop provides (0 = none).</summary>
        public static uint StationAt(ulong guid)
        {
            if (Spire.StationAt(guid) is uint spire and not 0)
                return spire;
            lock (sync)
                return CraftingStations.StationForProp(props.FirstOrDefault(p => p.Spawn.Guid == guid)?.PropId ?? 0);
        }
    }
}
