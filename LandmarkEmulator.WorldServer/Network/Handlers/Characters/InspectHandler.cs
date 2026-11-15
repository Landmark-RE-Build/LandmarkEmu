// InspectHandler.cs: the InspectBase 0x91 handlers (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a one-line forwarder to Game.Characters.Inspect since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// InspectBase 0x91 (u8 sub): inspecting another player (<see cref="Inspect"/>). The family class: the client's two
    /// requests have their models; any other sub is counted as unanswered in <see cref="Other"/>, as the old handler did.
    /// </summary>
    [ZoneFamily(ZoneBase.Inspect)]
    public static class InspectHandler
    {
        /// <summary>RequestInspectPlayer (sub 3): answered with StartInspect (<see cref="Inspect.Request"/>).</summary>
        [ZoneMessageHandler]
        public static void RequestInspectPlayer(WorldSession session, InspectRequestInspectPlayer request)
            => Inspect.Request(session.Player, request.Character, request.Truncated);

        /// <summary>StopInspect (sub 2): the window closed; nothing to answer.</summary>
        [ZoneMessageHandler]
        public static void StopInspect(WorldSession session, InspectStopInspect request)
        {
        }

        /// <summary>Every other sub: counted as unanswered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Inspect.Unanswered(message.Sub);
    }
}
