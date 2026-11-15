using LandmarkEmulator.AuthServer.Command;
using LandmarkEmulator.AuthServer.Zone;
using LandmarkEmulator.Shared.Command;
using Microsoft.Extensions.Hosting;
using System.Threading;

namespace LandmarkEmulator.AuthServer
{
    public class HostedService : IHostedService
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public Task StartAsync(CancellationToken cancellationToken)
        {
            log.Info("Initialising...");

            DatabaseManager.Instance.Initialise(ConfigurationManager<AuthServerConfiguration>.Instance.Config.Database);
            DatabaseManager.Instance.Migrate(DatabaseType.Auth);
            DatabaseManager.Instance.Migrate(DatabaseType.Character);

            GameTableManager.Instance.Initialise();

            MessageManager.Instance.Initialise();
            AuthMessageManager.Instance.Initialise();
            TunnelDataManager.Instance.Initialise();

            AuthAssetManager.Instance.Initialise();
            // Equipped items' looks for the character list: the item definitions of the Definitions settings' source (the
            // files of data/definitions beside the program by default) + Cosmetics outfits (ItemAppearances).
            Definitions.DefinitionStore.Open(ConfigurationManager<AuthServerConfiguration>.Instance.Config.Definitions);
            Definitions.ItemAppearances.Load(Definitions.DefinitionStore.Current<Protocol.Zone.Records.ItemDefinitionRecord>());

            ThreadManager.Instance.Initialise(lastTick =>
            {
                NetworkManager<AuthSession>.Instance.Update(lastTick);
                ZoneServerManager.Instance.Update();
                LoginQueue.Update();
            });

            ZoneServerManager.Instance.Initialise();
            NetworkManager<AuthSession>.Instance.Initialise(ConfigurationManager<AuthServerConfiguration>.Instance.Config.Network);

            CommandManager.Instance.Initialise(new AuthCommandHandler());

            // Gateways in their own process consume tickets here (gateway-service.md §3.7).
            var internalPort = ConfigurationManager<AuthServerConfiguration>.Instance.Config.Internal;
            if (internalPort is { Port: not 0 })
                LoginInternalService.Start(System.Net.IPAddress.TryParse(internalPort.Host, out var ip) ? ip : System.Net.IPAddress.Any, internalPort.Port);

            // The character list's friends lists: from the shared social service when SocialAddress is set.
            CharacterSelectFriends.Initialise(ConfigurationManager<AuthServerConfiguration>.Instance.Config);

            log.Info($"Service Started!");
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            log.Info($"Ending Service...");

            NetworkManager<AuthSession>.Instance.Shutdown();
            LoginInternalService.Stop();
            CharacterSelectFriends.Shutdown();

            ThreadManager.Instance.Shutdown();

            log.Info($"Service Ended!");
            return Task.CompletedTask;
        }
    }
}
