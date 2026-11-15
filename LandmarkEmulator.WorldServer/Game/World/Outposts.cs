namespace LandmarkEmulator.WorldServer.Game.World
{
    /// <summary>
    /// Outposts of the Chaos Caverns (wiki "Outposts", "Lost Chests", "Lost Crystals", "Elite Monsters", launch 2016):
    /// player-built ruins (the "Cavern Ruins" contest winners) placed by the developers in the largest caverns. Each has
    /// monsters and one Elite, one Lost Chest (more loot than a common chest, often half buried) and one Lost Crystal,
    /// which wakes (a column of light) once the Elite is dead; using it channels a few seconds (not in combat; a hit
    /// cancels it), gives loot and offers a trip to another cavern ("Eureka!").
    /// <para>
    /// Built from the client's own data (trace/0695/audit-outposts-695.md F1): the ruins are the 0.695 install's
    /// CommonData/Voxel/templates/ruin_*.otd (version 6; stamped into the cavern like the Spire's base, cells kept from
    /// regrowth). Each template holds its outpost: decor props, the Lost Crystal (prop 2654) where it sits in the build,
    /// "Spawner: Ruins: &lt;faction&gt; Patroller / Melee / Ranged / Caster / Hound / Human (100 Limit)" props (one creature
    /// each), "... BOSS (1 Limit)" props (one Elite per BOSS kind, at one of its spots; boss display), cave monster
    /// spawners (Fungus, Chomper, Slaug, Abomination...), and 1-55 "Spawner: Ruins: Chests (1 Limit)" spots (2731): the one
    /// Lost Treasure Chest (prop 2930) sits at one of them, a new one each time it comes back (30 Jun 2016, P5925 /
    /// P5926: exactly one treasure chest per outpost, at new and well hidden spots; the 0.589 copies had 0-12 spots).
    /// The
    /// older cavern_ruins_*.otd (no crystal, spawners or chest spots) were used before 2026-10-15; their stamps are
    /// reverted once (<see cref="RevertOldRuins"/>). Effects: chest glow 11279 / open 12830, crystal light 10621,
    /// discovery fanfare 11674. The trip is TeleportBase NextUndergroundOffer (0xFC sub 0x0C {u64}, client dialog
    /// Teleport.LeylineTeleportDialogTitle "Eureka!") answered by NextUndergroundReply (sub 0x0D {u64}).
    /// Every Chaos Cavern has one outpost (26 Apr 2016, P4808; the 35 ruins once each, then copies, see FillCaverns);
    /// which ruin live put in which cavern is not known.
    /// </para>
    /// <para>
    /// Every landscape with caves (audit F2, TASKS 3.14; Caves.Landscapes): the home continent's outposts are placed at
    /// start-up as before (marker outposts695d.txt, indices 0-80). Each other landscape gets its own (81 Chaos Caverns on
    /// most islands, 80-82 on a few) the same way — 35 ruins once each in live's slots, then a copy in every cavern still
    /// empty — but lazily: a landscape is stamped in the background the first time a player is there or a trip picks it
    /// (<see cref="Prepare"/>), one landscape at a time, one decoded ruin at a time (a landscape takes minutes, ~1 GB of
    /// heap while it runs and ~110 MB of terrain edits); setting OutpostPreload also queues the landscapes nobody has
    /// visited. Its marker is TerrainEdits/outposts695d_&lt;zone&gt;.txt (one line per stamped outpost, "#complete" at the
    /// end), so a restart only marks the cells permanent again and rebuilds the props, without decoding a ruin. Outpost
    /// indices (prop guids, crystal lockouts) are per landscape: <see cref="IndexBase"/> + the marker's number, never
    /// reusing the home continent's 0-127.
    /// </para>
    /// <para>
    /// Outposts changing caverns (audit F8, setting OutpostRotationHours, off by default): Outposts.Rotation.cs gives a
    /// share of a landscape's outposts another ruin in their own cavern now and then, on the same worker, keeping each
    /// outpost's index (guids, banner, lockout).
    /// </para>
    /// </summary>
    public static partial class Outposts
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>The 0.695 outpost ruins: every non-empty ruin_*.otd in the templates folder.</summary>
        private static string[] Ruins => Directory.GetFiles(VoxelTemplate.Folder, "ruin_*.otd")
            .Where(f => new FileInfo(f).Length > 0).Select(Path.GetFileNameWithoutExtension).OrderBy(n => n, StringComparer.Ordinal).ToArray();

        private const uint LostChestProp = 2930, LostCrystalProp = 2654, ChestSpotProp = 2731;
        /// <summary>Most creatures one outpost spawns (guids keep them under 256 per cavern).</summary>
        private const int MaxGarrison = 150;
        private const uint ChestGlow = 11279, ChestOpen = 12830, CrystalLight = 10621, DiscoveryFanfare = 11674,
            ChannelEffect = 11673;   // PFX_Teleport_LeylineCrystal_Cave on the channelling player
        private const ulong GuidBase = EntityGuids.Outpost;
        /// <summary>
        /// The placement marker. outposts.txt held the old cavern_ruins; outposts695.txt the first 0.695 stamps, whose
        /// cells a start-up cleanup bug stripped (2026-10-15, ruin-stamping.md §4.1): both are reverted once and the ruins
        /// stamped again, with interior air written as air. outposts695c.txt: live's slots, but stamped while
        /// VoxelTemplate.StampAt read and wrote cell voxels x-fastest (fixed 2026-10-16, 7d0c63f / 48bf3cc); its corners are
        /// never on the 40-voxel grid, so x and y were mixed inside every cell: reverted once and stamped again here.
        /// </summary>
        private const string Marker = "outposts695d.txt";
        /// <summary>Earlier markers (corners in cells): reverted once.</summary>
        private static readonly string[] OldMarkers = { "outposts.txt", "outposts695.txt", "outposts695b.txt" };
        /// <summary>Earlier markers with voxel corners (live's slots): reverted once.</summary>
        private static readonly string[] OldVoxelMarkers = { "outposts695c.txt" };
        /// <summary>Everyone this close to an opened Lost Chest gets their own loot (wiki "Chests": 50 m).</summary>
        private const float ChestShareRange = 50f;
        private static readonly TimeSpan ChestRespawn = TimeSpan.FromMinutes(20), ChannelTime = TimeSpan.FromSeconds(10),
            InCombatFor = TimeSpan.FromSeconds(6);
        private const float ViewRange = 160f, DropRange = 220f, NameRange = 60f;
        /// <summary>
        /// Each "Eureka!" offer's u64, echoed by the client's NextUndergroundReply: a fresh token per offer, and a reply is
        /// only taken for the player's own open offer (audit-outposts-695.md F9) — a reply sent without one, or twice,
        /// moves nobody.
        /// </summary>
        private static readonly Dictionary<Player, ulong> openOffers = new();

        public sealed class Outpost
        {
            public int Index;
            /// <summary>Its landscape (the home continent, or another with caves).</summary>
            public uint Zone = TerrainStore.HomeContinent;
            /// <summary>The server's cavern (index into Caves.Caverns: creature group, streaming, trips).</summary>
            public int Cavern;
            /// <summary>
            /// The placement file's cavern its ruin slot belongs to (CavernInstanceData index, the marker's first field; −1
            /// unknown): where a rotation looks for the next ruin's slot (Outposts.Rotation.cs).
            /// </summary>
            public int SlotCavern = -1;
            public string Ruin;
            public string Name;
            public Vector3 Floor;
            /// <summary>The template's corner, a global voxel (0.4 m).</summary>
            public (long X, long Y, long Z) Corner;
            public List<PlayerUpdateAddLightweightProp> Props = new();
            public PlayerUpdateAddLightweightProp Chest, Crystal;
            /// <summary>The template's spawner props (prop id, its name, local position).</summary>
            public List<(uint PropId, string Name, Vector3 At)> Spawners = new();
            /// <summary>Where the Lost Chest can be (the "Chests (1 Limit)" spots, local).</summary>
            public List<Vector3> ChestSpots = new();
            public bool ChestReady = true;
            public DateTime ChestBack;
            public bool EliteDead;
            /// <summary>When the woken crystal goes dormant again (<see cref="AwakeFor"/> after the Elite's death).</summary>
            public DateTime AwakeUntil;
        }

        private static readonly List<Outpost> outposts = new();
        private static readonly Dictionary<int, Outpost> byCavern = new();
        /// <summary>By outpost index (prop guids, lockouts, dev commands).</summary>
        private static readonly Dictionary<int, Outpost> byIndex = new();
        /// <summary>Each landscape's outposts (streaming, line of sight).</summary>
        private static readonly Dictionary<uint, List<Outpost>> byZone = new();
        private static uint Home => TerrainStore.HomeContinent;

        /// <summary>Whether a cavern (index into Caves.Caverns) has an Outpost.</summary>
        public static bool HasOutpost(int cavern) => byCavern.ContainsKey(cavern);
        private static readonly object sync = new();
        private static readonly Dictionary<Player, HashSet<int>> sent = new();
        private static readonly Dictionary<Player, HashSet<int>> named = new();
        private static readonly Dictionary<Player, (Outpost Outpost, DateTime Until)> channels = new();
        private static Random random => GameRandom.Shared;
        private static DateTime nextStream;

        public static IReadOnlyList<Outpost> All => outposts;

        /// <summary>One landscape's outposts (0 = the home continent); world thread.</summary>
        public static IReadOnlyList<Outpost> InZone(uint zone)
            => byZone.TryGetValue(zone == 0 ? Home : zone, out List<Outpost> list) ? list : Array.Empty<Outpost>();

        /// <summary>The outpost with this index (home 0-80; another landscape <see cref="IndexBase"/> + n), or null.</summary>
        public static Outpost ByIndex(int index) => byIndex.GetValueOrDefault(index);

        /// <summary>
        /// Places the ruins once in live's own ruin slots and stamps them (remembered in TerrainEdits/outposts695c.txt:
        /// cavern, ruin, corner voxel), then builds each outpost's props.
        /// <para>
        /// The slots are the "rooms" of the underground placement file's CavernInstanceData (ContinentCavePlacements
        /// [c]_Underground.cpa, parser FUN_143fa2e20; trace/0695/ruin-stamping.md §5): 4,030 boxes on 406, 100 m tall, 8 m
        /// above the cavern's bottom, sized exactly like the ruins (40 × 40 m to 220 × 220 m) and voxel-aligned. Live's
        /// Environment Server filled them ("Ruin Layer Info"); which ruin went where isn't in the client, so each ruin
        /// takes a free slot of its own size (unrotated), one per cavern first, clear of the cavern's arrival platform
        /// (CaveTileObjectGaps) and the other chosen slots. The template's corner is the slot's corner less one voxel (its
        /// vertex-only border).
        /// </para>
        /// <para>
        /// Then the other landscapes (<see cref="LoadLandscapes"/>): those stamped before come back from their markers at
        /// once; the rest are placed later in the background.
        /// </para>
        /// </summary>
        public static void Load(string editsFolder)
        {
            Outposts.editsFolder = editsFolder;
            // A rotation stopped half way by the last shutdown: its marker line says the new ruin before anything reads
            // the markers, and the worker finishes its terrain (Outposts.Rotation.cs).
            LoadRotation(editsFolder);
            LoadHome(editsFolder);
            ready[Home] = 1;
            LoadLandscapes();
            if (rotationEvery > TimeSpan.Zero || pendingRedo != null)
                StartWorker(force: true);
        }

        /// <summary>
        /// How long a crystal stays awake after its Elite died: killing the Elite no longer unlocks the crystal for
        /// good (11 Aug 2016, P6387; audit-outposts-695.md F5). The Elite comes back after 15 minutes (launch notes,
        /// Creatures.RespawnDelay), so the crystal sleeps again then — on the clock, even when nobody is in the cavern to
        /// see the Elite return (dead creatures only respawn while someone streams their cavern).
        /// </summary>
        private static readonly TimeSpan AwakeFor = TimeSpan.FromMinutes(15);

        /// <summary>
        /// How long one player can't loot the same Lost Crystal again. Ours: live's length is unknown (L10). The
        /// lockout was made much longer on 16 Jun 2016 (P5829); the only number, a player's guess of about once a day,
        /// is from 24 Jun 2016, after that increase (forum 57065 #213; trace/0695/agent-leads2-c.md) [I].
        /// </summary>
        private static readonly TimeSpan LockoutTime = TimeSpan.FromHours(24);

        private static readonly DateTime LockoutEpoch = new(2016, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// A group's next cavern from one crystal (P5203), kept a few minutes for the members who follow: an outpost here, or
        /// (a trip to another world, L131) that world and landscape, where <see cref="arrivalPicks"/> keeps the group together.
        /// </summary>
        private static readonly Dictionary<(uint Group, int From), GroupPick> groupNext = new();

        /// <summary>How long a group's pick holds for the members who use the same crystal after the first (ours).</summary>
        private static readonly TimeSpan GroupPickHold = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Where the members of a group who arrive here from another world's crystal go (P5203 across worlds, L131): the
        /// first one's outpost, per group and landscape, for <see cref="GroupPickHold"/> (ours).
        /// </summary>
        private static readonly Dictionary<(uint Group, uint Zone), (Outpost To, DateTime Until)> arrivalPicks = new();

        private static string editsFolder;
        /// <summary>Landscapes whose outposts are all placed (the home continent after start-up).</summary>
        private static readonly ConcurrentDictionary<uint, byte> ready = new();
        /// <summary>WorldServer.json OutpostPreload: also place the landscapes nobody has visited, one after another.</summary>
        private static bool preload;

        private static readonly ConcurrentDictionary<string, RuinInfo> ruinInfo = new();

        // ---- start-up: what was placed before ----------------------------------------------------------------------------

        private static readonly object workSync = new();
        /// <summary>Landscapes asked for (a first visit, a trip, a placement stopped half way), in order.</summary>
        private static readonly List<uint> requested = new();
        /// <summary>Landscapes whose cavern floors, treasure chests and sight grids are still to be made ready.</summary>
        private static readonly List<uint> lightPending = new();
        private static readonly HashSet<uint> lightDone = new(), failed = new();
        /// <summary>The ruins each landscape's restored outposts use (sight grids to build when the home set lacks one).</summary>
        private static readonly Dictionary<uint, HashSet<string>> restoredRuins = new();
        private static readonly ConcurrentDictionary<uint, string> landStatus = new();
        private static readonly SemaphoreSlim wake = new(0);
        private static Thread worker;
        /// <summary>The landscape the background worker is on (0 = none).</summary>
        private static volatile uint working;

        private static readonly ConcurrentQueue<Arrival> arrivals = new();
        private static readonly ConcurrentQueue<(uint Zone, List<ulong> Cells)> changedCells = new();
    }
}
