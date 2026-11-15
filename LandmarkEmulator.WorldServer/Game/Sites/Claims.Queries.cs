// Claims.Queries.cs: part of the partial class Claims (main file: Claims.cs).
//
// Read-only lookups over the site list: search, by id / landscape / owner, the site at a point and its height and box,
// boxes in a range (heals, destruction), ownership tests and free-spot checks.

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>
        /// Sites on a landscape whose name or tags contain every word of <paramref name="query"/> (case ignored) — the
        /// world map's site search (Commerce CommerceSearch).
        /// </summary>
        public static List<ulong> Search(uint zone, string query)
        {
            string[] words = (query ?? "").ToLowerInvariant().Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            lock (sync)
                return claims.Where(c => c.ZoneId == zone && words.Length > 0
                        && words.All(w => (c.Name ?? "").ToLowerInvariant().Contains(w) || (c.Tags ?? "").ToLowerInvariant().Contains(w)))
                    .Select(c => c.Id).ToList();
        }



        /// <summary>Every build site (a copy of the list).</summary>
        public static List<ClaimModel> All()
        {
            lock (sync)
                return claims.ToList();
        }

        /// <summary>A build site by id, or null.</summary>
        public static ClaimModel Get(ulong claimId)
        {
            lock (sync)
                return claims.FirstOrDefault(c => c.Id == claimId);
        }

        /// <summary>Build sites on a landscape (the Landscapes window's claim count).</summary>
        public static int CountOn(uint zone)
        {
            lock (sync)
                return claims.Count(c => c.ZoneId == zone);
        }

        /// <summary>The build sites on a landscape (a copy; event island expiry and its dry run).</summary>
        public static List<ClaimModel> On(uint zone)
        {
            lock (sync)
                return claims.Where(c => c.ZoneId == zone).OrderBy(c => c.Id).ToList();
        }

        /// <summary>The owner of a build site (0 when there is no such site).</summary>
        public static ulong OwnerOf(ulong claimId)
        {
            lock (sync)
                return claims.FirstOrDefault(c => c.Id == claimId)?.OwnerGuid ?? 0;
        }

        /// <summary>The build site containing a local-space point on a landscape, or null.</summary>
        public static ulong? ClaimAt(uint zone, Vector3 local)
        {
            var p = TerrainEdits.ToGlobal(local);
            lock (sync)
                return claims.FirstOrDefault(c => c.ZoneId == zone && p.X >= c.MinX && p.X <= c.MaxX && p.Y >= c.MinY
                    && p.Y <= c.MaxY && p.Z >= c.MinZ && p.Z <= c.MaxZ)?.Id;
        }

        /// <summary>The height range (client local metres) of the build site containing a local-space point, or null.</summary>
        public static (float MinY, float MaxY)? SiteHeightAt(uint zone, Vector3 local)
        {
            var p = TerrainEdits.ToGlobal(local);
            ClaimModel c;
            lock (sync)
                c = claims.FirstOrDefault(c => c.ZoneId == zone && p.X >= c.MinX && p.X <= c.MaxX && p.Y >= c.MinY
                    && p.Y <= c.MaxY && p.Z >= c.MinZ && p.Z <= c.MaxZ);
            if (c == null)
                return null;
            double originY = TerrainStore.ZoneOrigin.Y;
            return ((float)((c.MinY - originY) / 10), (float)((c.MaxY - originY) / 10));
        }

        /// <summary>
        /// The box of the build site containing a local-space point, in client local metres (centre and the half length of
        /// its 3-D diagonal), or null. For the Escape menu's "Evac to Safety" on a site (TeleportRequests): the client's
        /// target is the site box's centre plus that half diagonal + 10 m along the player's heading (FUN_1435fdb70).
        /// </summary>
        public static (Vector3 Centre, float HalfDiagonal)? SiteBoxAt(uint zone, Vector3 local)
        {
            var p = TerrainEdits.ToGlobal(local);
            ClaimModel c;
            lock (sync)
                c = claims.FirstOrDefault(c => c.ZoneId == zone && p.X >= c.MinX && p.X <= c.MaxX && p.Y >= c.MinY
                    && p.Y <= c.MaxY && p.Z >= c.MinZ && p.Z <= c.MaxZ);
            if (c == null)
                return null;
            var centre = TerrainEdits.ToLocal((c.MinX + c.MaxX) / 2, (c.MinY + c.MaxY) / 2, (c.MinZ + c.MaxZ) / 2);
            double dx = c.MaxX - c.MinX, dy = c.MaxY - c.MinY, dz = c.MaxZ - c.MinZ;
            return (centre, (float)(Math.Sqrt(dx * dx + dy * dy + dz * dz) / 2 / 10));
        }

        /// <summary>Build-site boxes (global dm) on a landscape that touch a box.</summary>
        public static List<(double MinX, double MinY, double MinZ, double MaxX, double MaxY, double MaxZ)> BoxesIn(uint zone,
            (double X, double Y, double Z) min, (double X, double Y, double Z) max)
        {
            lock (sync)
                return claims.Where(c => Overlaps(c, zone, min, max))
                    .Select(c => ((double)c.MinX, (double)c.MinY, (double)c.MinZ, (double)c.MaxX, (double)c.MaxY, (double)c.MaxZ)).ToList();
        }

        /// <summary>The player's own sites (a copy, taken under the lock).</summary>
        private static List<ClaimModel> OwnedBy(ulong player)
        {
            lock (sync)
                return claims.Where(c => c.OwnerGuid == player).ToList();
        }

        /// <summary>Does the site lie on <paramref name="zone"/> and touch the global box?</summary>
        private static bool Overlaps(ClaimModel c, uint zone, (double X, double Y, double Z) min, (double X, double Y, double Z) max)
            => c.ZoneId == zone && c.MinX <= max.X && c.MaxX >= min.X && c.MinY <= max.Y && c.MaxY >= min.Y && c.MinZ <= max.Z && c.MaxZ >= min.Z;

        /// <summary>
        /// Every build site's box (global dm) with its landscape (the claim's ZoneId, as <see cref="BoxesIn"/> keys it): what
        /// a remote Environment Server is sent instead of asking <see cref="BoxesIn"/> (terrain-service.md §5.2 / §5.5,
        /// Terrain.RemoteEnvironmentServer).
        /// </summary>
        public static List<(uint Zone, double[] Box)> AllBoxes()
        {
            lock (sync)
                return claims.Select(c => (c.ZoneId, new double[] { c.MinX, c.MinY, c.MinZ, c.MaxX, c.MaxY, c.MaxZ })).ToList();
        }

        /// <summary>
        /// A build site as voxel destruction sees it (<see cref="VoxelDestruction"/>): its box (global dm), whether it is in
        /// Play Mode and its Play Mode Rules mask (<see cref="ClaimModel.AdventureFlags"/>).
        /// </summary>
        public readonly record struct DestructionSite(ulong Id, double MinX, double MinY, double MinZ, double MaxX, double MaxY, double MaxZ,
            bool Playing, ulong AdventureFlags)
        {
            public bool Contains(double x, double y, double z)
                => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY && z >= MinZ && z <= MaxZ;

            /// <summary>Play Mode Rules bit 4 "Block Voxel Destruction" (default off = destruction allowed, P5969).</summary>
            public bool RuleBlocks => (AdventureFlags & AdventureBlockVoxelDestruction) != 0;
        }

        /// <summary>The build sites on a landscape touching a box (global dm), with their mode and Play Mode Rules.</summary>
        public static List<DestructionSite> DestructionSitesIn(uint zone, (double X, double Y, double Z) min, (double X, double Y, double Z) max)
        {
            lock (sync)
                return claims.Where(c => Overlaps(c, zone, min, max))
                    .Select(c => new DestructionSite(c.Id, c.MinX, c.MinY, c.MinZ, c.MaxX, c.MaxY, c.MaxZ, playing.Contains(c.Id), c.AdventureFlags))
                    .ToList();
        }

        /// <summary>Is a global point inside any build site on a landscape?</summary>
        public static bool IsInsideAny(uint zone, double x, double y, double z)
        {
            lock (sync)
                return claims.Any(c => c.ZoneId == zone && x >= c.MinX && x <= c.MaxX && y >= c.MinY && y <= c.MaxY
                    && z >= c.MinZ && z <= c.MaxZ);
        }

        /// <summary>Is the player standing inside one of their own build sites?</summary>
        public static bool IsOnOwnSite(Player session)
        {
            var p = TerrainEdits.ToGlobal(session.Position);
            uint zone = session.ZoneId;
            lock (sync)
                return claims.Any(c => c.OwnerGuid == session.PlayerGuid && c.ZoneId == zone
                    && p.X >= c.MinX && p.X <= c.MaxX && p.Y >= c.MinY && p.Y <= c.MaxY && p.Z >= c.MinZ && p.Z <= c.MaxZ);
        }

        /// <summary>Does a character own a build site anywhere?</summary>
        public static bool Owns(ulong ownerGuid)
        {
            lock (sync)
                return claims.Any(c => c.OwnerGuid == ownerGuid);
        }

        /// <summary>
        /// Would a site centred on a global point keep out of every other site's buffer? As the client checks it
        /// (FUN_142d28700 on the root-site index): the new box may not come within <see cref="BufferFromCentre"/> of another
        /// site's centre on any axis (x, y and z).
        /// </summary>
        public static bool IsFree(uint zone, double x, double y, double z)
        {
            lock (sync)
                return !claims.Any(c => c.ZoneId == zone
                    && Math.Abs(x - (c.MinX + c.MaxX) / 2) < HalfSize + BufferFromCentre
                    && Math.Abs(y - (c.MinY + c.MaxY) / 2) < HalfHeight + BufferFromCentre
                    && Math.Abs(z - (c.MinZ + c.MaxZ) / 2) < HalfSize + BufferFromCentre);
        }

        /// <summary>The same, ignoring height (for picking a spot before the ground height is known).</summary>
        public static bool IsFree(uint zone, double x, double z)
        {
            lock (sync)
                return !claims.Any(c => c.ZoneId == zone
                    && Math.Abs(x - (c.MinX + c.MaxX) / 2) < HalfSize + BufferFromCentre
                    && Math.Abs(z - (c.MinZ + c.MaxZ) / 2) < HalfSize + BufferFromCentre);
        }
    }
}
