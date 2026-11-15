// Claims.Adventure.cs: part of the partial class Claims (main file: Claims.cs).
//
// Edit and Play Mode of sites: the mode the client is told, restoring the saved modes after a restart, switching a
// site's mode (F5, Adventure rounds) and the Play Mode Rules flags.

namespace LandmarkEmulator.WorldServer.Game.Sites
{
    public static partial class Claims
    {
        /// <summary>A site's mode for the client (record +0x348 / ClaimInfoUpdate 0x13 → claim entry +0x370).</summary>
        private static uint ModeOf(ulong claimId) => IsPlaying(claimId) ? PlayMode : EditMode;



        public const uint EditMode = 1, PlayMode = 2;
        private static bool modesRestored;

        /// <summary>
        /// Starts the story of every site its owner left in Play Mode (launch notes P4248 / P4351: after a server reset
        /// pathing creatures stopped until Play Mode was toggled; fixed 1 Apr 2016). Runs once, on the first tick, when
        /// props, creatures and story tools are loaded.
        /// </summary>
        private static void RestoreModes()
        {
            modesRestored = true;
            List<ClaimModel> saved;
            lock (sync)
                saved = claims.Where(c => c.PlayMode).ToList();
            foreach (ClaimModel claim in saved)
                ApplyMode(claim, true);
            if (saved.Count > 0)
                log.Info($"Restored Play Mode on {saved.Count} site(s).");
        }

        /// <summary>
        /// The owner, or a builder with full access, switched the site's mode (F5 / the Play Mode button). Everyone on the
        /// landscape learns it from ClaimInfoUpdate kind 0x13 (FUN_142d1ff50 → claim entry vtable +0x28, FUN_142d198a0),
        /// the mode being the record's last u32; the requester's client waits for it and shows "Claim.EnableNpcs.Failure"
        /// when the answer isn't Play while it asked for Play. Story tools (Links, creature spawners) start or stop.
        /// <para>
        /// Who may (TASKS 6.44): builders with full (Ultimate Power) access to someone else's site may switch Play /
        /// Edit mode (hotfix 11 May 2016, P5343) — the owner, or a player whose access there is Ultimate
        /// Power (<see cref="OwnerPermissions"/> 0x11F, every bit). The client asks for the site it stands in: Lua
        /// Claims.ToggleAdventureStatus (0.695 FUN_1435e62a0) takes the current claim (manager +0x348) and its mode
        /// (+0x378) and sends ClaimsPacketSetAdventureStatus 0xF9 / 0x43 {u64 claim, u32 status, u8 1} (FUN_142dd09b0),
        /// with no ownership test of its own. Claim 0 still means the requester's own site (<see cref="OwnedClaim"/>).
        /// </para>
        /// </summary>
        public static void SetAdventureStatus(Player session, ulong claimId, uint status)
        {
            ClaimModel claim = OwnedClaim(session, claimId);
            if (claim == null && claimId != 0 && Get(claimId) is ClaimModel shared
                && (PermissionsFor(shared, session.PlayerGuid) & OwnerPermissions) == OwnerPermissions)
                claim = shared;
            if (claim == null)
            {
                if (Get(claimId) is ClaimModel other)
                    session.Send(InfoUpdate(other, InfoMode));
                return;
            }
            bool wasPlaying = IsPlaying(claim.Id);
            ApplyMode(claim, status == PlayMode);
            bool play = status == PlayMode;
            // Edit → Play saves the site's story state (P5276): "The story on this Build Site has been saved!" (L22).
            if (play && !wasPlaying)
                StoryTools.AnnounceSaved(claim);
            if (claim.PlayMode != play)
            {
                claim.PlayMode = play;
                ulong id = claim.Id;
                Db.World.SaveFields(new ClaimModel { Id = id },
                    model => model.PlayMode = play, nameof(ClaimModel.PlayMode));
            }
            log.Info($"{session.CharacterName} switched site {claim.Id} to {(status == PlayMode ? "Play" : "Edit")} mode.");
            Achievements.SiteModeChanged(session, status == PlayMode);
        }

        /// <summary>
        /// Play Mode Rules bits (data source Claim.AdventureFlags, FUN_142dd2480: Value = bit): 1 Block Grappling Hook,
        /// 2 Block Boot Abilities, 4 Block Voxel Destruction, 8 Allow Free Camera, 0x10 Allow Flying Character Camera,
        /// 0x20 Allow Orbit Camera. Anything above 0x3F is dropped.
        /// </summary>
        public const ulong AdventureBlockGrapple = 0x1, AdventureBlockBootAbilities = 0x2, AdventureBlockVoxelDestruction = 0x4,
            AdventureAllowFreeCamera = 0x8, AdventureAllowFlyingCamera = 0x10, AdventureAllowOrbitCamera = 0x20,
            AdventureFlagMask = 0x3F;

        /// <summary>
        /// ClaimsPacketSetAdventureFlags (0.695 0xF9 / 0x45 {u64 claim, u64 mask, u8 1}; client FUN_142dd08e0 → writer
        /// FUN_142da6bd0): the owner changed the site's Play Mode Rules. Claim 0 (or -1: the client's "current claim"
        /// sentinel DAT_145476ff0 is normally substituted by the client itself, L55) means the site the player stands on.
        /// Only the owner may change them (as <see cref="SetAdventureStatus"/>; <b>inferred</b>: live may also have let
        /// builders with a manage permission do it — L-note in trace/0695/plan-storytools-next.md Spec 10). The mask is
        /// kept to bits 0x3F, saved on the claim (<see cref="ClaimModel.AdventureFlags"/>) and sent to every 0.695 client
        /// on the landscape as ClaimInfoUpdate kind 0x17 (FUN_142da2840 trailing u64 +0x288 → claim entry +0x380); the
        /// claim record carries it as well (FUN_142da1a50 +0x3e0), so it survives a relog.
        /// <para>
        /// Enforcement: bits 1, 2, 8, 0x10, 0x20 are applied by the client itself once its claim entry has the mask
        /// (grapple FUN_142e93540 "Grapple.AdventureBlocked"; boot abilities FUN_14370f590; cameras FUN_142dd5540,
        /// FUN_143607950, FUN_1435e4530) while the site is in Play Mode (entry +0x378 == 2).
        /// </para>
        /// <para>
        /// Bit 4 (Block Voxel Destruction) is a server rule (the 0.695 client has no check of its own): the server refuses
        /// voxel destruction (dynamite) on a Play Mode site with the bit set and answers with Abilities EffectEnd result 9
        /// (FUN_142e18c70 → "ClaimDestruction.Fail.NotAllowed"); Linking Areas can override it locally (row 102). Built
        /// 2026-10-16 in <see cref="VoxelDestruction"/> (TASKS 2.1 / 2.6 / C.6).
        /// </para>
        /// </summary>
        public static void SetAdventureFlags(Player player, ulong claimId, ulong mask)
        {
            Player session = player;
            if (claimId == 0 || claimId == ulong.MaxValue)
                claimId = ClaimAt(session.ZoneId, session.Position) ?? 0;
            ClaimModel claim;
            lock (sync)
                claim = claimId == 0 ? null : claims.FirstOrDefault(c => c.Id == claimId);
            if (claim == null || claim.OwnerGuid != session.PlayerGuid)
            {
                // The client does not change its own entry before kind 0x17 arrives, so a refusal needs no correction.
                log.Info($"{session.CharacterName} may not set the Play Mode Rules of site {claimId} (not the owner).");
                return;
            }
            ulong flags = mask & AdventureFlagMask;
            if (claim.AdventureFlags != flags)
            {
                claim.AdventureFlags = flags;
                ulong id = claim.Id;
                Db.World.SaveFields(new ClaimModel { Id = id },
                    model => model.AdventureFlags = flags, nameof(ClaimModel.AdventureFlags));
            }
            // Kind 0x17 (0.695 dispatcher only); players mid re-zone get it in the claim record instead.
            ZonePacket update = ZonePacket.Of(InfoUpdate(claim, InfoAdventureFlags));
            foreach (Player viewer in PlayerManager.InZone(claim.ZoneId))
                if (viewer.RezoneTarget == null)
                    viewer.Send(update);
            log.Info($"{session.CharacterName} set site {claim.Id} adventure flags 0x{flags:X}.");
        }

        /// <summary>
        /// Puts a site in or out of Play Mode (the owner's F5, or an Adventure round starting / ending): everyone on the
        /// landscape gets ClaimInfoUpdate 0x13, and the story tools start or stop. <paramref name="restart"/> restarts a
        /// site that is already playing (a fresh story for a new round).
        /// </summary>
        public static void ApplyMode(ClaimModel claim, bool play, bool restart = false)
        {
            bool was = IsPlaying(claim.Id);
            lock (sync)
            {
                if (play)
                    playing.Add(claim.Id);
                else
                    playing.Remove(claim.Id);
            }
            ZonePacket update = ZonePacket.Of(InfoUpdate(claim, InfoMode));
            foreach (Player viewer in PlayerManager.InZone(claim.ZoneId))
                if (viewer.RezoneTarget == null)
                    viewer.Send(update);
            if (was != play || (play && restart))
                StoryTools.PlayModeChanged(claim, play);
            // Story tools hide in Play Mode and come back in Edit Mode (server-side, the client has no rule: L20). After
            // the story stopped, so a counter coming back shows its Edit value (StoryTools.SendStateTo).
            if (was != play)
                Props.PlayModeVisibilityChanged(claim, play);
        }

        public static bool IsPlaying(ulong claimId)
        {
            lock (sync)
                return playing.Contains(claimId);
        }
    }
}
