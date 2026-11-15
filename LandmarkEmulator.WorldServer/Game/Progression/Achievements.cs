namespace LandmarkEmulator.WorldServer.Game.Progression
{
    /// <summary>
    /// Goals and achievements. In the client they are one system ("achievements"): the Goals tracker, the journal, the
    /// recipe discoveries and the replicator lists are all achievements with objectives. AchievementBase 0x92, u8 sub
    /// (client dispatcher FUN_142d92750):
    ///   2 Add {achievement}                         one more achievement (a goal tier unlocked), see Achievements.Tiers.cs
    ///   3 Initialize {u32 n, n x achievement}       the whole list, at zone-in
    ///   4 Complete {u32 achievement}                "Completed achievement ...", leaves the tracker
    ///   6 ObjectiveActivated {u32 ach, u32 obj, u32 current, u32 required, u32 progress, bool}
    ///   7 ObjectiveUpdate {u32 ach, u32 obj, u32 current, u32 progress}
    ///   8 ObjectiveComplete {u32 ach, u32 obj, u32 progress, u32 message, bool}   fires GameEvents:OnObjectiveComplete
    ///   0x0B TrackerInitialize {u32 n, n x u32 achievement}
    /// "progress" is the achievement's completion as float bits (achievement +0x20). The client rejects 4/6/7/8 with
    /// trailing bytes.
    ///
    /// The definitions (names, objectives, required counts, rewards) are the <c>achievements</c> definitions
    /// (data/definitions/achievements): a live AchievementInitialize capture (71-AchievementBase, 898 achievements; its
    /// layout is in docs/protocol.md) followed by the goals the server makes. The capture also carries the captured
    /// player's progress, so the server patches each character's own progress into a copy at zone-in (see
    /// <see cref="Load"/> for the patched fields).
    /// </summary>
    public static partial class Achievements
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// The "Getting Started" goals, in order: each starts when the one before it is complete. The last three are the
        /// advanced tutorial goals with no live record, built from the wiki (Achievements.Tutorial.cs, TASKS 6.57).
        /// </summary>
        public static readonly uint[] GettingStarted = { 471, 480, 478, 477, 685, GettingCrafty, BuildingBlockBasics, ModularThinking };

        public class Objective
        {
            public uint Id;
            /// <summary>The objective's text (client text id), e.g. "Smelted Mithril crafted".</summary>
            public uint TextId;
            public uint Required;
            /// <summary>The objective's state in the capture (0 not started, 1 active, 2 complete).</summary>
            public byte CapturedState;
            /// <summary>Offsets in the template of the objective's state (+0x2150) and current count (+0x2154).</summary>
            public int StateOffset, CurrentOffset;
            /// <summary>Offset in the template of the objective's list key (followed by its id and text).</summary>
            public int KeyOffset;
        }

        public class Achievement
        {
            public uint Id;
            /// <summary>The achievement's name (client text id).</summary>
            public uint NameId;
            public List<Objective> Objectives = new();
            /// <summary>Reward items (RewardBundleEntry type 1): item definition id and count.</summary>
            public List<(uint Item, uint Count)> Rewards = new();
            /// <summary>Offsets of the start time (u64 Unix seconds), completion time (u64) and progress (float).</summary>
            public int StartedOffset, CompletedOffset, ProgressOffset;
            /// <summary>The record's bytes in the template ([start, end)).</summary>
            public int RecordStart, RecordEnd;
            /// <summary>Where the reward bundle ends (the objective count) and where the points field (+0x2264) is.</summary>
            public int RewardEnd, PointsOffset;
            /// <summary>
            /// Meta goals: the record's objective → child achievement map (the u32 → u32 map near the record's end;
            /// e.g. 595 Slayer of All the Things: 1037 → 574 ... 1057 → 594). Empty for other goals.
            /// </summary>
            public List<(uint Objective, uint Child)> Map = new();
            /// <summary>
            /// A goal tier the client gets only once the tier before it is complete (AchievementAdd, sub 2): that tier's
            /// id, or 0 for goals every character has from the start (<see cref="Tiers"/>).
            /// </summary>
            public uint UnlockedBy;
            /// <summary>A Daily goal (subcategory 91): sent only while the character has it (<see cref="DailyGoals"/>).</summary>
            public bool Daily;
            /// <summary>
            /// Luminary Score points for completing it: record +0x2264 (the 4th u32 after the objectives, reader
            /// FUN_142b7ca00), which the client's AchievementInfo "TotalPoints" sums over completed goals
            /// (0.695 FUN_14355cdb0).
            /// </summary>
            public uint Points;
            /// <summary>
            /// Template offsets of the reward bundles' recipient guid (ClientRewardBundle +0x20f0, Model.Shared.RewardBundle
            /// CharacterId) where the capture has one: it holds the captured character's own guid, so each copy gets the
            /// receiving player's (<see cref="WriteRecord"/> sets it in the decoded record's bundles, the same ones).
            /// </summary>
            public List<int> RecipientOffsets = new();
        }

        private static byte[] template;

        /// <summary>
        /// A goal's definition record, decoded from <see cref="template"/> with the <see cref="AchievementRecord"/> codec,
        /// and the reward bundles of it (the goal's and its objectives') that name a recipient in the template: the
        /// per-character copy writes the receiving player's guid there (<see cref="WriteRecord"/>).
        /// </summary>
        private sealed record GoalRecord(AchievementRecord Record, List<AchievementRewardBundle> Recipients);

        /// <summary>
        /// The definition record of every goal by id, filled by <see cref="Load"/> from the final template (the NPC quest
        /// texts applied). <see cref="WriteRecord"/> sets each character's progress into it and writes it, under
        /// <see cref="sync"/>.
        /// </summary>
        private static readonly Dictionary<uint, GoalRecord> records = new();
        private static readonly Dictionary<uint, Achievement> achievements = new();
        private static readonly Dictionary<uint, Achievement> byObjective = new();

        /// <summary>Per character: objective id → (state, current). Only objectives that differ from the defaults.</summary>
        private static readonly Dictionary<ulong, Dictionary<uint, (byte State, uint Current)>> progress = new();
        private static readonly object sync = new();

        public static Achievement Get(uint id) => achievements.TryGetValue(id, out Achievement a) ? a : null;

        /// <summary>Every goal's reward items (capture bundles, dailies and the built tiers), filled by <see cref="Load"/>.</summary>
        private static HashSet<uint> rewardItems = new();

        /// <summary>The client text of an objective's text id (empty without the client's text file).</summary>
        private static Func<uint, string> objectiveText = id => TextManager.Instance.GetTextForId(id);

        /// <summary>
        /// Is the item some goal's reward? Used to keep goal-only recipe items out of random drops
        /// (<see cref="RecipeBook.RandomUnknownRecipeItem"/>): e.g. 3906 "Recipe: The Outcast" (561 The Bigger They Are) and
        /// the 500-kill tiers' armour recipes (Achievements.Tiers.cs) — trace/0695/item-sources-audit-695.md §3.
        /// </summary>
        public static bool IsRewardItem(uint item) => rewardItems.Contains(item);

        /// <summary>Harvested item → its "X harvested" objective (This Stuff is EVERYWHERE, Obtain ...ium?, What About Teak?).</summary>
        private static readonly Dictionary<uint, uint> harvestObjectives = new()
        {
            [44] = 1130, [76] = 1131, [45] = 1132, [46] = 1133,                    // dirt, ice, sand, stone
            [34] = 1138, [35] = 1139, [37] = 1140, [36] = 1141, [39] = 1142,      // copper, tin, silver, iron, gold
            [71] = 1148, [73] = 1149, [72] = 1150                                  // plain, striped, burled wood
        };
        private static readonly HashSet<uint> woods = new() { 71, 72, 73 };
        private static readonly HashSet<uint> commonGround = new() { 44, 45, 46, 76 };

        private static DateTime nextGroupTick = GameClock.UtcNow;

        /// <summary>
        /// Server tick: once a minute, every player in a group earns 60 s towards "Spend 10/60 minutes grouped up"
        /// (counted in seconds).
        /// </summary>
        public static void Update()
        {
            if (GameClock.UtcNow < nextGroupTick)
                return;
            nextGroupTick = GameClock.UtcNow.AddMinutes(1);
            // A new day: the Journal's Daily goals change for everyone online.
            foreach (Player session in PlayerManager.Snapshot())
                if (DailyGoals.NewDay(session))
                    SendInitial(session);
            foreach (Player session in PlayerManager.Snapshot())
                if (Groups.IsGrouped(session))
                {
                    ProgressByText(session, "Spend 10 minutes grouped up", 60);
                    ProgressByText(session, "Spend 60 minutes grouped up", 60);
                    ProgressByText(session, "Spend 5 hours grouped up", 60);   // 506 Wind Beneath My Wings (tier)
                }
        }

        /// <summary>Biome id (VoxelBiomes.txt, surface biomes) → "X visited" objective of Tundra's Still the Best.</summary>
        private static readonly Dictionary<int, uint> biomeObjectives = new()
        {
            [48] = 1112,                                   // DesertSurface → Desert visited
            [49] = 1113, [66] = 1113, [67] = 1113, [68] = 1113, [69] = 1113, [70] = 1113, [71] = 1113, [74] = 1113, // Tropical → Jungle
            [51] = 1114, [80] = 1114, [81] = 1114,         // Tundra
            [50] = 1115, [72] = 1115, [75] = 1115,         // Old Growth Forest
            [52] = 1116, [73] = 1116, [76] = 1116,         // Deciduous Forest
            [47] = 1117,                                   // Volcanic
            [54] = 1118                                    // Ocean
        };
        private static readonly Dictionary<ulong, int> lastBiome = new();

        /// <summary>
        /// UI event id (UIEventTriggered) → the objective it completes. The ids are the constants the client's Flash UI
        /// passes to Ui.UIEventTriggered (re/tools/swf_uievents.py, re/out/ui_events.txt): 4 TeleportWidget opened
        /// (Travel menu), 5 the Lumen count button (HudMenuWidget.handleEtherShardButton), 11 Build Mode switched to the
        /// Prop tab (BuildModeWidget.switchView: 12 Build, 11 Prop, 10 Tint, 9 Templates).
        /// </summary>
        private static readonly Dictionary<uint, uint> uiObjectives = new()
        {
            [4] = 834,   // Open your Travel Menu
            [5] = 835,   // Open Lumen Station by clicking the Lumen count
            [11] = 1305  // Open Build Mode and switch to the Prop tab
        };

        /// <summary>Prop id (PropDefs.txt) → "place this prop" objective of Props To You.</summary>
        private static readonly Dictionary<uint, uint> placeObjectives = new()
        {
            [2113] = 739,   // Chest (Simple Medium)
            [1380] = 1310,  // Simple Stool
            [2655] = 1313,  // Starting Location
            [2890] = 2156   // Target Dummy
        };

        /// <summary>
        /// Every Simple Stool prop: the plain one and the coloured variants (items "Simple Stool (Green/Orange/...)" place
        /// their own props), so placing or tinting any of them counts for the stool goals.
        /// </summary>
        private static readonly Lazy<HashSet<uint>> simpleStools = new(() =>
        {
            var set = new HashSet<uint> { 1380 };
            foreach (var d in Inventory.ItemDefinitionManager.All)
                if (d.PropId != 0 && (Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.NameId) ?? "")
                        .StartsWith("Simple Stool", StringComparison.OrdinalIgnoreCase))
                    set.Add(d.PropId);
            return set;
        });

        /// <summary>
        /// Capstone titles the whole server hears about: title item → its announcement text (the texts follow the title
        /// names in the client's table, 575528-575537 and 575546). Which achievement gives which title comes from the
        /// live AchievementInitialize capture's reward bundles: 510 → the Dramatic (3900), 526 You Blockhead → Blockhead
        /// (3901), 542 All The Things → the Collector (3902), 566 It's ...ALIVE! → the Creator (3907), 595 Slayer of All
        /// the Things → Warmaster (3915), 618 There Can Be Only One → Elementalist (3923), 645 → Researcher (3927),
        /// 655 Ridiculously Good Outfits → Fashion Mogul (3928), 685 Becoming a Luminary → Luminary (3929). Deforester
        /// (3926, "finally got enough burled wood!") has no achievement in the 0.589 data but is listed for completeness;
        /// 575535 "has obtained the unobtainable!" most likely belongs to Strip Miner [I] (trace/0695/agent-leads2-c.md L46;
        /// neither it nor Treasure Hunter is awarded in 0.589).
        /// <para>The combat titles (since 2026-10-26, trace/0695/phaseE3-text.md F2): 576045-576058 ("[*player*] has become
        /// a Monster Slayer!" ... "a Tempest!") follow the combat title items 3908-3914 and 3916-3922 in order, skipping
        /// Warmaster 3915, which has its capstone line [P texts and items; I pairing by order, and that live announced
        /// them]. 576054 says "Darkener" for the Darkwalker title (3918). Tiers.cs awards all fourteen.</para>
        /// </summary>
        private static readonly Dictionary<uint, uint> AnnouncedTitles = new()
        {
            [3900] = 575528, [3901] = 575529, [3902] = 575530, [3907] = 575531, [3915] = 575532, [3923] = 575533,
            [3926] = 575534, [3927] = 575536, [3928] = 575537, [3929] = 575546,
            // Combat titles.
            [3908] = 576045, [3909] = 576046, [3910] = 576047, [3911] = 576048, [3912] = 576049, [3913] = 576050,
            [3914] = 576051, [3916] = 576052, [3917] = 576053, [3918] = 576054, [3919] = 576055, [3920] = 576056,
            [3921] = 576057, [3922] = 576058,
        };
    }
}
