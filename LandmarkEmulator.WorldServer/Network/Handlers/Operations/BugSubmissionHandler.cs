// BugSubmissionHandler.cs: the BugSubmission 0x55 handlers, one per client message (rewrite Phase 4 lane L2, the
// per-family recipe in docs/packets/recipe.md; a one-line forwarder since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// BugSubmissionBase 0x55 (u16 sub): the bug report window (<see cref="Reports"/>). The family class: a sub without a
    /// model goes to <see cref="Other"/>, which logs it as the old report code did (nothing is kept or answered).
    /// </summary>
    [ZoneFamily(ZoneBase.BugSubmission)]
    public static class BugSubmissionHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>AddBug (sub 1): the report is saved for the server's operators.</summary>
        [ZoneMessageHandler]
        public static void AddBug(WorldSession session, BugSubmissionAddBug report)
            => Reports.Bug(session.Player, report);

        /// <summary>Every other sub: logged, nothing kept.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => log.Info($"{session.Player.CharacterName}: report base sub {message.Sub}: {message.Body.Length} byte(s).");
    }
}
