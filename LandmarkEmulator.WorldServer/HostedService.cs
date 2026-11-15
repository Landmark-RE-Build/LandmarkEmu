using LandmarkEmulator.Gateway;
using Microsoft.Extensions.Hosting;

namespace LandmarkEmulator.WorldServer
{
    public class HostedService : IHostedService
    {
        protected static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public HostedService(Microsoft.Extensions.Hosting.IHostApplicationLifetime lifetime)
        {
            // The shutdown countdown (dev command "shutdown") stops the server through the host.
            Game.Operations.Shutdown.StopServer = lifetime.StopApplication;
        }

        /// <summary>
        /// Writes this world's entry in the server list (lmemu_auth.zone_server: id, name text, public address), so a new
        /// world container shows up at character select without editing the database (docs/docker.md).
        /// </summary>
        private static void RegisterInServerList()
        {
            WorldServerConfiguration config = WorldConfig.Current;
            string host = null;
            ushort port = 0;
            string address = config.PublicAddress?.Trim();
            if (!string.IsNullOrEmpty(address))
            {
                int colon = address.LastIndexOf(':');
                if (colon > 0 && ushort.TryParse(address[(colon + 1)..], out ushort p))
                    (host, port) = (address[..colon], p);
                else
                    host = address;
            }
            Db.Auth.RegisterZoneServer(config.ZoneServerId, config.WorldNameId, host, port).Wait();
            log.Info($"World {config.ZoneServerId} registered in the server list" + (host != null ? $" at {host}:{(port != 0 ? port : config.Network.Port)}." : "."));
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            log.Info("Initialising...");

            Db.Initialise(WorldConfig.Current.Database, WorldConfig.Current.ZoneServerId);
            // Gallery listings are this world's (decision D1: player_studio_product.worldId, CharacterContext's filter).
            LandmarkEmulator.Database.Character.CharacterContext.GalleryWorld = (uint)WorldConfig.Current.ZoneServerId;
            // Ticket hardening: this world accepts only tickets the login server issued for it (or local test tickets).
            Gateway.Network.GatewaySession.TicketWorld = (uint)WorldConfig.Current.ZoneServerId;
            // Auth, then character, then this world's own database (each under its migration lock).
            DatabaseManager.Instance.Migrate(DatabaseType.Auth);
            DatabaseManager.Instance.Migrate(DatabaseType.Character);
            Db.MigrateWorld();
            RegisterInServerList();
            // Local social code, or the shared social service when SOCIAL_ADDRESS is set (Game/Social/SocialServices).
            Game.Social.SocialServices.Configure(WorldConfig.Current.SocialAddress,
                WorldConfig.Current.ZoneServerId);
            // In-process commerce, or the shared commerce service when COMMERCE_ADDRESS is set (Game/WorldChannel/WorldChannelServices).
            Game.WorldChannel.WorldChannelServices.Configure(WorldConfig.Current.CommerceAddress,
                WorldConfig.Current.ZoneServerId);

            GameTableManager.Instance.Initialise();
            // The definitions (items, goals, props, reference data) from the Definitions settings' source (the files of
            // data/definitions beside the program by default; with Source = Database this world database's definition
            // tables, seeded from or merged with the files first, with a first seed's content/loot override files taken in
            // as the owner's patches), every kind read and checked now.
            DefinitionStore.Load(WorldConfig.Current.Definitions, Db.World?.Definitions, Game.Content.ContentTables.OverrideImport);
            log.Info($"Definitions: {DefinitionStore.Description}.");
            Game.Inventory.ItemDefinitionManager.Load(Game.Content.Defs.Items, Game.Content.Defs.ItemBlocks);

            Game.Fixtures.Props.LoadDefinitions(Game.Content.Defs.PropBase);
            Game.Fixtures.Props.LoadWorld();
            Game.Fixtures.Chests.Load();
            Game.Sites.Claims.Load();
            Game.WorldChannel.WorldChannelServices.Commerce.StartWebPages();
            var worldConfig = WorldConfig.Current;
            if (string.IsNullOrWhiteSpace(worldConfig.GameDirectory) || !System.IO.Directory.Exists(worldConfig.GameDirectory))
                log.Error($"WorldServer.json GameDirectory '{worldConfig.GameDirectory}' is not a Landmark 0.695 install: biomes, caves, "
                    + "models and travel data will be missing (set GAME_DIR in .env with Docker, see README.md and docs/docker.md).");
            Game.Operations.Watchdog.Start(worldConfig.HealthFile, worldConfig.WatchdogSeconds);
            // A client silent this long (a crash, a killed process, a lost network) is disconnected and leaves the world
            // (the in-process gateway; a separate gateway applies its own copy of the setting).
            SocketHeartbeat.DefaultTimeoutSeconds = worldConfig.ClientTimeoutSeconds;
            Game.Operations.RestartSchedule.Configure(worldConfig.RestartSchedule, worldConfig.RestartTimeZone,
                worldConfig.RestartWarningSeconds, worldConfig.RestartMessage);
            TerrainMaterials.Load(worldConfig.GameDirectory, worldConfig.Continent,
                landscapeWidth: zone => Game.World.Landscapes.Get(zone)?.Extents.X);
            // The Environment Server (terrain / voxel back end: overlays, edits, heals, veins, ownership, LOD copies,
            // stamps): in this process (it sees the zone's build sites through Claims.BoxesIn), or the `envserver`
            // container when ENVSERVER_ADDRESS is set (sent the sites and Spire platforms as boxes); the zone side talks to
            // it only through IEnvironmentServer (trace/architecture/terrain-service.md).
            Game.Terrain.EnvironmentServer.Configure(worldConfig.EnvServerAddress, worldConfig.ZoneServerId, Game.Sites.Claims.BoxesIn,
                Game.Sites.Claims.AllBoxes, Game.World.Spire.PlatformBoxes, TimeSpan.FromSeconds(worldConfig.EnvServerStartupWaitSeconds));
            // The vein layer's Pioneer rules before it loads (in-process store; a separate Environment Server reads its own).
            OreVeins.PioneerSurfaceVeins = OreVeins.ParseSurfaceVeins(worldConfig.PioneerSurfaceVeins);
            OreVeins.PioneerSurfaceIron = worldConfig.PioneerSurfaceIron;
            Game.Terrain.EnvironmentServer.Instance.LoadVeins(worldConfig.GameDirectory, worldConfig.Continent);
            CavePieces.Init(worldConfig.GameDirectory);
            TerrainHeights.Load(worldConfig.Continent);
            Game.World.Caves.Load(worldConfig.GameDirectory, worldConfig.Continent);
            Game.World.WarpNetwork.Load(worldConfig.GameDirectory, worldConfig.Continent);
            Game.Fixtures.LootChests.Load(worldConfig.GameDirectory, worldConfig.Continent);
            // Vendor shops off (as live): stock left in booths goes back to the owners by mail.
            Game.Economy.Vendors.StartUp();
            Game.World.Graveyards.Load(worldConfig.GameDirectory, worldConfig.SurfaceGraveyards, worldConfig.CavernGraveyardStamps);
            Game.Progression.Achievements.Load(Game.Content.Defs.Achievements);
            Game.Construction.ModelFootprints.Load(worldConfig.GameDirectory);
            Game.World.Landscapes.Load(worldConfig.GameDirectory);
            // The other landscapes' Chaos Caverns (CavernLandscapes; audit-outposts-695.md F2), after the home continent's.
            Game.World.Caves.LoadLandscapes(worldConfig.GameDirectory, worldConfig.CavernLandscapes);
            Game.Production.Gathering.Load(System.IO.Path.Combine(System.AppContext.BaseDirectory, "gathered_nodes.txt"));
            BlockData.KeepVertexOnly = WorldConfig.Current.KeepVertexOnlyVoxels;
            TerrainLod.Enabled = WorldConfig.Current.TerrainLodCopies;
            Game.Terrain.EnvironmentServer.Instance.Load(System.IO.Path.Combine(System.AppContext.BaseDirectory, "TerrainEdits"));
            Game.Terrain.EnvironmentServer.Instance.BuildLodCopies();   // coarse copies of the edits, in the background
            VoxelTemplate.Folder = System.IO.Path.Combine(worldConfig.GameDirectory ?? "", "CommonData", "Voxel", "templates");
            Game.World.LandmarksOfLandmark.Load(System.IO.Path.Combine(System.AppContext.BaseDirectory, "TerrainEdits"));
            Game.World.Spire.AreaEnabled = worldConfig.SpireArea;
            Game.Npc.Creatures.LifeRange = worldConfig.CreatureLifeRange;
            Game.World.Spire.Load(worldConfig.GameDirectory, System.IO.Path.Combine(System.AppContext.BaseDirectory, "TerrainEdits"));
            // Tunable content tables (loot / rates) before creatures drop bags; host overrides under /data/content.
            Game.Content.ContentTables.Init();
            // World NPCs after the Spire (homes are Spire-relative offsets) and achievements / terrain heights.
            Game.Npc.WorldNpcs.Init();
            // Sites still on the old Pioneer lands 417-421 move to their replacements 464-468 (after the Spires: a new spot
            // keeps clear of the land's Spire; MoveOldPioneerSites, idempotent).
            Game.Sites.Pioneer.MoveOldSites();
            Game.World.Outposts.Load(System.IO.Path.Combine(System.AppContext.BaseDirectory, "TerrainEdits"));
            // The cavern graveyards stamped in earlier runs: their cells marked permanent again before the first heal pass
            // (the stamping itself runs in the background on a landscape's first visit).
            Game.World.Graveyards.LoadStamps(System.IO.Path.Combine(System.AppContext.BaseDirectory, "TerrainEdits"));
            // The slate slabs under new Pioneer sites (L180): which are done, and the ones a restart interrupted.
            Game.Sites.Pioneer.LoadSlabs(System.IO.Path.Combine(System.AppContext.BaseDirectory, "TerrainEdits"));
            // The placed Player Studio designs into their cells' building layer (Voxel Vision's "Templates").
            Game.Construction.TemplateInstances.PushAll();
            // The home continent's underground portal crystals onto their cavern graveyards' stamped ground (L130).
            Game.World.WarpNetwork.SettleOnGraveyards();
            // The /membership command (TASKS 3.12), registered before anyone zones in.
            Game.Progression.Membership.Initialise();
            // The zone, world and gateway slash-command lists must not share a name (OPEN-LEADS L74); after every
            // DynamicCommands.Register (Membership's /membership is the last).
            Game.Operations.DynamicCommands.CheckUniqueNames();
            // Start-up reads (templates, cave data, stamping) leave a lot of garbage: one compacting collection so the
            // idle server doesn't hold it (measured: ~1.19 GB before, ~0.93 GB after).
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(2, GCCollectionMode.Forced, true, true);

            MessageManager.Instance.Initialise();
            GatewayProvider.Instance.Initialise();
            ZoneMessageManager.Instance.Initialise();

            //AuthAssetManager.Instance.Initialise();

            // Each system runs guarded: an exception in one (a bug, or a hot reload that left a new static field null)
            // is logged — at most once a minute per system, the loop runs ~1000 times a second — instead of ending the
            // world thread and with it the server.
            var lastFailure = new Dictionary<string, DateTime>();
            // Each system's time goes to the admin monitor (/admin/monitor "Update systems", Game/Operations/AdminMonitor).
            void Run(string name, Action update)
            {
                long started = GameClock.GetTimestamp();
                try
                {
                    update();
                    Game.Operations.AdminMonitor.RecordSystem(name, GameClock.GetTimestamp() - started);
                }
                catch (Exception e)
                {
                    DateTime now = DateTime.UtcNow;
                    if (!lastFailure.TryGetValue(name, out DateTime last) || now - last > TimeSpan.FromMinutes(1))
                    {
                        lastFailure[name] = now;
                        log.Error(e, $"World update of {name} failed.");
                    }
                }
            }

            ThreadManager.Instance.Initialise(lastTick =>
            {
                long tickStarted = GameClock.GetTimestamp();
                Run("watchdog", Game.Operations.Watchdog.Update);
                Run("network", () =>
                {
                    if (GatewayLink.Enabled)
                        GatewayLink.Update();
                    else
                        NetworkManager<ClientSession>.Instance.Update(lastTick);
                });
                Run("dev commands", () => Game.Operations.DevCommands.Update(Game.Sessions.PlayerManager.Snapshot()));
                Run("crafting", Game.Production.Crafting.Update);
                Run("achievements", Game.Progression.Achievements.Update);
                Run("props", Game.Fixtures.Props.Update);
                Run("build mode", Game.Construction.BuildModeHolster.Update);   // closes a cancelled bag placement's build mode once due
                Run("gathering", Game.Production.Gathering.Update);
                Run("claims", Game.Sites.Claims.Update);
                // The sites left on an event island that closed at this start (EventIslandExpireOnClose; once).
                Run("event island expiry", Game.World.Landscapes.UpdateEventExpiry);
                // The old Pioneer lands' site move, when start-up couldn't reach the Environment Server (once).
                Run("old pioneer sites", Game.Sites.Pioneer.UpdateOldSites);
                Run("pioneer slabs", Game.Sites.Pioneer.UpdateSlabs);
                Run("health", Game.Combat.Health.Update);
                Run("buffs", Game.Combat.Buffs.Update);
                Run("pets", Game.Npc.Pets.Update);
                Run("party frames", Game.Social.Groups.Update);
                Run("world editing", Game.Construction.WorldEditing.Update);
                Run("heroic movement", Game.Combat.HeroicMovement.Update);
                Run("creatures", Game.Npc.Creatures.Update);
                Run("world npcs", Game.Npc.WorldNpcs.Update);
                Run("site pathing", Game.World.Pathing.UpdateSites);
                Run("combat states", Game.Combat.Statuses.Update);
                Run("outposts", Game.World.Outposts.Update);
                Run("warp network", Game.World.WarpNetwork.Update);
                Run("landmarks of landmark", Game.World.LandmarksOfLandmark.Update);
                Run("loot chests", Game.Fixtures.LootChests.Update);
                Run("graveyards", Game.World.Graveyards.Update);
                Run("site games", Game.Games.InstancedGames.Update);
                Run("grief", Game.Combat.Grief.Update);
                Run("story tools", Game.Games.StoryTools.Update);
                Run("prop settings", Game.Fixtures.PropSettings.Flush);
                Run("deferred re-zones", Game.World.Teleport.Update);
                Run("movement effects", Game.Combat.MovementEffects.Update);
                Run("ability timers", Game.Combat.Abilities.Update);
                Run("travel queue", Game.World.TravelQueue.Update);
                Run("web pages", Game.WorldChannel.WorldChannelServices.Commerce.UpdateWebPages);
                Run("store", Game.WorldChannel.WorldChannelServices.Commerce.UpdateSignIns);
                Run("showcase following", Game.Social.ShowcaseFollow.Update);
                Run("encounters", Game.WorldChannel.WorldChannelServices.WorldChannel.Update);
                Run("restart schedule", Game.Operations.RestartSchedule.Update);
                Run("shutdown", Game.Operations.Shutdown.Update);
                Run("kicks", Game.Operations.Kicks.Update);
                Run("social", Game.Social.SocialServices.Update);
                Run("players", Game.Sessions.PlayerManager.Update);
                Run("overflow expiry", Game.Items.OverflowExpiry.Update);
                Run("heartbeat", Game.Operations.ServerHeartbeat.Update);
                Run("terrain regeneration", Game.Terrain.ZoneTerrain.Regenerate);
                Run("ore veins", Game.Terrain.ZoneTerrain.UpdateVeins);
                Run("terrain", () => Game.Terrain.EnvironmentServer.Instance.Flush());
                Run("terrain layers (one-time move)", () => Game.Terrain.EnvironmentServer.Instance.MigrateToLayers());
                Run("terrain LOD", () => Game.Terrain.EnvironmentServer.Instance.UpdateLodCopies());
                Run("environment server link", Game.Terrain.EnvironmentServer.Update);
                Run("admin monitor", Game.Operations.AdminMonitor.Update);
                Run("admin path queries", Game.Operations.AdminCommands.Update);
                Run("membership", Game.Progression.Membership.Update);
                Game.Operations.AdminMonitor.RecordTick(GameClock.GetTimestamp() - tickStarted);
            });

            // The gateway in its own process (GATEWAY_INTERNAL_ADDRESS, gateway-service.md), or in this one on the world port.
            string gateway = WorldConfig.Current.GatewayInternalAddress;
            if (string.IsNullOrWhiteSpace(gateway))
                gateway = Environment.GetEnvironmentVariable("GATEWAY_INTERNAL_ADDRESS");
            if (GatewayLink.Start(gateway, (uint)WorldConfig.Current.ZoneServerId))
            {
                // The world-channel service (channel 1) hands its packets on through the zone's own internal port.
                if (int.TryParse(Environment.GetEnvironmentVariable("ZONE_INTERNAL_PORT"), out int zonePort))
                    GatewayLink.ListenForServices(zonePort);
            }
            else
                NetworkManager<ClientSession>.Instance.Initialise(WorldConfig.Current.Network);

            //CommandManager.Instance.Initialise(new AuthCommandHandler());

            log.Info($"Service Started!");
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            log.Info($"Ending Service...");
            // The login server hears first, so nobody is sent in while the world closes (it re-reads within 3 s).
            Game.Operations.Shutdown.BeginStopping();
            Game.Operations.ServerHeartbeat.Stopped();
            // Players see the shutdown notice before the connection drops.
            Game.Operations.Shutdown.NotifyStopping();
            System.Threading.Thread.Sleep(1000);
            // Up to a minute: a client still loading (the item definitions alone take ~15 s) only reads its relogin
            // session when it is done, and must still be connected then - if the server closes first, the client sees
            // the drop while starting its relogin and quits (2026-10-14). Ends as soon as everyone has left.
            // At least 5 s even with nobody connected: a client given the world's address just before the login server
            // heard of the shutdown (it re-reads every 3 s) is still on its way.
            Game.Operations.Shutdown.SendPlayersToCharacterSelect(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(5));

            if (GatewayLink.Enabled)
                GatewayLink.Stop();
            else
                NetworkManager<ClientSession>.Instance.Shutdown();
            Game.Operations.ServerHeartbeat.Stopped();
            Game.Social.SocialServices.Stop();
            Game.WorldChannel.WorldChannelServices.Stop();
            Game.Terrain.EnvironmentServer.Stop();

            ThreadManager.Instance.Shutdown();
            // The gathering state is saved at most every 10 s: write the last changes (felled trees, free spots).
            Game.Production.Gathering.Flush();

            log.Info($"Service Ended!");
            return Task.CompletedTask;
        }
    }
}
