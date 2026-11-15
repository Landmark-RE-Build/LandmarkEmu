using LandmarkEmulator.Shared;
using System.IO;
using System.Reflection;

namespace LandmarkEmulator.GatewayServer
{
    /// <summary>
    /// A world's gateway in its own process (trace/architecture/gateway-service.md, Phase B gateway step 3): the
    /// client-facing UDP port (SOE, RC4, gateway login, 0.695 header translation, flood limits) for one world; the
    /// world's zone process dials its internal port and serves the clients it attaches. One container per world
    /// (docker/gateway); with no gateway container the world runs the gateway itself, as before.
    /// </summary>
    internal class GatewayServer
    {
        #if DEBUG
        private const string Title = "LandmarkEmulator: Gateway Server (DEBUG)";
        #else
        private const string Title = "LandmarkEmulator: Gateway Server (RELEASE)";
        #endif

        private static readonly NLog.ILogger log = LogManager.GetCurrentClassLogger();

        static void Main(string[] args)
        {
            Directory.SetCurrentDirectory(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location));
            ConfigurationManager<GatewayServerConfiguration>.Instance.Initialise("GatewayServer.json");

            ServerHost.Run<HostedService>(Title, log);
        }
    }
}
