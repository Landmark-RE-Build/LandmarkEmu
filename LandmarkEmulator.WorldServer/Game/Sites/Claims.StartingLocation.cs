// Claims.StartingLocation.cs: part of the partial class Claims (main file: Claims.cs).
//
// Where players arrive at a player's site: the Starting Location prop (placed when missing) with its facing, else the
// site's centre above the ground or the Pioneer slab.

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>
        /// Where players arrive at a player's build site (travel, respawn): its Starting Location prop when it has one
        /// (story tools: "lets you specify where Luminaries go when they teleport to or revive at your Site"), else the
        /// centre. Also the site's id.
        /// </summary>
        /// <summary>
        /// Which way a visitor of this owner's site faces on arrival: its Starting Location's rotation (P5825: turning
        /// the prop sets the arrival direction; <see cref="Teleport.Rezone"/>), null without one.
        /// </summary>
        public static Quaternion? ArrivalFacingOf(ulong ownerGuid)
        {
            ClaimModel claim;
            lock (sync)
                claim = claims.FirstOrDefault(c => c.OwnerGuid == ownerGuid);
            return claim != null && Props.StartingLocationOn(claim.ZoneId, claim.Id) is Props.PlacedProp sl
                ? Props.RotationOf(sl.Spawn.Guid) : null;
        }

        public static (Vector3 Position, uint Zone, ulong ClaimId)? ArrivalOf(ulong ownerGuid)
        {
            ClaimModel claim;
            lock (sync)
                claim = claims.FirstOrDefault(c => c.OwnerGuid == ownerGuid);
            if (claim == null || CentreOf(ownerGuid) is not (Vector3 centre, uint zone))
                return null;
            // One per site since TASKS 6.37 (a second placement moves the first); sites that got two before take the newest.
            Vector3? start = Props.StartingLocationOn(zone, claim.Id) is Props.PlacedProp sl
                ? new Vector3(sl.Spawn.Position.X, sl.Spawn.Position.Y, sl.Spawn.Position.Z) : null;
            return (start is Vector3 s ? s + new Vector3(0f, 0.5f, 0f) : centre, zone, claim.Id);
        }

        /// <summary>
        /// Every site has one Starting Location: wiki: a new site gets its Starting Location prop in the north-west
        /// corner (free, one per site; where visitors arrive and revive,
        /// <see cref="ArrivalOf"/>). Placed for the owner's sites on the landscape they are on when one is missing: right
        /// after a site is placed, and at world entry (sites granted while the owner was away, older sites).
        /// North-west is the site's -x / +z corner (the client's compass: heading 0 = +z = north [P], +x east [I];
        /// Pioneer.Slab.cs class notes). On a Pioneer site's "site" slab (stamped, or queued while PioneerSlab is "site")
        /// it stands on the slab's top 3 m in from that corner, as on live's 2016 Pioneer sites [P videos,
        /// trace/0695/pioneer-slab-live.md] (<see cref="Pioneer.StartingLocationOnSlab"/>); elsewhere 10 m in, on the
        /// ground (21 Mar 2016 notes: "the lower north west corner"; 1 Apr hotfix: at the terrain's surface level).
        /// </summary>
        public static void EnsureStartingLocation(Player session)
        {
            uint zone = session.ZoneId;
            List<ClaimModel> mine;
            lock (sync)
                mine = claims.Where(c => c.OwnerGuid == session.PlayerGuid && c.ZoneId == zone).ToList();
            if (mine.Count == 0)
                return;
            var starts = Props.PlacedOf(zone, new HashSet<uint> { StoryTools.StartingLocationProp });
            foreach (ClaimModel claim in mine)
            {
                if (starts.Any(p => ClaimAt(zone, p.Position) == claim.Id))
                    continue;
                ulong guid = Props.PlaceAt(session, StoryTools.StartingLocationProp, StartingLocationSpot(claim));
                log.Info($"Placed site {claim.Id}'s Starting Location (prop 0x{guid:X}).");
            }
        }

        /// <summary>
        /// Where <see cref="EnsureStartingLocation"/> puts a site's missing Starting Location (local metres): on its "site"
        /// slab 3 m in from the -x / +z corner (<see cref="Pioneer.StartingLocationOnSlab"/>), else 10 m in from that
        /// corner on the generated ground, kept 1 m inside the box's height.
        /// </summary>
        internal static Vector3 StartingLocationSpot(ClaimModel claim)
        {
            if (Pioneer.StartingLocationOnSlab(claim) is Vector3 onSlab)
                return onSlab;
            var origin = TerrainStore.ZoneOrigin;
            float x = (float)((claim.MinX - origin.X) / 10) + 10f, z = (float)((claim.MaxZ - origin.Z) / 10) - 10f;
            float minY = (float)((claim.MinY - origin.Y) / 10), maxY = (float)((claim.MaxY - origin.Y) / 10);
            return new Vector3(x, Math.Clamp(TerrainHeights.HeightAt(x, z, claim.ZoneId) ?? (minY + maxY) / 2, minY + 1f, maxY - 1f), z);
        }

        /// <summary>
        /// Local-space centre of a player's build site, if they have one: 1 m above its ground, or above its Pioneer "site"
        /// slab where that is higher (<see cref="Pioneer.SiteSlabSurface"/>: the ground at the middle is under the slab).
        /// </summary>
        public static (Vector3 Position, uint Zone)? CentreOf(ulong ownerGuid)
        {
            ClaimModel claim;
            lock (sync)
                claim = claims.FirstOrDefault(c => c.OwnerGuid == ownerGuid);
            if (claim == null)
                return null;
            var origin = TerrainStore.ZoneOrigin;
            float x = (float)(((claim.MinX + claim.MaxX) / 2 - origin.X) / 10), z = (float)(((claim.MinZ + claim.MaxZ) / 2 - origin.Z) / 10);
            float y = TerrainHeights.HeightAt(x, z, claim.ZoneId) ?? (float)(((claim.MinY + claim.MaxY) / 2 - origin.Y) / 10);
            if (Pioneer.SiteSlabSurface(claim) is float slab && slab > y)
                y = slab;
            return (new Vector3(x, y + 1f, z), claim.ZoneId);
        }
    }
}
