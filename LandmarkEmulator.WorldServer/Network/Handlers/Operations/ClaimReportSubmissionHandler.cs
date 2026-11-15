// ClaimReportSubmissionHandler.cs: the ClaimReportSubmission 0x56 handlers, one per client message (rewrite Phase 4 lane
// L2, the per-family recipe in docs/packets/recipe.md; a one-line forwarder since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// ClaimReportSubmissionBase 0x56 (u16 sub): reporting a build site (<see cref="Reports"/>). The family class: a sub
    /// without a model goes to <see cref="Other"/>, which logs it as the old report code did (nothing is kept or answered).
    /// </summary>
    [ZoneFamily(ZoneBase.ClaimReportSubmission)]
    public static class ClaimReportSubmissionHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>AddReport (sub 1): the report is saved for the server's operators.</summary>
        [ZoneMessageHandler]
        public static void AddReport(WorldSession session, ClaimReportSubmissionAddReport report)
            => Reports.SiteReport(session.Player, report);

        /// <summary>Every other sub: logged, nothing kept.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => log.Info($"{session.Player.CharacterName}: report base sub {message.Sub}: {message.Body.Length} byte(s).");
    }
}
