// TargetHandler.cs: the Target 0xB5 handlers; split out of InteractionHandler unchanged (rewrite step H3a), its body then
// moved into Game/Combat/Targeting.cs (H3b; docs/refactor-plan.md "Handlers"); RequestRemoveTarget on its model since
// rewrite Phase 4 lane L9 (docs/packets/recipe.md). The legacy TargetRequest is retired since Phase 5 wave D3: this is
// the family class, and its fallback logs the subs without a model, as the legacy switch's default case did.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// TargetBase 0xB5 (u16 sub): the client's target slots. The family class: RequestSetTarget 2 is lane L10's model and
    /// handler (Characters/TargetRequestSetTargetHandler.cs), RequestRemoveTarget 3 is <see cref="RequestRemoveTarget"/>;
    /// every other sub (RequestRemoveAllTargets 4, the rest) goes to <see cref="Other"/>; a packet too short for the sub
    /// is dropped by the dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.Target)]
    public static class TargetHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// RequestRemoveTarget (sub 3): <see cref="Game.Combat.Targeting.RemoveTarget"/>; a body too short for the slot is
        /// only logged, as before.
        /// </summary>
        [ZoneMessageHandler]
        public static void RequestRemoveTarget(WorldSession session, TargetRequestRemoveTarget request)
        {
            if (request.Truncated)
                log.Debug($"Target request {TargetSub.RequestRemoveTarget} from {session.Player.CharacterName}: {BitConverter.ToString(request.Source.ToArray())}");
            else
                Game.Combat.Targeting.RemoveTarget(session.Player, request.Slot);
        }

        /// <summary>
        /// Every other sub (RequestRemoveAllTargets 4 and the rest): not acted on, only logged (debug) with the sub and
        /// the body after it, the line the legacy switch's default case (Game/Combat/Targeting.cs) wrote.
        /// </summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => log.Debug($"Target request {message.Sub} from {session.Player.CharacterName}: {BitConverter.ToString(message.Body.ToArray())}");
    }
}
