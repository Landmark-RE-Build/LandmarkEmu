namespace LandmarkEmulator.WorldServer.Game.Combat
{
    /// <summary>
    /// Abilities that come from items: their definitions for the client, and casting them (tool swings).
    /// </summary>
    public static partial class Abilities
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // Item ability types the client treats as tool uses: 3 = primary (mining with a pick), and the logging and
        // reaping slots (FUN_143abe650 / FUN_143abe730 read the other two).
        private const uint PrimaryUse = 3;

        /// <summary>
        /// Reach of non-tool item abilities (consumables), in metres. Not known from captures; the lightstone's uses 30.
        /// </summary>
        private const float ToolRange = 30f;

        /// <summary>
        /// Base reach of gathering tools, metres (CasterInfo MaxRange). The client draws the mining ring in its
        /// "invalid" colour beyond it. The Reach stat (15, "harvest things that are further away") adds to it.
        /// </summary>
        public const float BaseToolReach = 6f;

        /// <summary>Extra the server allows over the reach: the player moves between the client's check and the swing.</summary>
        private const float ReachSlack = 2.5f;

        /// <summary>When the ability ends after its success: the tool casts' cast time.</summary>
        private static readonly TimeSpan AbilityEndDelay = TimeSpan.FromSeconds(0.75);

        /// <summary>
        /// Travel window casts: 186 (picking an entry under My Sites), 185 (Spire) and 187 (a friend). Answered with the cast success;
        /// 186 then teleports to the player's build site.
        /// </summary>
        public static readonly HashSet<uint> TravelAbilities = new() { 185, 186, 187 };

        /// <summary>The ability Shift casts (input action HeroicMovement) and its name text ("Heroic Movement").</summary>
        public const uint HeroicMovementAbility = 326, HeroicMovementName = 573238;
        private static readonly TimeSpan TravelCastTime = TimeSpan.FromSeconds(4);

        /// <summary>
        /// Work due later on the world thread: the travel casts' moves once their cast animation is over. Until 2026-10-18
        /// these were Task.Delay continuations, so Teleport.ToZone / Spire.TravelTo / CrossWorld.TravelToFriend ran on a
        /// thread-pool thread and changed the session's re-zone state, the streams and PlayerManager's views while the world
        /// thread used them (bughunt-combat.md B7; MovementEffects moved its timers to the tick for the same reason).
        /// </summary>
        private static readonly List<(DateTime Due, Action Do)> timers = new();

        /// <summary>Runs <paramref name="action"/> on the world tick once <paramref name="delay"/> has passed (<see cref="Update"/>).</summary>
        internal static void Later(TimeSpan delay, Action action)
        {
            lock (timers)
                timers.Add((GameClock.UtcNow + delay, action));
        }

        /// <summary>World tick (HostedService "ability timers"): runs the timers that are due.</summary>
        public static void Update()
        {
            List<Action> due;
            DateTime now = GameClock.UtcNow;
            lock (timers)
            {
                if (timers.Count == 0)
                    return;
                due = timers.Where(t => t.Due <= now).Select(t => t.Do).ToList();
                if (due.Count == 0)
                    return;
                timers.RemoveAll(t => t.Due <= now);
            }
            foreach (Action action in due)
                log.Try(action, "Ability timer failed.");
        }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<ulong, DateTime> friendTeleportUsed = new();

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<(ulong, uint), DateTime> travelUsed = new();

        /// <summary>Primary swing of every pick (Adventurer's/Charmed/... 1018, Hewer's 136 → Overseer's 142, Pickaxes 169).</summary>
        public static readonly HashSet<uint> MiningAbilities = new() { 1018, 136, 138, 140, 142, 169 };

        /// <summary>
        /// Primary swing of every axe (Adventurer's/Charmed/Goliath/... 1020, the crafted axes 176), and the chop of the
        /// Settler's / Explorer's / Trailblazer's Pickaxe (173, its type-2 ability next to the pick's 169; it was in no set,
        /// so it neither chopped nor repeated while held).
        /// </summary>
        public static readonly HashSet<uint> LoggingAbilities = new() { 1020, 176, 173 };

        /// <summary>Primary swing of every sickle (Weaver's/Adventurer's 153, Gatherer's 155, Alchemist's 156, Shaman's 157).</summary>
        public static readonly HashSet<uint> ReapingAbilities = new() { 153, 155, 156, 157 };

        /// <summary>
        /// NovaTech Extractor / Holoseeker swings (1036 primary, 1037): "rapidly harvests trees as well as dirt, stone,
        /// ore, and gems": a tree or plant under the crosshair is chopped or reaped, anything else is dug.
        /// </summary>
        public static readonly HashSet<uint> ExtractorAbilities = new() { 1036, 1037 };

        /// <summary>
        /// Mining ring size = dig radius × this (dev "ringscale"). 1 matches the dig; at 2 the ring was too wide to show
        /// on steep ground (it is projected straight down with a limited depth).
        /// </summary>
        public static float HarvestAreaScale = 1f;

        /// <summary>
        /// A gathering tool's stats: dig radius in voxel-sized steps (decimetres; picks, pulverizers, extractors) and
        /// harvest speed (stat 13: held-button swing interval = 50 / speed s, so 50 = one swing a second).
        /// </summary>
        private sealed record ToolStats(double Radius, float Speed);

        private static readonly ToolStats DefaultTool = new(10, 50);

        /// <summary>
        /// The tools' stats by item id: the kind <c>tool-stats</c> (<see cref="Defs.ToolStats"/>,
        /// data/definitions/combat/tool-stats.json, whose meta says where the values come from: ours, after what each tool
        /// is known for; until step S6 of the rework it was a table here), read once per definition snapshot. A tool not
        /// listed uses <see cref="DefaultTool"/>.
        /// </summary>
        private static Dictionary<uint, ToolStats> toolStats => DefinitionStore.Derived("L9.Abilities.toolStats",
            () => Defs.ToolStats.InOrder.ToDictionary(t => t.ItemId, t => new ToolStats(t.Radius, t.Speed)));

        /// <summary>When each player's last harvest swing landed.</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<Player, DateTime> lastSwing = new();

        private static Random random => GameRandom.Shared;
    }
}
