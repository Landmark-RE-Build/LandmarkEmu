using LandmarkEmulator.Shared.Configuration;
using LandmarkEmulator.WebAPI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Systemd;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.Extensions.Logging;
using System;
using System.IO;
using System.Reflection;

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
            LandmarkEmulator.Shared.Logging.DebugCategories.ApplyFromEnvironment(log);

            IHostBuilder builder = new HostBuilder()
                .ConfigureLogging(lb =>
                {
                    // only applicable to logging done through host
                    // other logging is still done directly though NLog
                    lb.ClearProviders()
                        .SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Information)
                        .AddNLog();
                })
                .ConfigureServices(sc =>
                {
                    sc.AddHostedService<HostedService>();
                    // The launcher is told the login port in /info; by default it is this server's own.
                    var config = ConfigurationManager<AuthServerConfiguration>.Instance.Config;
                    if (config.WebApi != null && config.WebApi.LoginPort == 0)
                        config.WebApi.LoginPort = config.Network.Port;
                    sc.AddHostedService(service => 
                        new AuthWebAPI(
                            ConfigurationManager<AuthServerConfiguration>.Instance.Config.WebApi, 
                            ConfigurationManager<AuthServerConfiguration>.Instance.Config.Database)
                        );
                })
                .UseWindowsService()
                .UseSystemd();

            if (!WindowsServiceHelpers.IsWindowsService() && !SystemdHelpers.IsSystemdService())
                Console.Title = Title;

            try
            {
                IHost host = builder.Build();
                host.Run();
            }
            catch (Exception e)
            {
                log.Fatal(e);
            }
        }
    }
}
