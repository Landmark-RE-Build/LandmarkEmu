// Claims.Network.cs: part of the partial class Claims (main file: Claims.cs).
//
// ClaimsBase packets: the full and AOI site lists, the basic-info list, the owner's site rows, edit data, placement
// results, the claim record, info updates (game, music, tags, permissions) to one player or the landscape, the
// outposts' client-only banner sites, the lost-connection notice and the resend of a changed site. The layouts are the
// models' (LandmarkEmulator.Protocol/Zone/Messages/Claims/); this part maps the sites into them.

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>Sends every claim to a player who just entered the world (a full update).</summary>
        public static void SendAll(Player session)
        {
            List<ClaimModel> all;
            uint zone = session.ZoneId;
            lock (sync)
                all = claims.Where(c => c.ZoneId == zone).ToList();
            session.Send(AoiUpdate(true, all, Array.Empty<ulong>()));
            // The full update replaced the client's list: the outposts' banner sites (client-only records) are sent again.
            OutpostSites.Reset(session);
            // Site music isn't part of the site record: one info update per site that has some.
            foreach (ClaimModel claim in all.Where(c => MusicOf(c) != 0))
                session.Send(InfoUpdate(claim, InfoMusic));
            // Nor are the tags (the client fills them only from ClaimInfoUpdate kind 4).
            foreach (ClaimModel claim in all.Where(c => !string.IsNullOrEmpty(c.Tags)))
                session.Send(InfoUpdate(claim, InfoTags));
        }

        /// <summary>
        /// SendAllClaimBasicInfo (sub 1, <see cref="ClaimsSendAllClaimBasicInfo"/>): every site on the player's landscape,
        /// as root sites, its box in local metres. The client keeps them in its site index and shows them on the map.
        /// </summary>
        public static void DevSendBasicInfo(Player session) => SendBasicInfo(session);

        /// <summary>The answer to RequestAllClaimBasicInfo (0x19): SendAllClaimBasicInfo (sub 1).</summary>
        public static void SendBasicInfo(Player player)
        {
            Player session = player;
            List<ClaimModel> all;
            uint zone = session.ZoneId;
            lock (sync)
                all = claims.Where(c => c.ZoneId == zone).ToList();
            var origin = TerrainStore.ZoneOrigin;
            session.Send(new ClaimsSendAllClaimBasicInfo
            {
                Sites = all.Select(c => new ClaimsBasicData
                {
                    Id = c.Id,
                    ParentGroup = 0,                    // none (a root site)
                    Owner = c.OwnerGuid,
                    MinX = (float)((c.MinX - origin.X) / 10),
                    MinY = (float)((c.MinY - origin.Y) / 10),
                    MinZ = (float)((c.MinZ - origin.Z) / 10),
                    MaxX = (float)((c.MaxX - origin.X) / 10),
                    MaxY = (float)((c.MaxY - origin.Y) / 10),
                    MaxZ = (float)((c.MaxZ - origin.Z) / 10),
                }).ToList(),
            });
        }

        /// <summary>
        /// The Site Management window's rows after the player's site count changed (TASKS 3.26). The 0.695 window lists one
        /// row per site from the management data (claimsListDS, sub 8), then PlayerMaxRootClaims − that count "Place this
        /// build site" rows and a Buy row while below MaxRootClaimsAllowed, both from the upkeep data (sub 10); it re-lists
        /// when either data source changes (ClaimManagementWindowDocumentClass.as 113-129, 281-334), so both are sent.
        /// </summary>
        private static void SendSiteRows(Player session)
        {
            SendManagementData(session);
            SendUpkeepData(session);
        }

        /// <summary>
        /// ClaimsPacketLostClaimServerConnection (sub 0x12, header only; OPEN-LEADS L142; the layout and the client's
        /// handling: <see cref="ClaimsLostClaimServerConnection"/>) [P]: the client shows text 562155 "Unable to process the
        /// request. Connection to the Build SiteServer is unavailable." and blocks nothing. Sent when a site request is
        /// refused because the service holding the sites' terrain (the remote Environment Server, terrain-service.md §6)
        /// is away — the request's own refusal goes out as well. At most every 10 s per player [I: like
        /// <see cref="Terrain.ZoneTerrain.SendUnavailable"/>, so a repeated click does not stack messages].
        /// </summary>
        public static void SendLostServerConnection(Player session)
        {
            DateTime now = GameClock.UtcNow;
            lock (lastLostNotice)
            {
                if (lastLostNotice.TryGetValue(session, out DateTime last) && now - last < TimeSpan.FromSeconds(10))
                    return;
                lastLostNotice[session] = now;
                foreach (Player gone in lastLostNotice.Keys.Where(s => s.Disconnected).ToList())
                    lastLostNotice.Remove(gone);
            }
            session.Send(new ClaimsLostClaimServerConnection());
            log.Info($"{session.CharacterName}: site request refused, Environment Server unreachable (LostClaimServerConnection).");
        }

        /// <summary>
        /// EditClaimItemData (sub 9 {u64 id, bool, claim record}) for the named site, or the player's own site when the id is
        /// unknown. The client applies it to the site selected in Site Management.
        /// </summary>
        public static void SendEditData(Player player, ulong id)
        {
            Player session = player;
            ClaimModel claim;
            lock (sync)
                claim = claims.FirstOrDefault(c => c.Id == id) ?? claims.FirstOrDefault(c => c.OwnerGuid == session.PlayerGuid);
            if (claim == null)
                return;
            // {u64 id, bool is group, record}: true would send it to the group dialog and the site's Info tab would stay
            // on its defaults ("The Claim or Group", "Welcome!").
            session.Send(new ClaimsEditClaimItemData { Id = claim.Id, IsGroup = false, Claim = RecordOf(claim) });
        }

        /// <summary>PlaceClaimComplete (sub 7, reader FUN_142d08a50): u32 result (2 = placed), claim record.</summary>
        private static void SendComplete(Player session, uint result, ClaimModel claim)
            => session.Send(new ClaimsPlaceClaimComplete { Result = result, Claim = RecordOf(claim ?? new ClaimModel()) });

        /// <summary>
        /// AOIUpdate (sub 4 — the client dispatcher switches on sub-1; reader FUN_142d00720): bool full update,
        /// list of claim records added, list of u64 claim ids removed.
        /// </summary>
        private static ClaimsUpdateClaimsAOI AoiUpdate(bool full, IReadOnlyCollection<ClaimModel> added, IReadOnlyCollection<ulong> removed)
            => new() { Full = full, Added = added.Select(RecordOf).ToList(), Removed = removed.ToList() };

        /// <summary>
        /// SendClaimsByOwner (0x0F, <see cref="ClaimsSendClaimsByOwner"/>): the player's own sites, which the Travel
        /// window's My Sites lists, so sites on other landscapes (not in the AOI list) show up too. Each record carries
        /// owner, name, id, the box (global decimetres) and the landscape twice; the rest is empty.
        /// </summary>
        public static void SendClaimsByOwner(Player player)
        {
            Player session = player;
            List<ClaimModel> mine = OwnedBy(session.PlayerGuid);
            session.Send(new ClaimsSendClaimsByOwner
            {
                Owner = session.PlayerGuid,
                Sites = mine.Select(claim => new ClaimsOwnerRecord
                {
                    Owner = claim.OwnerGuid,
                    Name = claim.Name ?? "",
                    Id = claim.Id,
                    MinX = claim.MinX,
                    MinY = claim.MinY,
                    MinZ = claim.MinZ,
                    MaxX = claim.MaxX,
                    MaxY = claim.MaxY,
                    MaxZ = claim.MaxZ,
                    Landscape = claim.ZoneId,
                    Landscape2 = claim.ZoneId,
                }).ToList(),
            });
            // Tags of the player's sites on other landscapes (SendAll covers this one).
            foreach (ClaimModel claim in mine.Where(c => c.ZoneId != session.ZoneId && !string.IsNullOrEmpty(c.Tags)))
                session.Send(InfoUpdate(claim, InfoTags));
        }

        /// <summary>
        /// The claim record of a site (<see cref="ClaimsRecord"/>). Only id, owner, name and bounds are filled, with the
        /// access lists, the banner texts, the site's game, its time, mode and Play Mode Rules; the members, upkeep and
        /// contest data stay empty.
        /// </summary>
        private static ClaimsRecord RecordOf(ClaimModel claim)
        {
            // Special access: players {u64 guid, u32 mask} (the client's permission checks), guilds (none), then the named
            // list Site Management shows ("Unknown" without a name).
            Dictionary<ulong, uint> players;
            Dictionary<ulong, string> names;
            lock (sync)
            {
                players = special.TryGetValue(claim.Id, out var map) ? new Dictionary<ulong, uint>(map) : new();
                names = players.Keys.ToDictionary(k => k, k => specialNames.GetValueOrDefault(k, ""));
            }
            // Non-zero for the Landmarks of Landmark sites (LandmarksOfLandmark.cs, TASKS 3.20): the walk-on window shows the
            // contest-winner banner. 0 elsewhere.
            ulong adminTemplate = LandmarksOfLandmark.AdminTemplateOf(claim.Id);
            string[] winner = LandmarksOfLandmark.WinnerTextsOf(claim.Id);
            return new ClaimsRecord
            {
                Id = claim.Id,
                // A non-zero parent makes the client file the site under that group instead of treating it as a root site.
                ParentGroup = 0,
                Owner = claim.OwnerGuid,
                Name = claim.Name,
                // The Info tab shows the record's second name as the site's name and the description as its welcome message.
                DisplayName = claim.Name,
                Description = claim.Description ?? "",
                MinX = claim.MinX,
                MinY = claim.MinY,
                MinZ = claim.MinZ,
                MaxX = claim.MaxX,
                MaxY = claim.MaxY,
                MaxZ = claim.MaxZ,
                // Default Access: public, group, guild, each as the owner last sent it (0x2D).
                DefaultPermissions = claim.DefaultPermissions,
                GroupPermissions = claim.GroupPermissions,
                GuildPermissions = claim.GuildPermissions,
                PlayerAccess = players.Select(p => new ClaimsAccessEntry { Guid = p.Key, Mask = p.Value }).ToList(),
                NamedAccess = players.Select(p => new ClaimsNamedAccess { Guid = p.Key, Name = names[p.Key], Access = p.Value }).ToList(),
                AdminTemplate = adminTemplate,
                WinnerCompetitionName = winner?[0] ?? "",
                WinnerClaimName = winner?[1] ?? "",
                WinnerCompetitionDescription = winner?[2] ?? "",
                WinnerCompetitionDate = winner?[3] ?? "",
                WinnerContributors = winner?[4] ?? "",
                Game = GameOf(claim.Id),
                // Time of day inside the site: owner hour (-1 = world clock) and rate, then the same for visitors. Zeros
                // would force midnight with the clock stopped, so the sky changed on every entry.
                TimeHour = claim.TimeHour,
                TimeRate = claim.TimeRate,
                VisitorTimeHour = claim.VisitorTimeHour,
                VisitorTimeRate = claim.VisitorTimeRate,
                Mode = ModeOf(claim.Id),                // 2 = Play Mode
                // As stored by ClaimsPacketSetAdventureFlags (<see cref="SetAdventureFlags"/>; trace/0695/packets-695.md §6).
                AdventureFlags = claim.AdventureFlags & AdventureFlagMask,
            };
        }

        /// <summary>
        /// The site's game (shown by the walk-on window), as the Games lane gives it (<see cref="InstancedGames.GameInfo"/>).
        /// </summary>
        private static ClaimsGameInfo GameOf(ulong claimId) => InstancedGames.GameInfo(claimId);

        /// <summary>
        /// The site's game changed (created, removed, state or player count): ClaimInfoUpdate kind 0x11 to everyone on
        /// the landscape, which refreshes the walk-on window of players standing on the site. Players in the middle of a
        /// re-zone are skipped: a site update right behind ClientBeginZoning hung the client in QuerySimpleVisibility
        /// (2026-10-11); the site games send it to their own players once they have arrived (<see cref="SendGameInfoTo"/>).
        /// </summary>
        public static void SendGameInfo(ulong claimId)
        {
            ClaimModel claim = Get(claimId);
            if (claim == null)
                return;
            ZonePacket update = ZonePacket.Of(InfoUpdate(claim, InfoGame));
            foreach (Player other in PlayerManager.InZone(claim.ZoneId))
                if (other.RezoneTarget == null)
                    other.Send(update);
        }

        /// <summary>The site's game info (ClaimInfoUpdate 0x11) to one player.</summary>
        public static void SendGameInfoTo(Player session, ulong claimId)
        {
            ClaimModel claim = Get(claimId);
            if (claim != null)
                session.Send(InfoUpdate(claim, InfoGame));
        }

        /// <summary>
        /// ClaimInfoUpdate (sub 5, <see cref="ClaimsUpdateClaimInfo"/>): one fixed record the client reads fields from by
        /// kind. Kind 0x14 removes the site from the owner's own list as well; 0x15 applies the time block; 0x16 the site
        /// music. Kind 5 applies the three Default Access masks and kind 6 one player's Special Access (0x80000000 removes
        /// it); after kinds 5-7 and 0x11 the client recomputes the access of the site it stands in.
        /// </summary>
        private static ClaimsUpdateClaimInfo InfoUpdate(ClaimModel claim, uint kind, ulong guid = 0, uint value = 0)
            => new()
            {
                Claim = claim.Id,
                Kind = kind,
                // The first string is the name, and the tags for kind 4.
                Text = (kind == InfoTags ? claim.Tags : claim.Name) ?? "",
                // The Default Access masks (read for kind 5 only; always the site's own, never misleading).
                DefaultPermissions = claim.DefaultPermissions,
                GroupPermissions = claim.GroupPermissions,
                GuildPermissions = claim.GuildPermissions,
                // Kind 6 (player Special Access) / 7 (guild Special Access).
                Guid = guid,
                Value = value,
                Game = GameOf(claim.Id),                // kind 0x11 applies it
                TimeHour = claim.TimeHour,
                TimeRate = claim.TimeRate,
                VisitorTimeHour = claim.VisitorTimeHour,
                VisitorTimeRate = claim.VisitorTimeRate,
                Music = MusicOf(claim),                 // kind 0x16 applies it to the site
                Mode = ModeOf(claim.Id),                // kind 0x13 applies it (2 = Play Mode)
                // 0.695: the Play Mode Rules flags (new kind 0x17 applies them).
                AdventureFlags = claim.AdventureFlags & AdventureFlagMask,
            };

        /// <summary>
        /// A ClaimInfoUpdate to everyone on the site's landscape, except players in the middle of a re-zone (an update
        /// right behind ClientBeginZoning hung the client, <see cref="SendGameInfo"/>; they get the whole record with
        /// the area's sites when they arrive).
        /// </summary>
        private static void SendInfoToZone(ClaimModel claim, ClaimsUpdateClaimInfo update)
        {
            ZonePacket packet = ZonePacket.Of(update);
            foreach (Player other in PlayerManager.InZone(claim.ZoneId))
                if (other.RezoneTarget == null)
                    other.Send(packet);
        }

        /// <summary>
        /// Site records that exist on the client only (<see cref="OutpostSites"/>: the outposts' walk-on banners): added to
        /// and removed from one client's list (AOIUpdate, not a full update), never kept in the server's own list, so they
        /// play no part in the server's permissions, searches or placement rules.
        /// </summary>
        public static void SendDetachedSites(Player session, IReadOnlyCollection<ClaimModel> added, IReadOnlyCollection<ulong> removed)
            => session.Send(AoiUpdate(false, added, removed));

        /// <summary>Sends a changed claim to everyone (an AOI update re-adding it).</summary>
        private static void Resend(ClaimModel claim)
            => PlayerManager.InZone(claim.ZoneId).SendToAll(AoiUpdate(false, new[] { claim }, Array.Empty<ulong>()));
    }
}
