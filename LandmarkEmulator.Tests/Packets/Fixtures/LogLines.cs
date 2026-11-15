// LogLines.cs: collects what one game logger logs while a test runs an action, for the Fixtures lane's request goldens
// (Phase 4 lane L3): a request the server only acts on by logging (or refusing with a log line) is pinned by its lines.
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The Info-and-above lines one logger writes on the current thread while <see cref="During"/> runs (the same way as
    /// Support/FeedErrorWatch: an NLog target added once to the active configuration, with a rule for that logger only,
    /// keeping only the events of the calling thread, so background work never leaks in).
    /// </summary>
    internal sealed class LogLines : NLog.Targets.Target
    {
        private static readonly object Sync = new();
        private static readonly Dictionary<string, LogLines> Targets = new();
        [ThreadStatic] private static List<string> current;
        [ThreadStatic] private static string watched;

        /// <summary>Runs <paramref name="action"/>; returns "LEVEL message" for each line <paramref name="logger"/> logged.</summary>
        public static List<string> During(string logger, Action action)
        {
            EnsureRegistered(logger);
            var lines = new List<string>();
            (List<string> outerList, string outerLogger) = (current, watched);
            (current, watched) = (lines, logger);
            try
            {
                action();
            }
            finally
            {
                (current, watched) = (outerList, outerLogger);
            }
            return lines;
        }

        protected override void Write(NLog.LogEventInfo logEvent)
        {
            if (current != null && logEvent.LoggerName == watched)
                current.Add($"{logEvent.Level.Name.ToUpperInvariant()} {logEvent.FormattedMessage}");
        }

        private static void EnsureRegistered(string logger)
        {
            lock (Sync)
            {
                string name = "l3-log-lines-" + logger;
                NLog.Config.LoggingConfiguration config = NLog.LogManager.Configuration;
                if (config != null && config.FindTargetByName(name) != null)
                    return;
                if (!Targets.TryGetValue(logger, out LogLines target))
                    Targets[logger] = target = new LogLines { Name = name };
                if (config == null)
                {
                    config = new NLog.Config.LoggingConfiguration();
                    config.AddRule(NLog.LogLevel.Info, NLog.LogLevel.Fatal, target, logger);
                    NLog.LogManager.Configuration = config;
                    return;
                }
                config.AddRule(NLog.LogLevel.Info, NLog.LogLevel.Fatal, target, logger);
                NLog.LogManager.ReconfigExistingLoggers();
            }
        }
    }
}
