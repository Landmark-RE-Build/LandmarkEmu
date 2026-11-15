// Claims.Permissions.cs: part of the partial class Claims (main file: Claims.cs).
//
// Who may do what on a site: the edit / use checks other systems call, the build check for a whole edit box, copy and
// ownership checks over a box, the permission mask of one player, and Site Management's Default Access and Special
// Access (with the dev grant).

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>
        /// May this player change terrain or props at a global point? Used by mining, building and props.
        /// </summary>
        public static bool MayEdit(ulong playerGuid, double x, double y, double z, uint zone = 0)
            => Allows(playerGuid, x, y, z, PermissionBuild, zone);

        /// <summary>
        /// Does every claim covering a global point grant this player the permission bits? Outside claims: yes.
        /// Owners have everything; others get their Special Access, else the claim's Default Access.
        /// </summary>
        public static bool Allows(ulong playerGuid, double x, double y, double z, uint permission, uint zone = 0)
        {
            zone = zone == 0 ? TerrainStore.HomeContinent : zone;
            lock (sync)
                return claims.Where(c => c.ZoneId == zone && x >= c.MinX && x <= c.MaxX && y >= c.MinY && y <= c.MaxY && z >= c.MinZ && z <= c.MaxZ)
                    .All(c => (PermissionsFor(c, playerGuid) & permission) == permission);
        }

        /// <summary>
        /// The build check for one terrain cell (global box), done once per cell instead of per voxel (a 26-cell edit
        /// used to run ~200,000 locked scans of all sites; 2026-10-13: the remove tool stalled between clicks). Used by
        /// the build tools only (ZoneTerrain.MayApply: Building ApplyDiff / Heal / undo, BuildingClipboard paste) —
        /// mining and harvesting check <see cref="MayEdit"/>, which still allows the open world.
        /// <para>
        /// Building happens only on a site where the player may build (TASKS 6.46): Build Mode only works on a site
        /// where the player has build access (21 Mar 2016, P4141); pasting outside your own site was not intended (25
        /// May 2016, P5651); wiki Building Tools: only on your own sites or where the owner gave build access. A point
        /// is allowed when it lies inside a site granting <see cref="PermissionBuild"/>
        /// and inside no site refusing it. Returns null when the whole box is allowed (one granting site covers it, none
        /// refuses), else the point test. Refused edits get Response result 0xE ("Construction.InsufficentPermissions",
        /// "You do not have permission to build that here.").
        /// </para>
        /// </summary>
        public static Func<double, double, double, bool> BuildCheckIn(ulong playerGuid, uint zone,
            (double X, double Y, double Z) min, (double X, double Y, double Z) max)
        {
            zone = zone == 0 ? TerrainStore.HomeContinent : zone;
            List<(double MinX, double MinY, double MinZ, double MaxX, double MaxY, double MaxZ)> refused, granted;
            lock (sync)
            {
                var touching = claims.Where(c => Overlaps(c, zone, min, max)).ToList();
                refused = touching.Where(c => (PermissionsFor(c, playerGuid) & PermissionBuild) != PermissionBuild)
                    .Select(c => ((double)c.MinX, (double)c.MinY, (double)c.MinZ, (double)c.MaxX, (double)c.MaxY, (double)c.MaxZ)).ToList();
                granted = touching.Where(c => (PermissionsFor(c, playerGuid) & PermissionBuild) == PermissionBuild)
                    .Select(c => ((double)c.MinX, (double)c.MinY, (double)c.MinZ, (double)c.MaxX, (double)c.MaxY, (double)c.MaxZ)).ToList();
            }
            if (refused.Count == 0 && granted.Exists(b => min.X >= b.MinX && max.X <= b.MaxX && min.Y >= b.MinY && max.Y <= b.MaxY
                    && min.Z >= b.MinZ && max.Z <= b.MaxZ))
                return null;
            if (granted.Count == 0)
                return (_, _, _) => false;
            return (x, y, z) => granted.Exists(b => x >= b.MinX && x <= b.MaxX && y >= b.MinY && y <= b.MaxY && z >= b.MinZ && z <= b.MaxZ)
                && !refused.Exists(b => x >= b.MinX && x <= b.MaxX && y >= b.MinY && y <= b.MaxY && z >= b.MinZ && z <= b.MaxZ);
        }

        /// <summary>
        /// May the player copy (or save as a design) what lies in a global box? Every site overlapping it must grant them
        /// Get Inspired (<see cref="PermissionCopy"/> 0x100, Site Management's "Get Inspired" permission, text 576061);
        /// open land needs none, and the owner has it. Features audit #93 (2026-10-17): the permission was kept but
        /// never checked, so anyone could copy any site.
        /// </summary>
        public static bool MayCopyIn(ulong playerGuid, uint zone, (double X, double Y, double Z) min, (double X, double Y, double Z) max)
        {
            zone = zone == 0 ? TerrainStore.HomeContinent : zone;
            lock (sync)
                return claims.Where(c => Overlaps(c, zone, min, max))
                    .All(c => (PermissionsFor(c, playerGuid) & PermissionCopy) == PermissionCopy);
        }

        /// <summary>
        /// Does the player own every site that overlaps a global box (true when none does)? Player Studio designs go only
        /// on the player's own site (TASKS 6.45, BuildingClipboard paste).
        /// </summary>
        public static bool OwnsEverySiteIn(ulong playerGuid, uint zone, (double X, double Y, double Z) min, (double X, double Y, double Z) max)
        {
            zone = zone == 0 ? TerrainStore.HomeContinent : zone;
            lock (sync)
                return claims.Where(c => Overlaps(c, zone, min, max))
                    .All(c => c.OwnerGuid == playerGuid);
        }

        /// <summary>
        /// A player's permission mask in one site: everything for the owner, their Special Access entry if any (a 0 entry
        /// is "No Touching" and wins over Default Access), else the site's public Default Access.
        /// <para>
        /// This is the client's own rule [P]: 0.695 FUN_143c17590 (0.589 FUN_143b5b480) takes (player, guild guid, bool
        /// guild, bool group) and returns 0x11F for the owner (entry +0xd8), else the player's Special Access entry
        /// (FUN_143c17680), else the guild's (FUN_143c17520), else +0x2dc if the group flag is set, +0x2e0 if the guild
        /// flag is set, else +0x2d8 (public). Every caller passes both flags false and a constant invalid guild guid —
        /// the build / prop / chest pre-check FUN_142d98cc0 (callers FUN_142dc7540, FUN_14346d4a0, FUN_142dd15d0 with
        /// 0x10; FUN_142fa55e0 props), the access shown on entering a site (FUN_142db5ca0, FUN_142dbecb0), free camera
        /// (FUN_1435e4530, FUN_143607950) and the ability requirement ClientRequirementCasterOnClaim (FUN_14370f6e0, RTTI
        /// vtable slot). So in the client the group and guild masks never apply. The server does the same: granting group / guild mates more here would still be
        /// refused by their own client's pre-check, and granting less would let their client try what the server
        /// refuses. Guild Special Access entries (the record's second list) are not kept either: the shipped window
        /// only names players (Lua arg 4 of SetAdvancedSecuritySettings is always false).
        /// </para>
        /// </summary>
        private static uint PermissionsFor(ClaimModel claim, ulong playerGuid)
        {
            if (claim.OwnerGuid == playerGuid)
                return OwnerPermissions;
            if (special.TryGetValue(claim.Id, out var map) && map.TryGetValue(playerGuid, out uint mask))
                return mask;
            return claim.DefaultPermissions;
        }

        /// <summary>The claim a Site Management request is about: the id it names, or (0) the player's own site.</summary>
        private static ClaimModel OwnedClaim(Player session, ulong claimId)
        {
            lock (sync)
                return claims.FirstOrDefault(c => c.OwnerGuid == session.PlayerGuid && (claimId == 0 || c.Id == claimId));
        }

        /// <summary>
        /// SetItemBasicPermissions (0xF9/0x2D {u64 claim, u32 public, u32 group, u32 guild, u8 1}; 0.695 Lua
        /// Claims.SetBasicSecuritySettings FUN_1435e4180 → writer FUN_1435e6760) — "Default Access". All three masks
        /// are kept as sent and go back in the claim record and in ClaimInfoUpdate kind 5, so every client's claim entry
        /// holds exactly what the owner set (trace/0695/audit-wire-b.md #4: only the first used to be kept and was
        /// echoed into all three slots).
        /// <para>
        /// What the three are [P]: Site Management's data source names them PermissionsPublic / PermissionsGroup /
        /// PermissionsGuild (FUN_142db8ab0, from record +0xb8 / +0xbc / +0xc0). The shipped window (SecurityPanel.as, the
        /// same in 0.589 and 0.695) fills and wires only PublicSecurityDropdown and calls
        /// ClaimsWrapper.SetBasicSecuritySettings(guid, level) with Lua args 3 and 4 nil, which FUN_142dbd940 turns into
        /// 0: group and guild always arrive as 0. Its GroupSecurityDropdown / GuildSecurityDropdown are declared but
        /// never filled or listened to. Which access they would give is decided in <see cref="PermissionsFor"/>.
        /// </para>
        /// </summary>
        public static void SetDefaultPermissions(Player player, ulong claimId, uint everyone, uint group, uint guild)
        {
            Player session = player;
            ClaimModel claim = OwnedClaim(session, claimId);
            if (claim == null)
                return;
            claim.DefaultPermissions = everyone & OwnerPermissions;
            claim.GroupPermissions = group & OwnerPermissions;
            claim.GuildPermissions = guild & OwnerPermissions;
            ulong id = claim.Id;
            uint e = claim.DefaultPermissions, g = claim.GroupPermissions, u = claim.GuildPermissions;
            Db.World.SaveFields(new ClaimModel { Id = id }, model =>
            {
                model.DefaultPermissions = e;
                model.GroupPermissions = g;
                model.GuildPermissions = u;
            }, nameof(ClaimModel.DefaultPermissions), nameof(ClaimModel.GroupPermissions), nameof(ClaimModel.GuildPermissions));
            log.Info($"{session.CharacterName} set default access of claim {id} to 0x{e:X} (group 0x{g:X}, guild 0x{u:X}).");
            // ClaimInfoUpdate kind 5 instead of the whole record: the client sets the three masks on its claim entries
            // and recomputes the access of the site it stands in (FUN_142dbecb0 case 4, kinds 5-7).
            SendInfoToZone(claim, InfoUpdate(claim, InfoPermissions));
        }

        /// <summary>ResultResponse result: no player or guild by that name.</summary>
        private const uint NameNotFound = 0x17;

        /// <summary>
        /// Dev / tests: Special Access on the player's own (first) site, as Site Management sets it (0 = No Touching,
        /// 0x80000000 removes the entry).
        /// </summary>
        public static bool DevGrant(Player session, string name, uint mask)
        {
            ulong? id;
            lock (sync)
                id = claims.FirstOrDefault(c => c.OwnerGuid == session.PlayerGuid)?.Id;
            if (id == null)
                return false;
            SetSpecialPermissions(session, id.Value, name, mask);
            return true;
        }

        /// <summary>
        /// The mask Lua Claims.DeleteAdvancedSecuritySetting sends (0.695 FUN_1435e4400 sets 0x80000000) and the client's
        /// own entry update treats as "remove" (FUN_143c17b00 / FUN_143c17a50) [P].
        /// </summary>
        private const uint RemoveAccess = 0x80000000;

        /// <summary>
        /// SetItemIndividualPermission (0xF9/0x2E {u64 claim, u8, string player name, u8, u32 mask, u8}) — "Special
        /// Access". <see cref="RemoveAccess"/> removes the player's entry; any other mask, 0 included, is stored: the
        /// client's "No Touching" level maps to no bits (ClaimPermissionDefinitions 1 has no AccessLevelMappings rows, so
        /// FUN_143c0d900 sums to 0) and an entry of 0 still wins over Default Access in the client's rule
        /// (FUN_143c17590 returns the entry's value whenever FUN_143c17680 finds it). Until 2026-10-17 a 0 mask removed
        /// the entry, so a player set to No Touching kept the site's public access on the server.
        /// </summary>
        public static void SetSpecialPermissions(Player player, ulong claimId, string name, uint mask)
        {
            Player session = player;
            ClaimModel claim = OwnedClaim(session, claimId);
            if (claim == null || string.IsNullOrWhiteSpace(name))
                return;
            CharacterModel target = Db.Characters.GetCharacterByName(name.Trim()).GetAwaiter().GetResult();
            if (target == null)
            {
                // ClaimsBase 0x10 ResultResponse (ClaimsResultResponse): result 0x17 makes the client print its own
                // "player or guild not found" error with the name.
                session.Send(new ClaimsResultResponse { Result = NameNotFound, Name = name.Trim(), Claim = claimId });
                return;
            }
            ulong id = claim.Id, characterId = target.Id;
            bool remove = mask == RemoveAccess;
            mask &= OwnerPermissions;
            lock (sync)
            {
                if (!special.TryGetValue(id, out var map))
                    special[id] = map = new Dictionary<ulong, uint>();
                if (remove)
                    map.Remove(characterId);
                else
                    map[characterId] = mask;
                specialNames[characterId] = target.Name;
            }
            Db.World.Save(c =>
            {
                ClaimPermissionModel row = c.ClaimPermission.Find(id, characterId);
                if (remove)
                {
                    if (row != null)
                        c.ClaimPermission.Remove(row);
                }
                else if (row == null)
                    c.ClaimPermission.Add(new ClaimPermissionModel { ClaimId = id, CharacterId = characterId, Mask = mask });
                else
                    row.Mask = mask;
            });
            log.Info(remove ? $"{session.CharacterName} removed {target.Name}'s access on claim {id}."
                : $"{session.CharacterName} gave {target.Name} access 0x{mask:X} on claim {id}.");
            // ClaimInfoUpdate kind 6 {guid, value} instead of the whole record: every client on the landscape updates the
            // player's entry (or removes it with 0x80000000) and recomputes the access of the site it stands in.
            SendInfoToZone(claim, InfoUpdate(claim, InfoPlayerAccess, characterId, remove ? RemoveAccess : mask));
            // The owner's open Site Management dialog lists Special Access from the edit data (the named list, which
            // kind 6 does not touch): refresh it.
            SendEditData(session, id);
        }
    }
}
