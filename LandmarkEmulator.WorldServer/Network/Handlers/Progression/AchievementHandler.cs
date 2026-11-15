// AchievementHandler.cs: the AchievementBase 0x92 handlers (rewrite Phase 4 lane L4, the per-family recipe in
// docs/packets/recipe.md; a one-line forwarder since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// AchievementBase 0x92 (u8 sub): the goal tracker (<see cref="Achievements"/>). The family class: the client's other
    /// subs go to <see cref="Other"/>, which logs them as the old handler did (nothing is answered).
    /// </summary>
    [ZoneFamily(ZoneBase.Achievement)]
    public static class AchievementHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>A request the server does not act on: the debug line the old handler wrote.</summary>
        private static void Unhandled(WorldSession session, uint sub, ReadOnlyMemory<byte> body)
            => log.Debug($"{session.Player.CharacterName}: unhandled achievement sub {sub}: {BitConverter.ToString(body.ToArray())}");

        /// <summary>
        /// TrackerUpdate (sub 0x0C): goals tracked or no longer tracked. A body shorter than its fixed part is logged; one
        /// whose id count it cannot hold is ignored, as before.
        /// </summary>
        [ZoneMessageHandler]
        public static void TrackerUpdate(WorldSession session, AchievementTrackerUpdate request)
        {
            if (request.Truncated)
                Unhandled(session, AchievementSub.TrackerUpdate, request.Source);
            else if (!request.ListTruncated)
                Achievements.TrackerUpdate(session.Player, request.Achievements, request.Removed);
        }

        /// <summary>Every other sub: logged, not answered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message) => Unhandled(session, message.Sub, message.Body);
    }
}
