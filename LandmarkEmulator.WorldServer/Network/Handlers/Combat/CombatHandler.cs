// CombatHandler.cs: the Combat 0x24 handlers (rewrite Phase 4 lane L9, the per-family recipe in docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// CombatBase 0x24 from the client (u16 sub). Landmark's combat is ability-based (Game.Combat.Abilities / WeaponAttacks); these
    /// three are the engine's auto-attack packets, which the 0.695 client still sends (trace/0695/agent-l140.md §2, B2):
    /// <list type="bullet">
    /// <item>3 AutoAttackOff {} (<see cref="CombatAutoAttackOff"/>): sent in normal play when the player's current target
    /// dies and on every interaction-list auto-select; the client clears its own auto-attack state first, so nothing is
    /// answered [P].</item>
    /// <item>2 AutoAttackTarget {u64 target} (<see cref="CombatAutoAttackTarget"/>): typed /attack Name [P].</item>
    /// <item>4 SingleAttackTarget {u64 target} (<see cref="CombatSingleAttackTarget"/>): typed /hit Name [P].</item>
    /// </list>
    /// No Landmark source gives /attack or /hit a meaning [I], so all three are accepted without a reply (debug log only).
    /// The family class: the client's other subs go to <see cref="Other"/>, counted as unanswered.
    /// </summary>
    [ZoneFamily(ZoneBase.Combat)]
    public static class CombatHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>AutoAttackOff (sub 3): accepted, nothing is answered.</summary>
        [ZoneMessageHandler]
        public static void AutoAttackOff(WorldSession session, CombatAutoAttackOff off)
        {
        }

        /// <summary>AutoAttackTarget (sub 2, /attack): logged, no reply.</summary>
        [ZoneMessageHandler]
        public static void AutoAttackTarget(WorldSession session, CombatAutoAttackTarget attack)
            => NoReply(session, CombatSub.AutoAttackTarget, "attack", attack.Target);

        /// <summary>SingleAttackTarget (sub 4, /hit): logged, no reply.</summary>
        [ZoneMessageHandler]
        public static void SingleAttackTarget(WorldSession session, CombatSingleAttackTarget hit)
            => NoReply(session, CombatSub.SingleAttackTarget, "hit", hit.Target);

        /// <summary>Every other sub: counted as unanswered, with the old debug line.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            OpcodeStats.Unanswered("Combat 0x24", message.Sub);
            log.Debug($"Unhandled combat request 0x{message.Sub:X2}: {BitConverter.ToString(message.Body.ToArray())}");
        }

        private static void NoReply(WorldSession session, uint sub, string command, ulong target)
            => log.Debug($"{session.Player.CharacterName}: combat 0x{sub:X} (/{command}) on 0x{target:X}; no reply.");
    }
}
