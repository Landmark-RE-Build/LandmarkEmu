// ClaimsHandler.cs: the Claims 0xF9 handlers, one per client message (rewrite Phase 4 lane L2, the per-family recipe in
// docs/packets/recipe.md; until then one handler forwarded every sub's bytes to Game.Sites.Claims.HandleRequest).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// ClaimsBase 0xF9 (u8 sub): build sites (<see cref="Game.Sites.Claims"/>, <see cref="Game.Sites.ClaimInventory"/>).
    /// The family class: a sub without a model goes to <see cref="Other"/>, the subs the server does not handle
    /// (SubmitContestEntry 0x41 and SetAdvetureMode 0x43 have their models and handlers in the Economy and Games lanes:
    /// Handlers/Economy/ClaimsContestHandler, Handlers/Games/ClaimsSetAdvetureModeHandler). A lenient request too short for
    /// its fields reads as <see cref="ZoneMessage.Truncated"/> and is treated as the old switch treated it.
    /// </summary>
    [ZoneFamily(ZoneBase.Claims)]
    public static class ClaimsHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>RequestAllClaimBasicInfo (0x19): the light list of the landscape's sites.</summary>
        [ZoneMessageHandler]
        public static void RequestAllClaimBasicInfo(WorldSession session, ClaimsRequestAllClaimBasicInfo request)
            => Game.Sites.Claims.SendBasicInfo(session.Player);

        /// <summary>PlaceClaimRequest (0x1A): the spot is checked and remembered until the player confirms.</summary>
        [ZoneMessageHandler]
        public static void PlaceClaimRequest(WorldSession session, ClaimsPlaceClaimRequest request)
            => Game.Sites.Claims.PlaceRequest(session.Player, request.X, request.Y, request.Z);

        /// <summary>PlaceClaimConfirm (0x1B): the site is created at the remembered spot.</summary>
        [ZoneMessageHandler]
        public static void PlaceClaimConfirm(WorldSession session, ClaimsPlaceClaimConfirm request)
            => Game.Sites.Claims.PlaceConfirm(session.Player, request.Accept);

        /// <summary>RequestClaimManagmentData (0x1C): the Site Management window opened.</summary>
        [ZoneMessageHandler]
        public static void RequestClaimManagmentData(WorldSession session, ClaimsRequestClaimManagmentData request)
            => Game.Sites.Claims.OpenManagement(session.Player);

        /// <summary>RequestEditClaimItemData (0x1E): the record of the selected site (a short body asks for site 0).</summary>
        [ZoneMessageHandler]
        public static void RequestEditClaimItemData(WorldSession session, ClaimsRequestEditClaimItemData request)
            => Game.Sites.Claims.SendEditData(session.Player, request.Claim);

        /// <summary>RequestUpkeepManagmentData (0x20): the upkeep data.</summary>
        [ZoneMessageHandler]
        public static void RequestUpkeepManagmentData(WorldSession session, ClaimsRequestUpkeepManagmentData request)
            => Game.Sites.Claims.SendUpkeepData(session.Player);

        /// <summary>ClaimRequestMoveItemToPlayer (0x23, admins): a site item to a player.</summary>
        [ZoneMessageHandler]
        public static void ClaimRequestMoveItemToPlayer(WorldSession session, ClaimsClaimRequestMoveItemToPlayer request)
            => Game.Sites.ClaimInventory.MoveToPlayer(session.Player, !request.Truncated, request.Claim, request.Player, request.Item);

        /// <summary>RequestClaimsByOwner (0x27): the player's own sites.</summary>
        [ZoneMessageHandler]
        public static void RequestClaimsByOwner(WorldSession session, ClaimsRequestClaimsByOwner request)
            => Game.Sites.Claims.SendClaimsByOwner(session.Player);

        /// <summary>SetItemName (0x2A): a new site name, applied once typing pauses.</summary>
        [ZoneMessageHandler]
        public static void SetItemName(WorldSession session, ClaimsSetItemName request)
            => Game.Sites.Claims.Rename(session.Player, request.Claim, request.Name);

        /// <summary>SetItemDescription (0x2B): a new welcome message, applied once typing pauses.</summary>
        [ZoneMessageHandler]
        public static void SetItemDescription(WorldSession session, ClaimsSetItemDescription request)
            => Game.Sites.Claims.Describe(session.Player, request.Claim, request.Text);

        /// <summary>SetTagString (0x2C): the site's tags.</summary>
        [ZoneMessageHandler]
        public static void SetTagString(WorldSession session, ClaimsSetTagString request)
            => Game.Sites.Claims.SetTags(session.Player, request.Claim, request.Tags);

        /// <summary>SetItemBasicPermissions (0x2D): the site's Default Access.</summary>
        [ZoneMessageHandler]
        public static void SetItemBasicPermissions(WorldSession session, ClaimsSetItemBasicPermissions request)
            => Game.Sites.Claims.SetDefaultPermissions(session.Player, request.Claim, request.Public, request.Group, request.Guild);

        /// <summary>SetItemIndividualPermission (0x2E): one player's Special Access.</summary>
        [ZoneMessageHandler]
        public static void SetItemIndividualPermission(WorldSession session, ClaimsSetItemIndividualPermission request)
            => Game.Sites.Claims.SetSpecialPermissions(session.Player, request.Claim, request.Name, request.Mask);

        /// <summary>DeleteClaimItem (0x2F): the owner deletes a site.</summary>
        [ZoneMessageHandler]
        public static void DeleteClaimItem(WorldSession session, ClaimsDeleteClaimItem request)
            => Game.Sites.Claims.Delete(session.Player, request.Claim);

        /// <summary>RequestPropExclusionArea (0x35): the prop exclusion areas (none).</summary>
        [ZoneMessageHandler]
        public static void RequestPropExclusionArea(WorldSession session, ClaimsRequestPropExclusionArea request)
            => Game.Sites.Claims.SendPropExclusionAreas(session.Player);

        /// <summary>SetClaimTime (0x40): the site's time of day.</summary>
        [ZoneMessageHandler]
        public static void SetClaimTime(WorldSession session, ClaimsSetClaimTime request)
            => Game.Sites.Claims.SetTime(session.Player, request.Claim, request.Hour, request.Rate, request.VisitorHour, request.VisitorRate);

        /// <summary>SetMusicOverrideId (0x42): the site's music (a short body is ignored).</summary>
        [ZoneMessageHandler]
        public static void SetMusicOverrideId(WorldSession session, ClaimsSetMusicOverrideId request)
        {
            if (!request.Truncated)
                Game.Sites.Claims.SetMusic(session.Player, request.Claim, request.Music);
        }

        /// <summary>
        /// OnClientRateClaim (0x44): the client reports a vote it just had confirmed. The vote itself is counted by Ratings
        /// (RatingBase); nothing to do or answer.
        /// </summary>
        [ZoneMessageHandler]
        public static void OnClientRateClaim(WorldSession session, ClaimsOnClientRateClaim request)
        {
        }

        /// <summary>UpdateAdventureFlags (0x45): the site's Play Mode Rules (a short body is only logged).</summary>
        [ZoneMessageHandler]
        public static void UpdateAdventureFlags(WorldSession session, ClaimsUpdateAdventureFlags request)
        {
            if (request.Truncated)
                log.Debug($"{session.Player.CharacterName}: short SetAdventureFlags ({request.Source.Length} bytes).");
            else
                Game.Sites.Claims.SetAdventureFlags(session.Player, request.Claim, request.Flags);   // the trailing u8 (always 1) is not needed
        }

        /// <summary>StartClaimPlacement (0x46): Site Management's "Place this build site", the same start as using a flag.</summary>
        [ZoneMessageHandler]
        public static void StartClaimPlacement(WorldSession session, ClaimsStartClaimPlacement request)
            => Game.Sites.Claims.BeginPlacement(session.Player);

        /// <summary>DebugAddItemClaim (0x60, admins): an item into a site's inventory.</summary>
        [ZoneMessageHandler]
        public static void DebugAddItemClaim(WorldSession session, ClaimsDebugAddItemClaim request)
            => Game.Sites.ClaimInventory.DebugAdd(session.Player, !request.Truncated, request.Item, request.Tint, request.Count,
                request.Target, request.Claim);

        /// <summary>PlayerEnteredClaim (0x63): the client says it walked onto a site.</summary>
        [ZoneMessageHandler]
        public static void PlayerEnteredClaim(WorldSession session, ClaimsPlayerEnteredClaim request)
            => Game.Sites.Claims.Entered(session.Player, request.Claim);

        /// <summary>Every other sub: one the server does not handle (counted unanswered and logged, Claims.HandleRequest).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Game.Sites.Claims.HandleRequest(session.Player, (byte)message.Sub, message.Body.ToArray());
    }
}
