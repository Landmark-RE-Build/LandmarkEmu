namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Collects what one logger logs at Error level (or above) on the current thread while an action runs, for
    /// <see cref="FakeWorld.Feed(WorldSession, byte[], Channel)"/>. The server's receive path catches handler exceptions
    /// and only logs them (so one bad packet cannot stop a tick); a test feeding a packet must see them anyway, or it
    /// could pass although its handler threw. Only the dispatcher's logger is watched: errors that game code catches
    /// and logs itself (a FakeWorld session's database saves fail by design, game tables are not loaded in tests) are
    /// the test environment, not a failure of the packet, and a direct handler call never saw them either.
    ///
    /// <para>How: an NLog target with a rule for every logger at Error..Fatal, added once to whatever logging
    /// configuration is active (the test runner installs an empty one unless <c>-log</c> is given) and re-added if a
    /// test replaces the configuration. NLog calls a plain target on the logging thread, and only events logged on the
    /// thread inside <see cref="During"/> are kept, so errors from background work (e.g. the quiet database-save
    /// failures of <see cref="FakeWorld"/> sessions) never leak into a feed.</para>
    /// </summary>
    internal sealed class FeedErrorWatch : NLog.Targets.Target
    {
        private const string TargetName = "fakeworld-feed-errors";
        private static readonly FeedErrorWatch Instance = new() { Name = TargetName };
        private static readonly object Sync = new();

        /// <summary>The list of the <see cref="During"/> call running on this thread; null outside one.</summary>
        [ThreadStatic] private static List<string> current;

        /// <summary>The logger name <see cref="During"/> keeps events of, on the thread inside it.</summary>
        [ThreadStatic] private static string watched;

        /// <summary>Runs <paramref name="action"/> and returns the Error-level events <paramref name="logger"/> logged on
        /// this thread meanwhile.</summary>
        public static List<string> During(string logger, Action action)
        {
            EnsureRegistered();
            var errors = new List<string>();
            (List<string> outerList, string outerLogger) = (current, watched);
            (current, watched) = (errors, logger);
            try
            {
                action();
            }
            finally
            {
                (current, watched) = (outerList, outerLogger);
            }
            return errors;
        }

        protected override void Write(NLog.LogEventInfo logEvent)
        {
            if (current == null || logEvent.Level < NLog.LogLevel.Error || logEvent.LoggerName != watched)
                return;
            string exception = logEvent.Exception == null ? "" : $" [{logEvent.Exception.GetType().Name}: {logEvent.Exception.Message}]";
            current.Add($"{logEvent.LoggerName}: {logEvent.FormattedMessage}{exception}");
        }

        private static void EnsureRegistered()
        {
            lock (Sync)
            {
                NLog.Config.LoggingConfiguration config = NLog.LogManager.Configuration;
                if (config != null && config.FindTargetByName(TargetName) != null)
                    return;
                if (config == null)
                {
                    config = new NLog.Config.LoggingConfiguration();
                    config.AddRule(NLog.LogLevel.Error, NLog.LogLevel.Fatal, Instance, "*");
                    NLog.LogManager.Configuration = config;
                    return;
                }
                config.AddRule(NLog.LogLevel.Error, NLog.LogLevel.Fatal, Instance, "*");
                NLog.LogManager.ReconfigExistingLoggers();
            }
        }
    }
}
