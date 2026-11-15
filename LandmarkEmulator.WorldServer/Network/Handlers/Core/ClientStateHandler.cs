// ClientStateHandler.cs: reports from the client about itself (its log, keep-alive, metrics, locale, initialisation
// details); split out of MiscHandler unchanged (rewrite step H3a, docs/refactor-plan.md "Handlers"). The preference
// document's handler moved to Characters/PreferencePacketHandler.cs (its family's lane) in the pre-Phase-4 fixups. The
// log, metrics, locale and initialisation details are on their new-form models since Phase 4 lane L12
// (docs/packets/recipe.md); the keep-alive since rewrite step W3.8.

using Newtonsoft.Json;

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Reports from the client about itself that need no answer: its log, the keep-alive, metrics, the locale and the
    /// initialisation details.
    /// </summary>
    public static class ClientStateHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// ClientLog: a line from the client's own log, written to ours at debug level (the two fields only, as the
        /// legacy model serialised them; the new-form model's Source and Truncated stay out of the line).
        /// </summary>
        [ZoneMessageHandler]
        public static void HandleClientLog(WorldSession session, ClientLog clientLog)
            => log.Debug(JsonConvert.SerializeObject(new { clientLog.File, clientLog.Message }, Formatting.Indented));

        /// <summary>The client's periodic keep-alive {u32 game time}. Receiving it is the point (the session's
        /// timeout clock resets on any packet); no reply, to save bandwidth.</summary>
        [ZoneMessageHandler]
        public static void HandleKeepAlive(WorldSession session, KeepAlive keepAlive)
            => session.NoteClientClock(keepAlive.GameTime);

        /// <summary>Reports from the client that need no answer (metrics, locale, PC details, loading state...).</summary>
        [ZoneMessageHandler]
        public static void HandleClientMetrics(WorldSession session, ClientMetrics message) { }

        /// <summary>SetLocale (0x5B, World channel): kept by the world-channel back end.</summary>
        [ZoneMessageHandler]
        public static void HandleSetLocale(WorldSession session, SetLocale message)
            => Game.WorldChannel.WorldChannelServices.WorldChannel.SetLocale(session.Player, message);

        [ZoneMessageHandler]
        public static void HandleClientInitializationDetails(WorldSession session, ClientInitializationDetails message) { }
    }
}
