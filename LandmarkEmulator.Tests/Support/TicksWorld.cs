namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// The world tick as the server runs it, for tests (the rework's step 1b-ticks, docs/refactor-plan.md;
    /// Golden/Ticks/README.md).
    ///
    /// <para><b>Where the real tick is.</b> The server's world thread calls one function over and over
    /// (<c>ThreadManager.Instance.Initialise(lastTick => ...)</c> in LandmarkEmulator.WorldServer/HostedService.cs). It
    /// runs a fixed list of systems, each through <c>Run("name", update)</c>, which times it for the admin monitor and
    /// logs (and swallows) an exception. That function is a lambda inside <c>StartAsync</c>, so a test cannot call it;
    /// <see cref="Systems"/> is the same list, in the same order, with the same names, calling the same
    /// <c>Update</c> methods. <c>Ticks/WorldTickListTests</c> reads HostedService.cs and fails when the two lists stop
    /// matching (a system added, removed, renamed or moved), so the recordings keep following the server's order.</para>
    ///
    /// <para><b>The network step.</b> The second system, "network", is where the gateway link hands the clients'
    /// packets to their sessions and then sends every session's queue (GatewayLink.Update: its work queue, then
    /// <c>session.Flush()</c> for each session, then <see cref="MovementFanout.Flush"/>). In a test the clients' packets
    /// are fed by the scene (<see cref="FakeWorld.Feed(WorldSession, byte[], Channel)"/>, the entry the gateway calls) and
    /// the flush is <see cref="FakeWorld.Drain"/>, so the step is supplied by the caller (<see cref="Run"/>). Because the
    /// flush comes second, what the other systems queue in one tick reaches the client in the next tick's network step,
    /// exactly as on the server.</para>
    ///
    /// <para><b>Systems that do not run in tests.</b> A few systems need what a test world does not have: the login
    /// database (the heartbeat), the client's site-game tables, or the Environment Server's terrain stores, which the
    /// whole test process shares and no test resets. They are listed in <see cref="NotRun"/> with the reason and
    /// skipped; on the scenes' landscape none of them would send anything to a client (the first two would only fail,
    /// and the server's Run would log and swallow that every tick). Every other system runs, in its place.</para>
    /// </summary>
    internal static class WorldTick
    {
        /// <summary>The name of the network step in HostedService.cs.</summary>
        public const string Network = "network";

        /// <summary>
        /// Every system of the server's tick, in its order, under its HostedService.cs name, calling what HostedService
        /// calls. <c>null</c> for the network step (supplied by the caller of <see cref="Run"/>).
        /// </summary>
        public static readonly IReadOnlyList<(string Name, Action Update)> Systems = new (string, Action)[]
        {
            ("watchdog", Watchdog.Update),
            (Network, null),
            ("dev commands", () => DevCommands.Update(PlayerManager.Snapshot())),
            ("crafting", Crafting.Update),
            ("achievements", Achievements.Update),
            ("props", Props.Update),
            ("build mode", BuildModeHolster.Update),
            ("gathering", Gathering.Update),
            ("claims", Claims.Update),
            ("event island expiry", Landscapes.UpdateEventExpiry),
            ("old pioneer sites", Pioneer.UpdateOldSites),
            ("pioneer slabs", Pioneer.UpdateSlabs),
            ("health", Health.Update),
            ("buffs", Buffs.Update),
            ("pets", Pets.Update),
            ("party frames", Groups.Update),
            ("world editing", WorldEditing.Update),
            ("heroic movement", HeroicMovement.Update),
            ("creatures", Creatures.Update),
            ("world npcs", WorldNpcs.Update),
            ("site pathing", Pathing.UpdateSites),
            ("combat states", Statuses.Update),
            ("outposts", Outposts.Update),
            ("warp network", WarpNetwork.Update),
            ("landmarks of landmark", LandmarksOfLandmark.Update),
            ("loot chests", LootChests.Update),
            ("graveyards", Graveyards.Update),
            ("site games", InstancedGames.Update),
            ("grief", Grief.Update),
            ("story tools", StoryTools.Update),
            ("prop settings", PropSettings.Flush),
            ("deferred re-zones", Teleport.Update),
            ("movement effects", MovementEffects.Update),
            ("ability timers", Abilities.Update),
            ("travel queue", TravelQueue.Update),
            ("web pages", () => WorldChannelServices.Commerce.UpdateWebPages()),
            ("store", () => WorldChannelServices.Commerce.UpdateSignIns()),
            ("showcase following", ShowcaseFollow.Update),
            ("encounters", () => WorldChannelServices.WorldChannel.Update()),
            ("restart schedule", RestartSchedule.Update),
            ("shutdown", Shutdown.Update),
            ("kicks", Kicks.Update),
            ("social", SocialServices.Update),
            ("players", PlayerManager.Update),
            ("overflow expiry", OverflowExpiry.Update),
            ("heartbeat", ServerHeartbeat.Update),
            ("terrain regeneration", ZoneTerrain.Regenerate),
            ("ore veins", ZoneTerrain.UpdateVeins),
            ("terrain", () => EnvironmentServer.Instance.Flush()),
            ("terrain layers (one-time move)", () => EnvironmentServer.Instance.MigrateToLayers()),
            ("terrain LOD", () => EnvironmentServer.Instance.UpdateLodCopies()),
            ("environment server link", EnvironmentServer.Update),
            ("admin monitor", AdminMonitor.Update),
            ("admin path queries", AdminCommands.Update),
            ("membership", Membership.Update),
        };

        /// <summary>The systems a test world leaves out, and why (see the class comment).</summary>
        public static readonly IReadOnlyDictionary<string, string> NotRun = new Dictionary<string, string>
        {
            ["site games"] = "reads the client's site-game tables (IgRuleSets, IgRules ...: GameDataFiles) on its first tick, which "
                + "the tests do not ship; with no site game on the scene's landscape it would send nothing",
            ["heartbeat"] = "writes the world's heartbeat row to the login database, which tests do not have (sends nothing to clients)",
            ["terrain regeneration"] = Terrain,
            ["ore veins"] = Terrain,
            ["terrain"] = Terrain,
            ["terrain layers (one-time move)"] = Terrain,
            ["terrain LOD"] = Terrain,
        };

        /// <summary>Why the terrain systems are left out.</summary>
        private const string Terrain = "the Environment Server's terrain stores (TerrainStore, TerrainEdits, the vein layer, the LOD copies) "
            + "are shared by the whole test process and not reset between tests (docs/refactor-plan.md, step 1a-det), and these "
            + "systems write files and start background jobs: their output would depend on what other tests left";

        /// <summary>
        /// One tick: every system of <see cref="Systems"/> in order, the caller's <paramref name="network"/> step in the
        /// network slot. Unlike the server's Run, an exception is not swallowed: it fails the test (a recording of a tick
        /// in which a system silently failed would pin the failure).
        /// </summary>
        public static void Run(Action network)
        {
            foreach ((string name, Action update) in Systems)
            {
                if (name == Network)
                {
                    network();
                    continue;
                }
                if (NotRun.ContainsKey(name))
                    continue;
                try
                {
                    update();
                }
                catch (Exception e)
                {
                    throw new InvalidOperationException($"World tick system '{name}' threw: {e.GetType().Name}: {e.Message}", e);
                }
            }
        }
    }
}
