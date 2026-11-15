// HeroicMovementHandler.cs: the HeroicMovement 0x105 handlers. One-line forwarders to the game system, which handles
// the messages (rewrite step H2, docs/refactor-plan.md "Handlers"; until H2 the system method carried the handler
// attribute itself). Subs 1 to 5 on their models since rewrite Phase 4 lane L9 (docs/packets/recipe.md); the legacy
// HeroicMovementRequest retired in Phase 4 core step 3 (the family class and its fallback took the rest).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// HeroicMovement 0x105 (u8 sub, u64 entity): the grappling hook, heroic movement and swimming updates
    /// (<see cref="HeroicMovement"/>). The family class: the subs without a model (TypeNone 0, unknown subs) go to
    /// <see cref="Other"/>, which counts them as unanswered as the legacy path did (and drops a body too short for its
    /// entity with a warning); a packet shorter than its sub is dropped by the dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.HeroicMovement)]
    public static class HeroicMovementHandler
    {
        /// <summary>Every sub without a model (TypeNone 0, unknown subs): <see cref="HeroicMovement.Unhandled"/>.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => HeroicMovement.Unhandled(session.Player, message);

        [ZoneMessageHandler]
        public static void FireGrapplingHook(WorldSession session, HeroicMovementFireGrapplingHook hook)
            => HeroicMovement.GrappleFired(session.Player, hook);

        [ZoneMessageHandler]
        public static void SetHeroicMovement(WorldSession session, HeroicMovementSetHeroicMovement heroic)
            => HeroicMovement.SetHeroic(session.Player, heroic);

        [ZoneMessageHandler]
        public static void SwimmingUpdate(WorldSession session, HeroicMovementSwimmingUpdate swim)
            => HeroicMovement.SwimmingUpdated(session.Player, swim);

        [ZoneMessageHandler]
        public static void TerminateGrappleHookEffects(WorldSession session, HeroicMovementTerminateGrappleHookEffects end)
            => HeroicMovement.GrappleTerminated(session.Player, end);

        [ZoneMessageHandler]
        public static void PullArrived(WorldSession session, HeroicMovementHeroicMovement pull)
            => HeroicMovement.PullArrived(session.Player, pull);
    }
}
