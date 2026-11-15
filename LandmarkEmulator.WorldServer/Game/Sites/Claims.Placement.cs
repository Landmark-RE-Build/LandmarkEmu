// Claims.Placement.cs: part of the partial class Claims (main file: Claims.cs).
//
// Placing a build site: starting placement (flag or Site Management), the owner's slot limit, the request with its spot
// checks (other sites' buffers, outpost exclusion spheres, height against the ground), the confirmation that creates
// the site, and the dev shortcut through the same path.

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>
        /// Using a Build Site Flag: Command 0x4D InteractionClaim (<see cref="CommandInteractionClaim"/>, client
        /// FUN_143311590), body u32 result. 2 puts the client
        /// into build-site placement (ControllerClaimPlacement); any other value is shown as that claim error instead
        /// (FUN_142d29240), so a player who can't place a site is told why before placement starts (otherwise each
        /// refused placement puts them straight back into placement mode: the "stuck flag" of 2026-10-12).
        /// </summary>
        public static void BeginPlacement(Player session)
        {
            uint result = OwnerRefusal(session) ?? ResultPlaced;
            session.Send(new CommandInteractionClaim { Result = result });
        }

        /// <summary>
        /// Refusals that don't depend on the spot: already at the site limit (10). Pioneer landscapes are allowed
        /// (sites on Pioneer islands since 29 Sep 2016, P6500) and no flag is needed (see above).
        /// </summary>
        private static uint? OwnerRefusal(Player session)
        {
            lock (sync)
                if (claims.Count(c => c.OwnerGuid == session.PlayerGuid) >= SlotsOf(session.PlayerGuid))
                    return ResultMaxOwned;
            return null;
        }

        /// <summary>
        /// PlaceClaimRequest (0x1A {f64 x, f64 y, f64 z global centre, ...}): checks the spot and remembers it until the
        /// player confirms. PlaceClaimResponse result 1 shows the client's confirmation dialog; a refusal code shows its
        /// text and puts the client back into placement (FUN_142fbc270).
        /// </summary>
        public static void PlaceRequest(Player player, double x, double y, double z)
        {
            Player session = player;
            uint result = CanPlace(session, x, y, z);
            if (result == ResultConfirm)
                lock (sync)
                    pending[session] = (x, y, z);
            log.Info($"{session.CharacterName} asks to claim at ({x:F0}, {y:F0}, {z:F0}): result {result}.");

            // PlaceClaimResponse (ClaimsPlaceClaimResponse): the result (1 = ok → the confirmation dialog), the upkeep days
            // and the expiry (Unix seconds; the dialog shows its local time). Zeros showed "0 days".
            uint days = SiteUpkeep.DaysOf(session.PlayerGuid);
            session.Send(new ClaimsPlaceClaimResponse
            {
                Result = result,
                MaxDaysUpkeep = days,
                Expiry = (ulong)GameClock.UtcNowOffset.AddDays(days).ToUnixTimeSeconds(),
            });
        }

        /// <summary>
        /// Can the player place a site centred on a global point? <see cref="ResultConfirm"/>, or the refusal the client
        /// shows: Pioneer landscape, no flag, site limit (<see cref="OwnerRefusal"/>), unknown landscape (3), too close
        /// to another site (26, <see cref="IsFree(uint, double, double, double)"/>), or on a graveyard (3
        /// "Claims.InvalidClaimLocation", as the client's own exclusion-sphere check FUN_142dc6870 answers;
        /// <see cref="Graveyards.BlocksSite"/>; graveyards can't be claimed, P3548).
        /// </summary>
        private static uint CanPlace(Player session, double x, double y, double z)
        {
            if (Landscapes.Get(session.ZoneId) == null)
                return ResultInvalidLocation;
            if (HeightRefusal(session.ZoneId, x, y, z) is uint tooFar)
                return tooFar;
            if (OwnerRefusal(session) is uint refusal)
            {
                if (refusal == ResultMaxOwned)
                {
                    // The client's text says how to get more sites; also say where the existing one is, which is easy to
                    // forget when it is on another landscape.
                    ClaimModel owned;
                    lock (sync)
                        owned = claims.FirstOrDefault(c => c.OwnerGuid == session.PlayerGuid);
                    uint text = owned == null ? 0 : Landscapes.Get(owned.ZoneId)?.NameText ?? 0;
                    string where = LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(text) ?? $"landscape {owned?.ZoneId}";
                    if (owned != null)
                        Chat.System(session, $"Your Build Site \"{owned.Name}\" is on {where}.");
                }
                return refusal;
            }
            if (!IsFree(session.ZoneId, x, y, z))
                return ResultBufferOverlap;
            // The Spire area (90 m round the Hub, P1832 "You can no longer place a claim in this area") and the graveyards: the
            // client refuses both itself (code 3), except for a player with FreeBuild or a site expansion, so the server too.
            if (Spire.BlocksSite(session.ZoneId, x, y, z, HalfSize, HalfHeight))
                return ResultInvalidLocation;
            return Graveyards.BlocksSite(session.ZoneId, x, y, z, HalfSize, HalfHeight) ? ResultInvalidLocation : ResultConfirm;
        }

        /// <summary>
        /// The client's test of a build site against a ClaimPlacementExclusionZoneSphere (trace/0695/spire-claims.md, verified):
        /// the sphere's octree box is a column (FUN_1436dd1a0: ±r on x and z, unbounded in y), so a site whose box overlaps it on
        /// x and z (|dx|, |dz| &lt; half size + r) and whose middle is closer than r + its half diagonal (FUN_1436ddd80) is
        /// refused. Local metres for the centres, decimetres for the half sizes.
        /// </summary>
        internal static bool InExclusionSphere(Vector3 centre, float radius, Vector3 middle, double halfSize, double halfHeight)
        {
            float half = (float)(halfSize / 10), diagonal = (float)(Math.Sqrt(2 * halfSize * halfSize + halfHeight * halfHeight) / 10);
            return Math.Abs(middle.X - centre.X) < half + radius && Math.Abs(middle.Z - centre.Z) < half + radius
                && Vector3.Distance(middle, centre) < radius + diagonal;
        }

        /// <summary>
        /// Is a point (global dm) inside any build site's box on a landscape, within <paramref name="marginXZ"/> dm on x / z? Pure
        /// geometry, no permissions: trees and plants keep out of sites whoever may build there (Claims.MayEdit(0, …) let
        /// them grow in sites whose Default Access includes Build).
        /// </summary>
        public static bool CoversPoint(uint zone, double x, double y, double z, double marginXZ = 0)
        {
            lock (sync)
                return claims.Any(c => c.ZoneId == zone && x >= c.MinX - marginXZ && x <= c.MaxX + marginXZ && y >= c.MinY - 10
                    && y <= c.MaxY && z >= c.MinZ - marginXZ && z <= c.MaxZ + marginXZ);
        }

        /// <summary>
        /// How far a site's centre may sit from the ground below it, metres (client constants, StringHashToValue.txt,
        /// same in 0.589 and 0.695): ClaimPlacement.TerrainFollowHeightOffsetMin -75 and ...Max 150. The placement tool
        /// (0.695 FUN_143662a00 reads them into DAT_14528f6d4 / DAT_14528f6d0; 0.589 FUN_1435afc20, DAT_1451b4d04 /
        /// DAT_1451b4d00) keeps its height offset (tool +0x88, moved by Ctrl+wheel) between them (0.695 FUN_143662f30 end;
        /// reset into the range on start, FUN_143663900) and puts the box's bottom at ground + offset − half the box
        /// height
        /// (FUN_143664280; 0.589 FUN_1435b0150 / FUN_1435b0b20 / FUN_1435b14a0: the ground from FUN_1430a8040 at the box's
        /// centre x / z, half height = ClaimSize y × 0.5), so the requested centre is ground + offset. With the 180 m box
        /// that is: at most 15 m of the box above ground when sunk, at most 60 m of air under it when floated — as the
        /// notes put it, a site may sink a little into the ground or float a little above it (21 Mar 2016, P4135), and
        /// none may sit far from the surface underground (P4298). The 0.695 tool code and its defaults (100 / -100) are the
        /// same as 0.589's [P] (trace/0695/phaseE4-constants.md F3).
        /// </summary>
        private const float TerrainFollowHeightOffsetMin = -75f, TerrainFollowHeightOffsetMax = 150f;

        /// <summary>
        /// Slack on the height limits, metres (<b>ours</b>): our ground (TerrainHeights, sampled from the client's own
        /// heightmap function on a 2 m grid, bilinear) can differ a little from the client's sample, and the cursor box is
        /// snapped to the voxel grid (FUN_1435b0ef0).
        /// </summary>
        private const float HeightSlack = 2f;

        /// <summary>
        /// TASKS 6.47: refuses a site centre (global dm) further from the generated ground than the client's placement tool
        /// allows (<see cref="TerrainFollowHeightOffsetMin"/>): result 3 "Claims.InvalidClaimLocation" ("The Build Site
        /// location selected is invalid."). The client can't ask for such a centre itself; this stops a crafted request.
        /// No ground known there (no height grid): no check. Null when allowed.
        /// </summary>
        private static uint? HeightRefusal(uint zone, double x, double y, double z)
        {
            var origin = TerrainStore.ZoneOrigin;
            float lx = (float)((x - origin.X) / 10), ly = (float)((y - origin.Y) / 10), lz = (float)((z - origin.Z) / 10);
            if (TerrainHeights.HeightAt(lx, lz, zone) is not float ground)
                return null;
            float offset = ly - ground;
            if (offset >= TerrainFollowHeightOffsetMin - HeightSlack && offset <= TerrainFollowHeightOffsetMax + HeightSlack)
                return null;
            log.Info($"Site centre {offset:F0} m from the ground at ({lx:F0}, {lz:F0}): outside {TerrainFollowHeightOffsetMin}..{TerrainFollowHeightOffsetMax} m.");
            return ResultInvalidLocation;
        }

        /// <summary>
        /// PlaceClaimConfirm (0x1B {bool}): creates the site at the remembered centre, takes the flag, saves it, answers
        /// PlaceClaimComplete and tells everyone about the new site.
        /// </summary>
        public static void PlaceConfirm(Player player, bool accept)
        {
            Player session = player;
            (double X, double Y, double Z) centre;
            lock (sync)
            {
                if (!pending.Remove(session, out centre))
                    return;
            }
            if (!accept)
                return;
            uint result = CanPlace(session, centre.X, centre.Y, centre.Z);
            if (result != ResultConfirm)
            {
                SendComplete(session, result, null);
                return;
            }

            var claim = new ClaimModel
            {
                Id = (ulong)Interlocked.Increment(ref nextId),
                OwnerGuid = session.PlayerGuid,
                Name = $"{session.CharacterName}'s Claim",
                MinX = centre.X - HalfSize,
                MaxX = centre.X + HalfSize,
                MinY = centre.Y - HalfHeight,
                MaxY = centre.Y + HalfHeight,
                MinZ = centre.Z - HalfSize,
                MaxZ = centre.Z + HalfSize,
                ZoneId = session.ZoneId,
                DefaultPermissions = DefaultAccess
            };
            lock (sync)
                claims.Add(claim);
            // An id handed out again (Load restarts from the highest stored one; a wiped table from 1) keeps no older
            // site's slab state: EnsureStartingLocation below reads it (Pioneer.ForgetSlab).
            Pioneer.ForgetSlab(claim.Id, claim.ZoneId, "id handed out again (placed site)");
            Terrain.ZoneTerrain.ClearVeinsInSite(claim.ZoneId, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));
            Gathering.SitePlaced(claim.ZoneId, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));   // the trees in it go
            Db.World.Save(c => c.Claim.Add(claim))
                .ContinueWith(t => log.Error(t.Exception, $"Failed to save claim {claim.Id}."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);

            SendComplete(session, ResultPlaced, claim);
            // The placer too: PlaceClaimComplete alone doesn't make the client treat the new site as one it stands in
            // (props couldn't be placed in it until the next login, when the full list arrives).
            PlayerManager.InZone(claim.ZoneId).SendToAll(AoiUpdate(false, new[] { claim }, Array.Empty<ulong>()));
            log.Info($"{session.CharacterName} placed claim {claim.Id}.");
            Achievements.ClaimPlaced(session, claim.ZoneId);   // "Adventure landscape Build Site claimed" (511, TASKS 5.10)
            SendSiteRows(session);
            SendClaimsByOwner(session);
            EnsureStartingLocation(session);
        }

        /// <summary>Dev/testing: claims a site at the player's position through the normal request/confirm path.</summary>
        public static void DevPlaceHere(Player session)
        {
            var origin = TerrainStore.ZoneOrigin;
            Vector3 p = session.Position;
            PlaceRequest(session, origin.X + p.X * 10, origin.Y + p.Y * 10, origin.Z + p.Z * 10);
            PlaceConfirm(session, true);
        }
    }
}
