// Claims.Lifecycle.cs: part of the partial class Claims (main file: Claims.cs).
//
// Sites coming and going: abandoning and deleting a site, removing sites (database, every player's view, the owners'
// rows), a deleted character's sites and access entries, granted (Pioneer) and server-owned sites, and moving a site to
// another landscape.

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>Gives up every claim the player owns (dev command for now; later the claim management UI).</summary>
        public static void Abandon(Player session)
        {
            List<ClaimModel> mine = OwnedBy(session.PlayerGuid);
            if (mine.Count > 0)
                Remove(mine, $"abandoned by {session.CharacterName}");
        }

        /// <summary>
        /// DeleteClaimItem (sub 0x2F: u64 claim id, bool, bool) from the Site Management window. As the client's dialog
        /// promises: the site goes, its terrain returns to its natural state and the Build Site Flag comes back. Answered
        /// with DeleteClaimItemReply (sub 0x30, reader FUN_142d00b70: u64 id, u32 result; client FUN_142d29200: 2 = done,
        /// 0x12 "must be on the same Landscape", 0x14 "site has a game object", others "Unable to recover build site")
        /// and fresh management data. The site's inventory (<see cref="ClaimInventory"/>, L146) comes back with it: its
        /// props as materials (P4870, launch rule) and its unplaced items as themselves. P0079's 2014 rule ("You can no
        /// longer delete a claim unless you have room in your inventory for all the items on it and the claim flag")
        /// predates the overflow tab (P0862): returned items that do not fit the bag wait in overflow, so a delete is not
        /// refused for room [I: that the overflow superseded the check].
        /// </summary>
        public static void Delete(Player player, ulong claimId)
        {
            Player session = player;
            ClaimModel claim;
            lock (sync)
                claim = claims.FirstOrDefault(c => c.Id == claimId && c.OwnerGuid == session.PlayerGuid);
            // Remote Environment Server away (terrain-service.md §6): the site's design could not be saved nor its terrain
            // reverted, so the delete is refused ("Unable to recover build site") and can be tried again.
            uint result = claim == null ? DeleteFailed
                : claim.ZoneId != session.ZoneId ? DeleteForeignLandscape
                : InstancedGames.HasGame(claim.Id) ? DeleteHasGame
                : !Terrain.EnvironmentServer.Instance.Available ? DeleteFailed
                : DeleteDone;
            if (result == DeleteFailed && claim != null && !Terrain.EnvironmentServer.Instance.Available)
                SendLostServerConnection(session);
            if (result != DeleteDone)
                claim = null;
            if (claim != null)
            {
                Remove(new List<ClaimModel> { claim }, $"deleted by {session.CharacterName}", sendUpkeep: false);
                // "A copy of your current Build Site will be created and stored in your Designs list" (the dialog), with
                // the site's screenshots (SiteDesigns.Save).
                var (_, built) = SiteDesigns.Save(claim);
                int refunded = SiteDesigns.Refund(session, built);
                List<ulong> reverted = Terrain.EnvironmentServer.Instance.RevertBox(claim.MinX, claim.MinY, claim.MinZ,
                    claim.MaxX, claim.MaxY, claim.MaxZ, claim.ZoneId);
                Terrain.ZoneTerrain.Broadcast(reverted, claim.ZoneId);
                // Props come back as materials (hotfix 26 Apr 2016, P4870; TASKS 6.39), chests' contents to overflow.
                var propMaterials = new List<(uint Item, uint Count)>();
                int returned = Props.ReturnInBox(session,
                    TerrainEdits.ToLocal(claim.MinX, claim.MinY, claim.MinZ),
                    TerrainEdits.ToLocal(claim.MaxX, claim.MaxY, claim.MaxZ), claim.ZoneId,
                    propMaterials);
                // The site's unplaced inventory items (L146; ClaimInventory) come back too — bag, then overflow (P0862).
                int unplaced = ClaimInventory.ReturnUnplaced(session, claim);
                log.Info($"Deleted site {claim.Id}: {reverted.Count} cell(s) reverted, {returned} prop(s) returned as "
                    + $"{propMaterials.Sum(m => (long)m.Count)} material item(s), {refunded} voxel material item(s) returned, "
                    + $"{unplaced} inventory item stack(s) returned.");
            }
            session.Send(new ClaimsDeleteClaimItemReply { Claim = claimId, Result = result });
            SendManagementData(session);
            SendUpkeepData(session);
            SendClaimsByOwner(session);
        }

        /// <summary>
        /// Deletes claims, from the database and from every player's view. Owners online get fresh Site Management rows
        /// (<see cref="SendSiteRows"/>) unless the caller sends them itself (<paramref name="sendUpkeep"/> false).
        /// </summary>
        private static void Remove(List<ClaimModel> gone, string reason, bool sendUpkeep = true)
        {
            // The site's Special Access entries go with it (memory and the claim_permission rows, which have no foreign
            // key): ids restart from the highest stored one at the next start (Load), so the newest site's id is handed
            // out again after a restart, and its old entries gave the new owner's site to the old site's guests
            // (bughunt-build B3).
            List<ulong> ids = gone.Select(c => c.Id).ToList();
            lock (sync)
            {
                claims.RemoveAll(c => gone.Any(g => g.Id == c.Id));
                foreach (ulong id in ids)
                    special.Remove(id);
            }
            // Its Pioneer slab marker too, for the same reason: a new site given the id must not inherit the old one's slab
            // state (no slab of its own, its Starting Location at the old slab's height; Pioneer.ForgetSlab).
            foreach (ClaimModel claim in gone)
                Pioneer.ForgetSlab(claim.Id, claim.ZoneId, $"site removed: {reason}");
            // Owners online drop it from their own sites (My Sites) too, not just from the area.
            foreach (ClaimModel claim in gone)
                PlayerManager.FindByGuid(claim.OwnerGuid)?.Send(InfoUpdate(claim, InfoDeleted));
            if (sendUpkeep)
                foreach (ulong ownerGuid in gone.Select(c => c.OwnerGuid).Distinct())
                    if (PlayerManager.FindByGuid(ownerGuid) is Player owner)
                        SendSiteRows(owner);
            Db.World.Save(c =>
                {
                    c.Claim.RemoveRange(gone);
                    c.ClaimPermission.RemoveRange(c.ClaimPermission.Where(p => ids.Contains(p.ClaimId)));
                })
                .ContinueWith(t => log.Error(t.Exception, "Failed to delete claims."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            foreach (var group in gone.GroupBy(c => c.ZoneId))
            {
                PlayerManager.InZone(group.Key).SendToAll(AoiUpdate(false, Array.Empty<ClaimModel>(), group.Select(c => c.Id).ToList()));
            }
            log.Info($"Removed {gone.Count} claim(s): {reason}.");
        }

        /// <summary>
        /// A character was deleted (CharacterDeletion's sweep). Deleting a character saves each of its build sites on
        /// that world as a design (26 Apr 2016, P4958): each of its sites is saved as a design,
        /// packed and removed as an expired site is (<see cref="SiteContents.Pack"/>: design, terrain back, props and
        /// resources to the owner's mail — which nobody reads any more, kept for the record), and "Names of deleted
        /// characters no longer remain in the Special Access list" (11 May 2016, P5412): its access rows go from every site,
        /// and the owners' open Site Management data is refreshed.
        /// </summary>
        public static void CharacterDeleted(ulong characterId, string name)
        {
            List<ClaimModel> owned;
            List<ulong> accessOn;
            lock (sync)
            {
                owned = claims.Where(c => c.OwnerGuid == characterId).ToList();
                accessOn = special.Where(s => s.Value.Remove(characterId)).Select(s => s.Key).ToList();
                specialNames.Remove(characterId);
            }
            if (owned.Count > 0)
            {
                Remove(owned, $"owner {name} deleted");
                foreach (ClaimModel claim in owned)
                    SiteContents.Pack(claim);
            }
            if (accessOn.Count > 0)
            {
                Db.World.Save(c =>
                {
                    foreach (ulong claimId in accessOn)
                        if (c.ClaimPermission.Find(claimId, characterId) is ClaimPermissionModel row)
                            c.ClaimPermission.Remove(row);
                });
                foreach (ulong claimId in accessOn)
                    if (Get(claimId) is ClaimModel site)
                    {
                        Resend(site);
                        if (PlayerManager.FindByGuid(site.OwnerGuid) is Player owner)
                            SendEditData(owner, site.Id);
                    }
            }
            if (owned.Count > 0 || accessOn.Count > 0)
                log.Info($"Deleted character {name}: {owned.Count} site(s) saved as designs and removed, Special Access left on {accessOn.Count} site(s).");
        }

        /// <summary>
        /// Gives a character a build site without a flag (the Pioneer start: new players begin on a site of their own).
        /// Centre in global units. Players on that landscape are sent it.
        /// </summary>
        public static ClaimModel Grant(ulong ownerGuid, string ownerName, uint zone, double x, double y, double z)
        {
            var claim = new ClaimModel
            {
                Id = (ulong)Interlocked.Increment(ref nextId),
                OwnerGuid = ownerGuid,
                Name = $"{ownerName}'s Claim",
                MinX = x - HalfSize,
                MaxX = x + HalfSize,
                MinY = y - HalfHeight,
                MaxY = y + HalfHeight,
                MinZ = z - HalfSize,
                MaxZ = z + HalfSize,
                ZoneId = zone,
                DefaultPermissions = DefaultAccess
            };
            lock (sync)
                claims.Add(claim);
            // An id handed out again keeps no older site's slab state, so Pioneer.Place can queue this site's own slab
            // (Pioneer.ForgetSlab).
            Pioneer.ForgetSlab(claim.Id, claim.ZoneId, "id handed out again (granted site)");
            Terrain.ZoneTerrain.ClearVeinsInSite(claim.ZoneId, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));
            Gathering.SitePlaced(claim.ZoneId, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));   // the trees in it go
            Db.World.Save(c => c.Claim.Add(claim))
                .ContinueWith(t => log.Error(t.Exception, $"Failed to save claim {claim.Id}."),
                    System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            PlayerManager.InZone(zone).SendToAll(AoiUpdate(false, new[] { claim }, Array.Empty<ulong>()));
            if (PlayerManager.FindByGuid(ownerGuid) is Player owner)
                SendSiteRows(owner);
            log.Info($"Granted {ownerName} site {claim.Id} on landscape {zone}.");
            return claim;
        }

        /// <summary>
        /// Moves a site to another landscape / spot (Pioneer.MoveOldSites: the old Pioneer lands 417-421), centred on a
        /// global point at the launch size, keeping its id, owner, name, tags, access and settings (everything keyed by the
        /// claim id). Only the site record moves: the voxels and props on the old spot stay there. The new box is kept clear
        /// of ore veins as a granted site's is; players on either landscape get the AOI change, an online owner their rows.
        /// False when there is no such site.
        /// </summary>
        public static bool Relocate(ulong claimId, uint zone, double x, double y, double z)
        {
            ClaimModel claim;
            uint from;
            lock (sync)
            {
                claim = claims.FirstOrDefault(c => c.Id == claimId);
                if (claim == null)
                    return false;
                from = claim.ZoneId;
                claim.ZoneId = zone;
                (claim.MinX, claim.MaxX, claim.MinY, claim.MaxY, claim.MinZ, claim.MaxZ) =
                    (x - HalfSize, x + HalfSize, y - HalfHeight, y + HalfHeight, z - HalfSize, z + HalfSize);
            }
            // A slab stays at the old spot with the other voxels: its marker no longer describes the site (Pioneer.ForgetSlab).
            Pioneer.ForgetSlab(claimId, from, $"site moved to landscape {zone}");
            Terrain.ZoneTerrain.ClearVeinsInSite(zone, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));
            Gathering.SitePlaced(zone, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));   // the trees at the new spot go
            (double a, double b, double d, double e, double f, double g) = (claim.MinX, claim.MaxX, claim.MinY, claim.MaxY, claim.MinZ, claim.MaxZ);
            Db.World.Save(db =>
            {
                var model = new ClaimModel { Id = claimId };
                db.Claim.Attach(model);
                model.ZoneId = zone;
                (model.MinX, model.MaxX, model.MinY, model.MaxY, model.MinZ, model.MaxZ) = (a, b, d, e, f, g);
                db.MarkModified(model, nameof(model.ZoneId), nameof(model.MinX), nameof(model.MaxX), nameof(model.MinY),
                    nameof(model.MaxY), nameof(model.MinZ), nameof(model.MaxZ));
            }).ContinueWith(t => log.Error(t.Exception, $"Failed to save the move of claim {claimId}."),
                System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            ClaimsUpdateClaimsAOI removed = AoiUpdate(false, Array.Empty<ClaimModel>(), new[] { claimId });
            PlayerManager.InZone(from).SendToAll(removed);
            ClaimsUpdateClaimsAOI added = AoiUpdate(false, new[] { claim }, Array.Empty<ulong>());
            PlayerManager.InZone(zone).SendToAll(added);
            if (PlayerManager.FindByGuid(claim.OwnerGuid) is Player owner)
                SendSiteRows(owner);
            return true;
        }

        /// <summary>
        /// A site the server itself places (the Landmarks of Landmark, <see cref="LandmarksOfLandmark"/>): kept in memory
        /// only (registered again at every start, never saved), owned by a guid no character has, so its Default Access
        /// applies to every player (no building, mining or props: only staff could edit them, Domino, forum 57799 #6)
        /// and it never expires. Players on its landscape are sent it.
        /// </summary>
        public static void AddServerSite(ClaimModel claim)
        {
            lock (sync)
            {
                if (claims.Any(c => c.Id == claim.Id))
                    return;
                claims.Add(claim);
            }
            Gathering.SitePlaced(claim.ZoneId, (claim.MinX, claim.MinY, claim.MinZ), (claim.MaxX, claim.MaxY, claim.MaxZ));
            PlayerManager.InZone(claim.ZoneId).SendToAll(AoiUpdate(false, new[] { claim }, Array.Empty<ulong>()));
        }
    }
}
