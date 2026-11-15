namespace LandmarkEmulator.WorldServer
{
    internal class WorldServer
    {
        #if DEBUG
        private const string Title = "LandmarkEmulator: Zone Server (DEBUG)";
        #else
        private const string Title = "LandmarkEmulator: Zone Server (RELEASE)";
        #endif

        private static readonly NLog.ILogger log = LogManager.GetCurrentClassLogger();

        public const string EncryptionKey = "F70IaxuU8C/w7FPXY1ibXw==";

        public static double StartTime = 0;

        static void Main(string[] args)
        {
            // One-shot tool mode (Docker's "icons" service, docs/showcase.md "Icons"): export the item icons, then exit.
            if (args.Length > 0 && args[0] == Game.Operations.IconExport.Argument)
                Environment.Exit(Game.Operations.IconExport.Run(args[1..]));

            StartTime = (GameClock.Now.Ticks - DateTime.UnixEpoch.Ticks) / 1000;
            Directory.SetCurrentDirectory(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location));
            // WorldServer.json, the environment (.env through docker compose), the command line, and last the values saved on
            // the admin Settings page (Game/Operations/ServerSettings: the overrides file in the world's data folder).
            ConfigurationManager<WorldServerConfiguration>.Instance.Initialise("WorldServer.json", Game.Operations.ServerSettings.StartupOverrides);
            Game.Operations.ServerSettings.Start();

            ServerHost.Run<HostedService>(Title, log);
            // Hosting has stopped and HostedService.StopAsync has saved and closed everything; worker threads that are
            // still running (not background threads) would otherwise keep the process and its window open after
            // "Service Ended!", holding the build output locked (seen with the "shutdown" dev command, 2026-10-14).
            Environment.Exit(0);
        }

        public static double GetServerTime()
        {
            double delta = GetCurrentServerTime() - StartTime;
            return GetCurrentServerTime() + delta;
        }

        public static double GetCurrentServerTime() => (GameClock.Now.Ticks - DateTime.UnixEpoch.Ticks) / 1000;
    }
}
