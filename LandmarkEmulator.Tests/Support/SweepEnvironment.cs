namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// The process-wide stand-ins the sub-sweep golden (Handlers/SubSweepGoldenTests.cs) pins for every case, because
    /// <see cref="FakeWorld.Reset"/> does not reset them and other tests leave them set.
    ///
    /// <para>Why: FakeWorld's reset puts the game's run-time state back, but by design not the tables, caches and
    /// start-up connections (docs/refactor-plan.md, step 1a-det). Some tests install such a stand-in and keep it (the
    /// environment server, connected once like at start-up; the equipment slot table) or restore it only in some cases
    /// (the story-tool "loaded" flag). The sweep's output then depended on which tests had run before it: the reverse
    /// test order changed GameScripting, VoxelConstruction, TerrainCell, Inventory and Command rows. So the sweep
    /// decides these itself, before every case, and puts back what was there after the family (<see cref="Pinned"/>).</para>
    ///
    /// <para>The values: what a world without a database and without game tables would hold, made usable where that is
    /// a plain in-memory value (no files, no threads):
    /// <list type="bullet">
    ///   <item>story-tool links: loaded, none (a database without links; otherwise every GameScripting packet only
    ///     records the missing database);</item>
    ///   <item>prop settings: none defined;</item>
    ///   <item>the equipment slot to equipped-container slot table: FakeWorld's default slots (main hand 2 → 2, feet
    ///     4 → 7, grappling hook 5 → 8, chest 8 → 3), the game table tests do not load;</item>
    ///   <item>the environment server: none, as at the start of a test process (the in-process one keeps terrain state
    ///     of its own across cases, so it is not stood in for here; building and terrain-cell requests record that it
    ///     is missing).</item>
    ///   <item>the shared settings: none (<c>SharedConfiguration.Configuration</c> null), as at the start of a test
    ///     process; the in-memory settings some tests install hold paths to their own folders;</item>
    ///   <item>the terrain heights: no landscape probed yet (<c>TerrainHeights</c>' private <c>grids</c> and
    ///     <c>missing</c> tables empty). A height lookup first checks those two tables and only then reads the settings
    ///     for the game data folder, so a landscape another test probed (the player goldens' login on the same
    ///     landscape, recorded as "missing") skipped the settings read and changed what the safe-teleport rows
    ///     (ZoneSafeTeleportRequest, Command 0x51) and an InGamePurchase row recorded when the tests ran in reverse
    ///     order.</item>
    /// </list>
    /// A step that changes this list changes what the sweep records: re-record it in the same commit.</para>
    /// </summary>
    internal static class SweepEnvironment
    {
        /// <summary>Saves the current values, runs <paramref name="action"/> (cases call <see cref="Pin"/>), restores them.</summary>
        public static void Pinned(Action action)
        {
            bool loaded = StoryTools.LoadedForTests;
            Dictionary<uint, PropSettings.Definition> propSettings = PropSettings.DefinitionsForTests;
            Dictionary<uint, uint> equipSlots = Inventory.EquipSlotToContainerSlotForTests;
            IEnvironmentServer environment = EnvironmentServer.Instance;
            IConfiguration settings = SharedConfiguration.ConfigurationForTests;
            // The terrain height tables are read-only fields: StaticState clears them now and refills them after.
            Action restoreGrids, restoreMissing;
            lock (TerrainHeights.SyncForTests)
            {
                restoreGrids = StaticState.EmptyTable(TerrainHeights.GridsForTests);
                restoreMissing = StaticState.EmptyCollection(TerrainHeights.MissingForTests);
            }
            try
            {
                action();
            }
            finally
            {
                StoryTools.LoadedForTests = loaded;
                PropSettings.DefinitionsForTests = propSettings;
                Inventory.EquipSlotToContainerSlotForTests = equipSlots;
                EnvironmentServer.InstanceForTests = environment;
                SharedConfiguration.ConfigurationForTests = settings;
                lock (TerrainHeights.SyncForTests)
                {
                    restoreGrids();
                    restoreMissing();
                }
            }
        }

        /// <summary>Sets the stand-ins (fresh objects every time, so one case cannot change the next one's).</summary>
        public static void Pin()
        {
            StoryTools.LoadedForTests = true;
            PropSettings.DefinitionsForTests = new Dictionary<uint, PropSettings.Definition>();
            Inventory.EquipSlotToContainerSlotForTests = new Dictionary<uint, uint> { [2] = 2, [4] = 7, [5] = 8, [8] = 3 };
            // EnvironmentServer.Instance and SharedConfiguration.Configuration have private setters (set once at
            // start-up; Connect also subscribes the zone to the server's pushes): their seams set them without that.
            EnvironmentServer.InstanceForTests = null;
            SharedConfiguration.ConfigurationForTests = null;
            // Under the lock TerrainHeights takes around its two tables (the world tick's idle trim uses them too).
            lock (TerrainHeights.SyncForTests)
            {
                TerrainHeights.GridsForTests.Clear();
                TerrainHeights.MissingForTests.Clear();
            }
        }
    }
}
