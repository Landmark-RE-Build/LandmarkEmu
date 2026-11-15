namespace LandmarkEmulator.WorldServer.Game.World
{
    /// <summary>
    /// Creature navigation (TASKS 6.61; trace/architecture/pathing.md): where a creature can walk, so chasing, going home
    /// and wandering go around cave rock and outpost walls instead of through them.
    /// <para>
    /// <b>What live had [P]</b>: a pathing system in the zone server with navigation meshes built from the voxel terrain as
    /// background jobs — the client's admin monitor page 32 "Pathing Information - Zone" (PathingMonitorState
    /// FUN_143167ad0 / 0.695 FUN_1432124f0) shows NavMeshCells, PendingStitchSections, Characters, DynamicSilhouettes,
    /// AvoidanceObstacles and NavMeshJobsRemaining / CompletedThisFrame / CompletedLifetime, and the client registers the
    /// admin commands VisualizePathing 0x4A2, Freeze / SaveNavMeshState 0x4A3 / 0x4A4, PathMetricsReset / Flush 0x4A5 /
    /// 0x4A6, DebugPathQuery 0x4A7 / 0x4A8 and PathingDataMonitorUpdate 0x4A9 / 0x4AA (0.695 registration table, part_0107).
    /// NPC pathing was ready (blueprint, late 2014, P0805); props, large trees most of all, got a much smaller
    /// collision area so creatures path past them more easily (7 Jun 2016, P5781). The mesh
    /// format and its parameters were server-only: nothing of it is in the client (no navmesh files by name, no reader
    /// for 0x4AA, OPEN-LEADS L4 / L132).
    /// </para>
    /// <para>
    /// <b>Ours [I]</b> — a walkable column grid, not a polygon mesh:
    /// </para>
    /// <list type="bullet">
    /// <item><b>Columns</b> of <see cref="Cell"/> (1.2 m, the size of Sight's ruin blocks) on a fixed lattice per
    /// landscape. A column keeps every <i>floor</i> in it: the bottom of a stretch of open air at least
    /// <see cref="Clearance"/> tall, with that stretch's ceiling. Two kinds (<see cref="Mode"/>): <b>Cave</b> columns from
    /// Sight's solidity (<see cref="Sight.ColumnAir"/>: the client's cave pieces with the outposts' ruin grids over them —
    /// the same data line of sight uses, nothing duplicated); <b>Surface</b> columns from the generated ground height
    /// (<see cref="TerrainHeights"/>), one floor each with open sky.</item>
    /// <item><b>Tiles</b> of 16 × 16 columns (19.2 m) per landscape and kind, built lazily on first need by one background
    /// thread and cached (at most <see cref="MaxTiles"/>, least recently used dropped first; a few KB each). The tiles under
    /// an outpost are dropped when it is stamped (<see cref="OutpostsChanged"/>). Edited terrain is not read per column
    /// (that would expand edited cells or ask the Environment Server for every tile): the grid is the generated world plus
    /// the stamped ruins, plus — on build sites and in dug outposts only — one coarse solidity grid per site from the
    /// Environment Server and the placed props' footprints (<see cref="SiteReady"/>, OPEN-LEADS L133).</item>
    /// <item><b>Moves</b>: from one column to a neighbour (8 ways; diagonals only when both side columns pass too, so no
    /// corner is cut) onto a floor at most <see cref="MaxClimb"/> higher or lower with <see cref="Clearance"/> of shared
    /// headroom.</item>
    /// <item><b>Straight first</b> (the cheap common case): <see cref="Line"/> follows the floor along the straight line on
    /// built tiles (a walking version of Sight.Clear: Sight tests the eye line, this the ground under the feet, so a drop
    /// or a ledge blocks too). Only a blocked line costs a path.</item>
    /// <item><b>Paths</b>: A* over (column, floor) on the background thread (<see cref="RequestPath"/>), at most
    /// <see cref="MaxNodes"/> nodes in a box of at most <see cref="MaxSearchRadius"/> around the two ends; an unreachable goal
    /// gives the path to the nearest point reached (partial). Waypoints are thinned with <see cref="Line"/>. The world tick
    /// never waits: it only reads finished tiles and finished paths, and a creature without them moves as before.</item>
    /// <item><b>Fail open</b>: where the data contradicts the world (the creature or its goal stands where the grid says
    /// rock, like Sight's end-point rule) or nothing is built yet, the caller steps straight, as before 6.61.</item>
    /// </list>
    /// Setting <c>CreaturePathing</c> (WorldServer.json / Docker CREATURE_PATHING, default on; dev "pathing off" for a
    /// comparison). The admin monitor's page-32 numbers come from <see cref="Monitor"/> (meanings ours [I]).
    /// </summary>
    public static partial class Pathing
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>Column width (m): Sight's ruin block, so a ruin's walls and doorways line up with whole columns.</summary>
        public const float Cell = 1.2f;
        /// <summary>Columns per tile side.</summary>
        private const int TileColumns = 16;
        /// <summary>Open air a floor needs above it (m, ours): the height of a kobold / slaug; larger bodies are not modelled.</summary>
        public const float Clearance = 2.0f;
        /// <summary>Most rise or drop between neighbouring columns (m, ours): one ruin block (stairs) or a 46° slope.</summary>
        public const float MaxClimb = 1.25f;
        /// <summary>How far from a creature's height its own floor may be (client height corrections, ruin block rounding).</summary>
        private const float StartReach = 2.0f;
        /// <summary>A goal's floor: the highest one at most this far above it ...</summary>
        private const float GoalAbove = 1.0f;
        /// <summary>... and at most this far below (a player jumping or flying over its floor).</summary>
        private const float GoalBelow = 12f;
        /// <summary>Most tiles cached (all landscapes; ~2-4 KB each).</summary>
        private const int MaxTiles = 3072;
        /// <summary>Most A* nodes one path query expands.</summary>
        private const int MaxNodes = 6000;
        /// <summary>A path query searches at most this far (m) from the middle of its two ends.</summary>
        private const float MaxSearchRadius = 96f;
        /// <summary>Most jobs waiting for the background thread; further path requests are refused (the creature waits).</summary>
        private const int MaxQueue = 512;
        /// <summary>Path thinning looks at most this many waypoints ahead.</summary>
        private const int SmoothLookahead = 24;

        /// <summary>Which solidity a creature walks on: cave rock and ruins, or the generated surface.</summary>
        public enum Mode : byte { Cave = 0, Surface = 1 }

        /// <summary>
        /// A straight walk: <see cref="LineResult.Clear"/>; <see cref="LineResult.Blocked"/> (a wall, ledge or drop on the
        /// way); <see cref="LineResult.Unknown"/> (tiles not built yet, now requested); <see cref="LineResult.Mismatch"/>
        /// (the start or the goal has no floor near it in the data: fail open).
        /// </summary>
        public enum LineResult { Clear, Blocked, Unknown, Mismatch }

        /// <summary>The floor under a step: not built yet, no floor within a climb (wall / drop), or found.</summary>
        public enum Probe { Unknown, None, Found }

        private sealed class Tile
        {
            /// <summary>Per column (x + 16 z) the first index into Floor / Ceiling; one more entry at the end.</summary>
            public int[] Start;
            /// <summary>Floors and their ceilings in decimetres (local), each column's low to high.</summary>
            public short[] Floor, Ceiling;
            public long LastUsed;
        }

        private static readonly ConcurrentDictionary<long, Tile> tiles = new();
        private static readonly ConcurrentDictionary<long, byte> pendingTiles = new();
        private static readonly ConcurrentQueue<object> jobs = new();
        private static readonly AutoResetEvent signal = new(false);
        /// <summary>Each landscape's outpost ruin snapshot (set on the world thread, read by the worker).</summary>
        private static readonly ConcurrentDictionary<uint, Sight.Footprint[]> ruinsByZone = new();
        private static Thread worker;
        private static readonly object startLock = new();
        /// <summary>Bumped when tiles are dropped: a tile built meanwhile from older data is not kept.</summary>
        private static int generation;
        private static int queued;

        private static bool? enabled;

        /// <summary>Setting CreaturePathing (default on); the dev command "pathing on|off" switches it until the restart.</summary>
        public static bool Enabled
        {
            get => enabled ??= WorldConfig.Current?.CreaturePathing ?? true;
            set => enabled = value;
        }

        private static uint Home => TerrainStore.HomeContinent;
        private static uint Norm(uint zone) => zone == 0 ? Home : zone;

        // ---- statistics (admin monitor page 32 analogue) -------------------------------------------------------------

        private static long tileBuilds, tileTicks, tileMax, tileMin = long.MaxValue;
        private static long pathQueries, pathTicks, pathMax, pathMin = long.MaxValue, pathNodes;
        private static long pathsReached, pathsPartial, pathsNone, pathsRefused;
        private static long completedLifetime;
        private static long lastCompleted, lastMonitorAt;

        private static readonly (int Dx, int Dz)[] Directions = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        private static readonly TimeSpan SiteDebounce = TimeSpan.FromSeconds(2), SiteIdle = TimeSpan.FromMinutes(10),
            OutpostIdle = TimeSpan.FromMinutes(30), SiteRetry = TimeSpan.FromSeconds(10), PropCheckInterval = TimeSpan.FromSeconds(1),
            SiteUpdateInterval = TimeSpan.FromMilliseconds(250);

        private static readonly Dictionary<(uint Zone, ulong Id), SiteNav> siteNavs = new();
        private static readonly object siteLock = new();
        private static readonly ConcurrentDictionary<uint, SiteLayer[]> siteLayers = new();
    }
}
