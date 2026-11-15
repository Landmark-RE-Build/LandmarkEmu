using LandmarkEmulator.WebAPI;
using Microsoft.Extensions.DependencyInjection;
using System.IO;

namespace LandmarkEmulator.AuthServer
{
    public static class AuthServer
    {
        #if DEBUG
        private const string Title = "LandmarkEmulator: Auth Server (DEBUG)";
        #else
        private const string Title = "LandmarkEmulator: Auth Server (RELEASE)";
        #endif

        private static readonly NLog.ILogger log = LogManager.GetCurrentClassLogger();

        public const string EncryptionKey = "F70IaxuU8C/w7FPXY1ibXw==";

        static void Main(string[] args)
        {
            Directory.SetCurrentDirectory(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location));
            ConfigurationManager<AuthServerConfiguration>.Instance.Initialise("AuthServer.json");

            ServerHost.Run<HostedService>(Title, log, sc =>
            {
                // The launcher is told the login port in /info; by default it is this server's own.
                var config = ConfigurationManager<AuthServerConfiguration>.Instance.Config;
                if (config.WebApi != null && config.WebApi.LoginPort == 0)
                    config.WebApi.LoginPort = config.Network.Port;
                sc.AddHostedService(service => 
                    new AuthWebAPI(
                        ConfigurationManager<AuthServerConfiguration>.Instance.Config.WebApi, 
                        ConfigurationManager<AuthServerConfiguration>.Instance.Config.Database)
                    );
            });
        }
    }
}
