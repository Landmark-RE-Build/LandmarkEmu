// AbilityHandler.cs: the Ability 0x27 requests (casts, caster info, effects, charged casts, the client targeters);
// split out of MiscHandler unchanged (rewrite step H3a), the caster info with its captured reply bodies then moved
// into Game/Combat/CasterInfo.cs (H3b; docs/refactor-plan.md "Handlers"); the requests are new-form models bound by their type
// (rewrite Phase 4 lane L9, the per-family recipe in docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Ability 0x27 requests (u16 sub; each handler is bound by its model's type): casts and their caster info, effects,
    /// charged casts and the client targeters. The family has no [ZoneFamily] class: a sub without a client-to-server
    /// model still goes to the legacy path, as before.
    /// </summary>
    public static class AbilityHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>AbilityLanding 0x27/0x1D (see <see cref="AbilityLanding"/>): logged only (L7).</summary>
        [ZoneMessageHandler]
        public static void HandleAbilityLanding(WorldSession session, AbilityLanding landing)
            => log.Trace($"{session.Player.CharacterName} ability landing: 0x{landing.First:X} 0x{landing.Second:X}");

        /// <summary>The character controller's contact report (see <see cref="AbilityCollisionReport"/>); logged only.</summary>
        [ZoneMessageHandler]
        public static void HandleCollisionReport(WorldSession session, AbilityCollisionReport report)
            => log.Trace($"{session.Player.CharacterName} collision report: {string.Join(", ", report.Entities.Select(e => $"0x{e:X}"))}");

        /// <summary>Effect list request on every zone load: the player's active buffs are shown again.</summary>
        [ZoneMessageHandler]
        public static void HandleEffectUpdates(WorldSession session, AbilityEffectUpdatesRequest request)
            => Game.Combat.Buffs.Resend(session.Player);

        /// <summary>The buff bar's cancel button (see <see cref="Game.Combat.Buffs.Cancel"/>).</summary>
        [ZoneMessageHandler]
        public static void HandleCancelEffect(WorldSession session, AbilityRequestCancelEffect request)
            => Game.Combat.Buffs.Cancel(session.Player, request.EffectId);

        /// <summary>Reticle ability aim data, already taken from the cast.</summary>
        [ZoneMessageHandler]
        public static void HandleDelayedTargetInfo(WorldSession session, AbilityDelayedTargetInfo info)
        {
        }

        /// <summary>CasterInfoRequest (Ability 0x27 sub 2 {u32 ability}): see <see cref="Game.Combat.CasterInfo.Answer"/>.</summary>
        [ZoneMessageHandler]
        public static void AbilityCasterInfoRequest(WorldSession session, AbilityCasterInfoRequest abilityRequest)
            => Game.Combat.CasterInfo.Answer(session.Player, abilityRequest);

        [ZoneMessageHandler]
        public static void HandleFinishChargedCast(WorldSession session, AbilityFinishChargedCast finish)
        {
            log.Debug($"FinishChargedCast from {session.Player.CharacterName}: {BitConverter.ToString(finish.Body)}");
            if (!Game.Combat.MovementEffects.Finish(session.Player, finish))
                Game.Combat.WeaponCombat.FinishCharge(session.Player, finish);
        }

        [ZoneMessageHandler]
        public static void HandleCancelCast(WorldSession session, AbilityCancelCast cancel)
        {
            log.Debug($"CancelCast from {session.Player.CharacterName}: {BitConverter.ToString(cancel.Body)}");
            // A channel's key let go (sprint, Immediate Delivery, Endless Breeze: MovementEffects.Release; a weapon's held
            // channel or blocking stance: WeaponCombat.ReleaseChannel), else a charge given up (a leap, then a weapon's
            // charged attack). The packet names no cast (one bool, FUN_142e0f5a0).
            if (!Game.Combat.MovementEffects.Release(session.Player, cancel.Interrupted) && !Game.Combat.MovementEffects.Finish(session.Player, null)
                && !Game.Combat.WeaponCombat.ReleaseChannel(session.Player))
                Game.Combat.WeaponCombat.CancelCharge(session.Player);
        }

        /// <summary>
        /// ClientTargeterFindTarget 0x27/0x24: a melee swing's client Sweep hit a character (L170); struck when the server's
        /// cone agrees (Game.Combat.WeaponCombat.Targeters). Nothing is sent back: the client waits for no answer [P].
        /// </summary>
        [ZoneMessageHandler]
        public static void HandleClientTargeterFindTarget(WorldSession session, AbilityClientTargeterFindTarget findTarget)
            => Game.Combat.WeaponCombat.SweepFoundTarget(session.Player, findTarget);

        /// <summary>ClientTargeterEnd 0x27/0x23: a client targeter finished; closes its swing (accepted, no answer) [P].</summary>
        [ZoneMessageHandler]
        public static void HandleClientTargeterEnd(WorldSession session, AbilityClientTargeterEnd end)
            => Game.Combat.WeaponCombat.SweepEnded(session.Player, end);

        /// <summary>
        /// AbilityCastAttempt (Abilities sub 1): a tool swing, a consumable use, a travel cast or a weapon attack. Every cast
        /// must be answered (see <see cref="Game.Combat.Abilities.HandleCast"/>).
        /// </summary>
        [ZoneMessageHandler]
        public static void AbilityCastAttempt(WorldSession session, AbilityCastAttempt attempt)
            => Game.Combat.Abilities.HandleCast(session.Player, attempt);

        /// <summary>
        /// AbilityDefaultInfoRequest: answered with an empty list (<see cref="AbilityDefaultInfoReply"/>).
        /// </summary>
        [ZoneMessageHandler]
        public static void AbilityDefaultInfoRequest(WorldSession session, AbilityDefaultInfoRequest abilityDefaultRequest)
            => session.Send(new AbilityDefaultInfoReply());
    }
}
