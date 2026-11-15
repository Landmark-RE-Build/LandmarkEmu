// InstancedGameHandler.cs: the InstancedGame 0x10D handlers, one per client message (rewrite Phase 4 lane L6, the
// per-family recipe in docs/packets/recipe.md; until then one forwarder to InstancedGames.Handle, rewrite step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// InstancedGameBase 0x10D (u32 sub): the site games' requests (<see cref="InstancedGames"/>). The family class: the
    /// subs without a model (the server's own subs a client might send, unknown subs) go to <see cref="Other"/>, which
    /// logs them as the old handler did; a packet without a whole sub is dropped by the dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.InstancedGame)]
    public static class InstancedGameHandler
    {
        [ZoneMessageHandler]
        public static void PropRecipeRequest(WorldSession session, InstancedGamePropRecipeRequest request)
            => InstancedGames.PropRecipeRequest(session.Player, request.Game);

        [ZoneMessageHandler]
        public static void Request(WorldSession session, InstancedGameRequest request)
            => InstancedGames.Request(session.Player, request.Type, request.Value, request.Game);

        [ZoneMessageHandler]
        public static void PropRequest(WorldSession session, InstancedGamePropRequest request)
            => InstancedGames.PropRequest(session.Player, request.Game, request.RuleIndex, request.Role, request.Team, request.ScriptProp);

        [ZoneMessageHandler]
        public static void PropRemove(WorldSession session, InstancedGamePropRemove request)
            => InstancedGames.PropRemove(session.Player, request.Prop, request.Game, request.RuleIndex, request.Role);

        [ZoneMessageHandler]
        public static void GetConfiguration(WorldSession session, InstancedGameGetConfigurationRequest request)
            => InstancedGames.GetConfiguration(session.Player, request.Game);

        [ZoneMessageHandler]
        public static void SetConfiguration(WorldSession session, InstancedGameSetConfigurationRequest request)
            => InstancedGames.SetConfiguration(session.Player, request);

        [ZoneMessageHandler]
        public static void Start(WorldSession session, InstancedGameStartRequest request)
            => InstancedGames.Enable(session.Player, request.Game, true);

        [ZoneMessageHandler]
        public static void End(WorldSession session, InstancedGameEndRequest request)
            => InstancedGames.Enable(session.Player, request.Game, false);

        [ZoneMessageHandler]
        public static void ObserverRegistration(WorldSession session, InstancedGameObserverRegistrationRequest request)
            => InstancedGames.ObserverRegistration(session.Player, request);

        [ZoneMessageHandler]
        public static void AddOrRemoveRule(WorldSession session, InstancedGameAddOrRemoveRuleRequest request)
            => InstancedGames.AddOrRemoveRule(session.Player, request);

        [ZoneMessageHandler]
        public static void Matchmaking(WorldSession session, InstancedGameMatchmakingRequest request)
            => InstancedGames.Matchmaking(session.Player, request);

        /// <summary>Every other sub: logged, not answered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => InstancedGames.Unhandled(session.Player, $"{message.Sub}: {BitConverter.ToString(message.Body.ToArray())}");
    }
}
