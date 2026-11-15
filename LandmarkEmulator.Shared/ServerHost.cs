using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Systemd;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;

namespace LandmarkEmulator.Shared
{
    /// <summary>The host every server process runs in: a console window, a Windows service or a systemd unit.</summary>
    public static class ServerHost
    {
        /// <summary>
        /// Runs <typeparamref name="TService"/> (plus anything <paramref name="services"/> adds) until the host stops. Host
        /// logging goes to NLog (the servers' own logging uses NLog directly); the console window is titled
        /// <paramref name="title"/> unless running as a service; a start-up failure is logged; NLog is flushed at the end.
        /// </summary>
        public static void Run<TService>(string title, NLog.ILogger log, Action<IServiceCollection> services = null)
            where TService : class, IHostedService
        {
            IHostBuilder builder = new HostBuilder()
                .ConfigureLogging(lb => lb.ClearProviders().SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Trace).AddNLog())
                .ConfigureServices(sc =>
                {
                    sc.AddHostedService<TService>();
                    services?.Invoke(sc);
                })
                .UseWindowsService()
                .UseSystemd();

            if (!WindowsServiceHelpers.IsWindowsService() && !SystemdHelpers.IsSystemdService())
                Console.Title = title;

            try
            {
                builder.Build().Run();
            }
            catch (Exception e)
            {
                log.Fatal(e);
            }
            NLog.LogManager.Shutdown();
        }
    }
}
