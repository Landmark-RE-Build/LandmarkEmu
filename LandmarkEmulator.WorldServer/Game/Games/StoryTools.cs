namespace LandmarkEmulator.WorldServer.Game.Games
{
    /// <summary>
    /// Story tools: Links between placed props ("When this torch is lit..." → "...Open this door."). The client's
    /// link editor (ControllerGameScripting, opened with Prop.SetupScript from a prop's build-mode menu) asks the server
    /// what a prop supports and stores the Links through ObjectScripting packets (base 0x111, u8 sub; client handler
    /// FUN_142ea87d0, request builders FUN_142ea9a00..FUN_142ea9f00):
    ///
    /// | C→S | | S→C reply |
    /// |---|---|---|
    /// | 0x0C SupportedObjects (no body) | | 1 {u32, u64 set (u32 n, n × u64)}: the props that can be linked (highlighted while picking a target) |
    /// | 0x0D SupportedEvents {u64 prop} | | 2 {u64 prop, u32 result, events} |
    /// | 0x0E SupportedActions {u64 prop, u32} | | 3 {u64 prop, u32 result, action groups} |
    /// | 0x0F SupportedActionsEventsAndDefaults {u64 prop} | | 4 {u64 prop, u32 result, action groups, events, default links {u32, u32}} |
    /// | 0x10 AddBinding {u64 source, u64 target, u32 event, u32 action} | | 5 {u64 source, u64 target, u32 event, u32 action, u32 result} |
    /// | 0x11 ListBindings {u64 prop} | | 6 {u64 prop, u32 result, links {u64 id, u64 source, u32 event, u64 target, u32 action, u32, u32, u32 list, u32 list}} |
    /// | 0x12 RemoveBinding {u64 link} | | 7 {u64 link, u32 result} |
    /// | 0x13 RemoveAllBindings {u64 prop} | | 8 {u64 prop, u32 result} |
    /// | 0x14 RestoreDefaults {u64 prop} | | 9 {u64 prop, u32 result} |
    /// | 0x15 PotentialLink {u64 prop, u32 flag, u32} | | 10 {u64 prop, u32 result} |
    /// | 0x16 RemoveAddBinding {u64 link, u64 source, u64 target, u32 event, u32 action} | | 11 {u64 link, u64 source, u64 target, u32, u32, u32 result} |
    ///
    /// Events and action groups are {u32 id, u32 text id, u32 sort order} (the editor sorts by the third and shows the
    /// text). The live server's definitions aren't in the client; the vocabulary is: the client still has every link
    /// string (re/out/link_texts.tsv), so each id here is the text id of its sentence, assigned to props by kind (prop
    /// name: torch, door, switch..., and the story-tool props by id). Result 0 = success.
    ///
    /// Links run while the build site is in Play Mode (ClaimsBase 0x43 SetAdventureStatus {u64 claim, u32 mode 2,
    /// u8}; see <see cref="Run"/>).
    /// </summary>
    public static partial class StoryTools
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();
        private static readonly object sync = new();

        /// <summary>
        /// AddBinding results the client shows (0.695 FUN_142f46ed0 cases 1-5; FUN_142fee7e0: 4 → text 577233): 0 ok,
        /// 1 failed, 2 invalid cycle (unused: live's cycle rule is unknown; the run depth cap stays), 3 the same Link
        /// already exists, 4 the event allows a single Link and has one.
        /// </summary>
        private const uint ResultOk = 0, ResultFailed = 1, ResultDuplicate = 3, ResultSingleBinding = 4;

        /// <summary>
        /// RemoveAddBinding (sub 0x16 → reply 11) results. The reply's own result table (0.695 FUN_142f47140; 0.589
        /// FUN_142ea8550 had 0-4) is 0 ok, 1 permission, 2 invalid cycle, 3 duplicate, 4
        /// GameScripting.RemoveAddBindingResultMessage.RemoveFailure, 5 (new in 0.695)
        /// AdvancedScripting.UniqueBinding.BindSingle [P]. The 0.695 reply handler FUN_142fef9b0 itself only tests
        /// result == 0 ("Link successfully modified." and a refresh, else "Link modification failure." and nothing
        /// else) [P], so a refused edit must leave the old Link in place: the client keeps showing it.
        /// </summary>
        public const uint RemoveAddRemoveFailed = 4, RemoveAddSingleBinding = 5;

        /// <summary>Events that allow one Link only (Combat Node "choose", IF Gate condition; trace/0695/plan-storytools-next.md Spec 4).</summary>
        private static readonly HashSet<uint> singleBindingEvents = new() { 577162, 577629 };

        #region kinds

        /// <summary>What a kind of prop can do in Links: its events and actions (text ids), and how it behaves.</summary>
        public class Kind
        {
            public string Name;
            public uint[] Events = Array.Empty<uint>();
            public uint[] Actions = Array.Empty<uint>();
            /// <summary>On/off props (lights, doors, switches...): events {on, off, on or off}, actions {on, off, toggle}.</summary>
            public bool Toggle;
            /// <summary>Lockable (doors, gates, portcullises, chests): events {locked, unlocked}, actions {lock, unlock}.</summary>
            public uint[] LockEvents = Array.Empty<uint>(), LockActions = Array.Empty<uint>();
        }

        /// <summary>Kinds found by a word in the prop's name (first match wins, so "Candles" before "Candle").</summary>
        private static readonly (string Word, Kind Kind)[] namedKinds =
        {
            ("Candelabra", ToggleKind("candelabra", 576399, 576400, 576401, 576402, 576403, 576674)),
            ("Chandelier", ToggleKind("chandelier", 576342, 576343, 576344, 576345, 576346, 576667)),
            ("Candles", ToggleKind("candles", 576364, 576365, 576366, 576367, 576368, 576670)),
            ("Candle", ToggleKind("candle", 576377, 576378, 576379, 576380, 576381, 576671)),
            ("Torch", ToggleKind("torch", 576359, 576360, 576361, 576362, 576363, 576669)),
            ("Lantern", ToggleKind("lantern", 576352, 576353, 576354, 576355, 576356, 576609)),
            ("Lamp", ToggleKind("lamp", 576347, 576348, 576349, 576350, 576351, 576668)),
            ("Brazier", ToggleKind("brazier", 576369, 576370, 576371, 576372, 576373, 50098)),
            ("Campfire", ToggleKind("fire", 576339, 576340, 576341, 51796, 51872, 576665)),
            ("Fire", ToggleKind("fire", 576339, 576340, 576341, 51796, 51872, 576665)),
            ("Fan", ToggleKind("fan", 576394, 576395, 576396, 576397, 576398, 576673)),
            ("Emitter", ToggleKind("emitter", 576440, 576441, 576442, 576445, 576444, 576393)),
            ("Glow", ToggleKind("glow", 576449, 576450, 576451, 571529, 571531, 576685)),
            ("Gramophone", ToggleKind("gramophone", 576469, 576470, 576471, 576472, 576473, 576686)),
            ("Flinger", ToggleKind("flinger", 568671, 568672, 568674, 2043, 2044, 576679)),
            ("Platform", ToggleKind("platform", 576406, 576407, 576408, 576409, 576410, 576680)),
            ("Launcher", ToggleKind("launcher", 576416, 576417, 576418, 576419, 576420, 576682)),
            ("Pad", ToggleKind("pad", 576411, 576412, 576413, 576415, 576414, 576681)),
            ("Switch", ToggleKind("switch", 576427, 576426, 576425, 576309, 576310, 576683, extraEvents: new uint[] { ClickedEvent })),
            ("Lever", ToggleKind("switch", 576427, 576426, 576425, 576309, 576310, 576683, extraEvents: new uint[] { ClickedEvent })),
            ("Shutter", ToggleKind("shutter", 576429, 576430, 576431, 576432, 576433, 576684)),
            ("Portcullis", ToggleKind("portcullis", 576382, 576383, 576384, 576385, 576386, 576387,
                lockEvents: new uint[] { 577131, 577132 }, lockActions: new uint[] { 577143, 577144 })),
            ("Gate", ToggleKind("gate", 577138, 577139, 577140, 576676, 576677, 576675,
                lockEvents: new uint[] { 577141, 577142 }, lockActions: new uint[] { 577135, 577136 })),
            ("Door", ToggleKind("door", 566347, 566348, 566349, 57474, 62049, 560098,
                lockEvents: new uint[] { 577129, 577130 }, lockActions: new uint[] { 577133, 577134 })),
            ("Chest", new Kind
            {
                Name = "chest", Events = new uint[] { 576464, 573144, 573145 }, Actions = new uint[] { 576358, 573142, 573143 },
                LockEvents = new uint[] { 573144, 573145 }, LockActions = new uint[] { 573142, 573143 }
            }),
            ("Light", ToggleKind("light", 576388, 576389, 576390, 576391, 576392, 576672)),
            // 26 Apr 2016, P4856: every interactive prop, emitters and lights included, works with linking and
            // triggering; P5371 the Buccaneer wall sconce switches on and off; P5227 the emissive cube's
            // "...turn this glow off."; P5222 dev the Round Control Panel ought to be linkable (TASKS 6.36). Sconces
            // are
            // lights (691, 692, 2096, 2204, 2581), Emissive Orbs / Cubes glows (2127-2142), Control Panels switches
            // (1172, 1176, 1177; the switch sentences, inferred).
            ("Sconce", ToggleKind("light", 576388, 576389, 576390, 576391, 576392, 576672)),
            ("Emissive", ToggleKind("glow", 576449, 576450, 576451, 571529, 571531, 576685)),
            ("Control Panel", ToggleKind("switch", 576427, 576426, 576425, 576309, 576310, 576683, extraEvents: new uint[] { ClickedEvent })),
        };

        /// <summary>"When a Luminary clicks this object..."</summary>
        public const uint ClickedEvent = 576311;

        // Story-tool props (PropDefs ids; the items 3090 Logic Filter, 3127 Travel Point, 3131 Story Node, 3132 Dice
        // Roll Filter, 3137 Timer Filter, 3790 Starting Location, 4388 Damage, 4389 Focus, 4390 Reset place them).
        /// <summary>
        /// Props with text (PropBase 0x13 / 0x14) that Links can show: Rustic Sign, Fjorden Book (open / closed), Gold
        /// Trimmed Scroll — "...Have this sign / book / scroll display the text." (texts 577157 / 577149 / 577150).
        /// </summary>
        public const uint RusticSignProp = 2939, FjordenBookOpenProp = 2228, FjordenBookClosedProp = 2229, GoldScrollProp = 2639;
        public const uint SignDisplaysText = 577157, BookDisplaysText = 577149, ScrollDisplaysText = 577150;

        public const uint LogicFilterProp = 2325, TravelPointProp = 2330, StoryNodeProp = 2344, DiceRollProp = 2345,
            TimerProp = 2367, StartingLocationProp = 2655, FocusNodeProp = 2898, DamageNodeProp = 2899, ResetNodeProp = 2900,
            LinkingAreaProp = 1590;

        /// <summary>0.695 story props: Counting Node, Scoreboard 3000, Random Link Filter, Server Time Node, Respawn Point,
        /// Combat Node, IF Gate.</summary>
        public const uint CountingNodeProp = 2901, ScoreboardProp = 3000, RandomLinkFilterProp = 2657, ServerTimeNodeProp = 2659,
            RespawnPointProp = 2701, CombatNodeProp = 2940, IfGateProp = 2976;

        /// <summary>Hour Node 2945 ("scripting: hour node", text 577253): the Server Time Node's kind, not placeable from a
        /// palette (trace/0695/plan-storytools-next.md Spec 3).</summary>
        public const uint HourNodeProp = 2945;

        /// <summary>
        /// Server Time Node 2659 / Hour Node 2945: "When game time in slot 1 is reached..." (577252) and slots 2-6
        /// (577255-577259); slot N is Events[N - 1]. No actions. A node offers only its first Amount of Listeners events
        /// (<see cref="EventsOf"/>).
        /// </summary>
        private static readonly Kind serverTimeKind = new()
        {
            Name = "server time node", Events = new uint[] { 577252, 577255, 577256, 577257, 577258, 577259 }
        };

        // Respawn Point 2701 (texts: link sentences say "Respawn Location" 577527; storytools-695.md §4.8).
        /// <summary>"When this Respawn Location activates / deactivates..." and "...Activate / Deactivate this Respawn Location."</summary>
        public const uint RespawnPointActivates = 577528, RespawnPointDeactivates = 577529, ActivateRespawnPoint = 577530,
            DeactivateRespawnPoint = 577531;

        // Logic Filter cogs.
        public const uint Cog1Starts = 572953, Cog1Stops = 572954, Cog2Starts = 572956, Cog2Stops = 572955, BothStarted = 572957,
            BothStopped = 572958, EitherStarts = 572959, EitherStops = 572960;
        public const uint StartCog1 = 572961, StopCog1 = 572962, StartCog2 = 572963, StopCog2 = 572964, StartBoth = 576091,
            StopBoth = 576090, ToggleCog1 = 576092, ToggleCog2 = 576093, ToggleBoth = 576094;
        // Dice Roll Filter.
        public const uint DiceWins = 573027, DiceLoses = 573037, RollDice = 573036;
        // Timer Filter.
        public const uint TimerStarts = 573099, TimerPauses = 573100, TimerResets = 573101, TimerCompletes = 573102;
        public const uint StartTimer = 573096, PauseTimer = 573097, ResetTimer = 573098, PauseAndResetTimer = 576503;
        // Story Node.
        public const uint NodeEverythingActivates = 577047, NodeMoodActivates = 576251, NodeStanceActivates = 576253,
            NodeEmoteActivates = 576263, NodeTextActivates = 576254;
        /// <summary>
        /// "When the text on this node expires..." (0.695, 577246): its Text Duration (row 37, 1-20 s, default 5) after a
        /// creature said the node's text (P5964 / P6191; the moment is inferred, plan-storytools-next.md Spec 15).
        /// </summary>
        public const uint NodeTextExpires = 577246;
        /// <summary>"When a Luminary accepts..." / "When a Luminary denies..." (0.695, question Story Nodes, P6539).</summary>
        public const uint NodeAccepted = 577724, NodeDenied = 577725;
        /// <summary>
        /// Weapon visuals (0.695; wiki Story Node: "change weapon visuals", the creature's weapons shown drawn or
        /// sheathed): the node's in-action "...Activate the weapon visuals on this node." (577239), its event
        /// "When the weapon visuals on this node activates..." (577238) and the spawner's "...Set this creature's weapon
        /// visuals." (577237), which takes the node's row 41 Weapon Visuals (Equipped 577235 / Sheathed 577236) as the
        /// Story Node's mood reaches its spawner's "Set mood" (storytools-695.md §4.1). On the creature:
        /// <see cref="Creatures.StoryWeapons"/>.
        /// </summary>
        public const uint ActivateWeaponVisuals = 577239, NodeWeaponVisualsActivates = 577238, SetWeaponVisuals = 577237;
        /// <summary>
        /// IF Gate (0.695, 29 Sep 2016; P6494-P6496): "Choose the prop to use in the IF condition..." (577629, one Link) to
        /// the tested prop's "...Link this prop to the IF condition" (577628); "Peform IF check..." (577627) fires "If..."
        /// (577626) or "Else..." (577625).
        /// </summary>
        public const uint IfChooseProp = 577629, IfLinkTarget = 577628, IfCheck = 577627, IfTrue = 577626, IfFalse = 577625;
        public const uint ActivateEverything = 576243, ActivateMood = 576248, ActivateStance = 576252, ActivateEmote = 576262,
            ActivateText = 576255;
        // Focus / Damage / Reset nodes.
        public const uint FocusActivates = 577079, FocusDeactivates = 577169, ActivateFocus = 577080, DeactivateFocus = 577167;
        public const uint DamageActivates = 577070, ActivateDamage = 565554;
        public const uint ResetStory = 577085;
        /// <summary>"The story on this Build Site has been reset!" (L22).</summary>
        private const uint StoryResetText = 577089;
        /// <summary>"The story on this Build Site has been saved!" (L22; <see cref="AnnounceSaved"/>).</summary>
        private const uint StorySavedText = 577105;
        /// <summary>The Adventure Game Table (IgRuleSetPlacementProps 2313 → rule set 8) and its one action: "...Give reward
        /// and teleport to a Chaos Cavern.", which completes the adventure (InstancedGames.CompleteAdventure).</summary>
        public const uint AdventureTableProp = 2313, CompleteAdventure = 577090;
        // Starting Location and Linking Area.
        public const uint LuminaryTeleportsHere = 574556, LuminaryRespawnsHere = 574557;
        public const uint LuminaryEnters = 565950, LuminaryExits = 565951, CreatureEnters = 573163, CreatureLeaves = 573164,
            DamageCreaturesInArea = 577148;
        /// <summary>
        /// 0.695 Linking Area actions "...Damage all Luminaries and creatures in this area." (577221), "...Damage all
        /// Luminaries in this area." (577228), "...parse every entity in this area..." (577723) and its event "For every
        /// object in this area when parsed..." (577722), run once per player / story creature inside with that one as the
        /// triggering character (inferred from the wording; storytools-695.md, plan-storytools-next.md Spec 13).
        /// </summary>
        public const uint DamageAllInArea = 577221, DamageLuminariesInArea = 577228, ParseArea = 577723, EntityParsed = 577722;
        /// <summary>
        /// 0.695 Linking Area actions "...Destroy Voxels in this area." (577548) and "...Heal Voxels in this area." (577549)
        /// (28 Jul 2016: a Link can target a Linking Area to destroy (or heal) inside it, P6185;
        /// trace/0695/storytools-695.md §4.11, TASKS 2.6). Run by <see cref="VoxelDestruction.AreaAction"/>.
        /// </summary>
        public const uint DestroyVoxelsInArea = 577548, HealVoxelsInArea = 577549;
        // Travel Point.
        public const uint CreatureArrives = 572991, WalkHere = 572992;
        // Creature spawners.
        public const uint CreatureSpawns = 572997, CreatureDies = 572824, CreatureEntersCombat = 576447, CreatureExitsCombat = 576448,
            CreatureClicked = 51877, CreatureToldToWalk = 576661;
        public const uint SpawnCreature = 572860, DespawnCreature = 573003, FactionAlly = 576439, FactionNeutral = 576438,
            FactionEnemy = 576434, EquipWeapon = 577074, UnequipWeapon = 577075, WalkRoute = 576662, SetMood = 576259,
            SetStance = 576258, PerformEmote = 576261, SayText = 3, PerformEverything = 577048, FocusOnNode = 577067,
            StopFocusing = 577168, DamageCreature = 577068;

        /// <summary>
        /// Combat Node 2940 (28 Jul 2016, P6150-P6161; storytools-695.md §4.4, TASKS 2.7): "Choose the creature this node will
        /// control..." (577162, out; single binding, AddBinding result 4) → a spawner's "...Link this creature to the combat
        /// node." (577163). In: 577242 "...Set the combat tactics on this node's linked creature.", 577213-577216 / 577243 /
        /// 577244 "...Have this node's linked creature perform Ability 1-6." (offered only once a creature is linked, P6151).
        /// Out: 577245 "When the combat tactics on this node activates..." → a spawner's 577218 "...Set this creature's
        /// combat tactics." (the node's row 31, as the Story Node's mood reaches its spawner); spawner 577219
        /// "...Deactivate this creature's combat AI" = Do Nothing.
        /// </summary>
        public const uint CombatChooseCreature = 577162, CombatLinkTarget = 577163, CombatSetTactics = 577242,
            CombatTacticsActivates = 577245, SpawnerSetTactics = 577218, SpawnerDeactivateAi = 577219;

        /// <summary>The six "perform Ability N" actions, N = index + 1.</summary>
        public static readonly uint[] CombatAbilityActions = { 577213, 577214, 577215, 577216, 577243, 577244 };

        /// <summary>
        /// Reward Chests 3003-3008 (0.695; TASKS 3.11, spec-reward-chests.md §5.5): "When this chest is looted..." (577597)
        /// and "...Loot this chest" (577598) [P: storytools-695 §4.15], plus the storage chests' Lock / Unlock sentences
        /// (events 573144 / 573145, actions 573142 / 573143) [I, strong: the server text "PlayerLoot.ChestLocked" 577651
        /// and players' locked reward chests driven by Links, forum 57918 #7]. Listed by id: with 0.695 names, "... Reward
        /// Chest" would otherwise match the storage chests' "Chest" kind (Open / Lock) and never offer the loot sentences.
        /// </summary>
        private static readonly Kind rewardChestKind = new()
        {
            Name = "reward chest",
            Events = new uint[] { RewardChests.LootedEvent, 573144, 573145 },
            Actions = new uint[] { RewardChests.LootAction, 573142, 573143 },
            LockEvents = new uint[] { 573144, 573145 },
            LockActions = new uint[] { 573142, 573143 }
        };

        private static readonly Dictionary<uint, Kind> kindsById = new()
        {
            [RewardChests.CommonProp] = rewardChestKind,
            [RewardChests.StoneProp] = rewardChestKind,
            [RewardChests.MetalProp] = rewardChestKind,
            [RewardChests.GemProp] = rewardChestKind,
            [RewardChests.SuperbProp] = rewardChestKind,
            [RewardChests.LegendaryProp] = rewardChestKind,
            [LogicFilterProp] = new Kind
            {
                Name = "logic filter",
                Events = new[] { Cog1Starts, Cog1Stops, Cog2Starts, Cog2Stops, BothStarted, BothStopped, EitherStarts, EitherStops },
                Actions = new[] { StartCog1, StopCog1, StartCog2, StopCog2, StartBoth, StopBoth, ToggleCog1, ToggleCog2, ToggleBoth }
            },
            [TravelPointProp] = new Kind { Name = "travel point", Events = new[] { CreatureArrives }, Actions = new[] { WalkHere } },
            [StoryNodeProp] = new Kind
            {
                Name = "story node",
                Events = new[] { NodeEverythingActivates, NodeMoodActivates, NodeStanceActivates, NodeEmoteActivates, NodeTextActivates, NodeTextExpires, NodeAccepted, NodeDenied,
                    NodeWeaponVisualsActivates },
                Actions = new[] { ActivateEverything, ActivateMood, ActivateStance, ActivateEmote, ActivateText, ActivateWeaponVisuals }
            },
            [DiceRollProp] = new Kind { Name = "dice roll filter", Events = new[] { DiceWins, DiceLoses }, Actions = new[] { RollDice } },
            [TimerProp] = new Kind
            {
                Name = "timer filter",
                Events = new[] { TimerStarts, TimerPauses, TimerResets, TimerCompletes },
                Actions = new[] { StartTimer, PauseTimer, ResetTimer, PauseAndResetTimer }
            },
            [StartingLocationProp] = new Kind { Name = "starting location", Events = new[] { LuminaryTeleportsHere, LuminaryRespawnsHere } },
            [FocusNodeProp] = new Kind
            {
                Name = "focus node", Events = new[] { FocusActivates, FocusDeactivates }, Actions = new[] { ActivateFocus, DeactivateFocus }
            },
            [DamageNodeProp] = new Kind { Name = "damage node", Events = new[] { DamageActivates }, Actions = new[] { ActivateDamage } },
            [RusticSignProp] = new Kind { Name = "sign", Actions = new[] { SignDisplaysText } },
            // 0.695 story props (TASKS 2.17; texts are the client's, owners from wording, patch notes and help pages:
            // trace/0695/storytools-695.md §4, plan-storytools-next.md Spec 3). Their runtimes come with 2.2 / 2.7 / 2.8 /
            // 2.9 / 2.10 / 2.11; the Combat Node offers its tactics sentences once that runtime exists (P6151).
            [CountingNodeProp] = CountingKind("counting node"),
            [ScoreboardProp] = CountingKind("scoreboard"),
            [RandomLinkFilterProp] = new Kind { Name = "random link filter", Events = new uint[] { 577591 }, Actions = new uint[] { 577593 } },
            [ServerTimeNodeProp] = serverTimeKind,
            [HourNodeProp] = serverTimeKind,
            [RespawnPointProp] = new Kind
            {
                Name = "respawn point", Events = new uint[] { RespawnPointActivates, RespawnPointDeactivates, LuminaryRespawnsHere },
                Actions = new uint[] { ActivateRespawnPoint, DeactivateRespawnPoint }
            },
            [CombatNodeProp] = new Kind
            {
                Name = "combat node", Events = new uint[] { CombatChooseCreature, CombatTacticsActivates },
                Actions = new uint[] { CombatSetTactics }
            },
            // 0.695 site games (2.12, InstancedGames.Rework): the Score Node, the Victory Node and Control Point 1224 (also
            // an IF Gate's tested prop, "Owning Team" row 110). Their actions run in InstancedGames.LinkAction; their events
            // come back through InstancedGames.StoryEvent.
            [InstancedGames.ScoreNodeProp] = new Kind
            {
                Name = "score node", Events = new uint[] { InstancedGames.PlayerScoresEvent, InstancedGames.TeamScoresEvent },
                Actions = new uint[] { InstancedGames.ScorePlayerAction, 577684, 577685, 577686, 577687 }
            },
            [InstancedGames.VictoryNodeProp] = new Kind
            {
                Name = "victory node", Actions = new uint[] { 577688, 577689, 577690, 577691, InstancedGames.VictoryTriggeringTeamAction }
            },
            [1224] = new Kind
            {
                Name = "control point", Events = new uint[] { InstancedGames.ControlPointCapturedEvent },
                Actions = new uint[] { InstancedGames.AttemptControlAction }
            },
            [IfGateProp] = new Kind { Name = "IF gate", Events = new uint[] { IfChooseProp, IfTrue, IfFalse }, Actions = new uint[] { IfCheck } },
            [FjordenBookOpenProp] = new Kind { Name = "book", Actions = new[] { BookDisplaysText } },
            [FjordenBookClosedProp] = new Kind { Name = "book", Actions = new[] { BookDisplaysText } },
            [GoldScrollProp] = new Kind { Name = "scroll", Actions = new[] { ScrollDisplaysText } },
            [ResetNodeProp] = new Kind { Name = "reset node", Actions = new[] { ResetStory } },
            // The Game Table's events "On Game Started" / "On Game Ended" (InstancedGames.GameStartedEvent / GameEndedEvent),
            // raised by the site game through InstancedGames.StoryEvent.
            [AdventureTableProp] = new Kind
            {
                Name = "adventure game", Events = new[] { InstancedGames.GameStartedEvent, InstancedGames.GameEndedEvent },
                Actions = new[] { CompleteAdventure }
            },
            [LinkingAreaProp] = new Kind
            {
                Name = "linking area",
                Events = new[] { LuminaryEnters, LuminaryExits, CreatureEnters, CreatureLeaves, EntityParsed },
                Actions = new[] { DamageCreaturesInArea, DamageAllInArea, DamageLuminariesInArea, ParseArea, DestroyVoxelsInArea, HealVoxelsInArea }
            },
        };

        /// <summary>
        /// Link action of the Fireworks Emitters (props 2949-2970, 0.695; text 577506 "...Launch this firework.", their only
        /// Link sentence): each run launches the burst once (<see cref="PropEffects.Launch"/>). Listed by id so the name
        /// match doesn't take "Fireworks Emitter" for a fire or a toggled emitter.
        /// </summary>
        public const uint LaunchFirework = 577506;

        private static readonly Kind fireworksKind = new() { Name = "fireworks emitter", Actions = new[] { LaunchFirework } };

        /// <summary>Viewers of a firework: players within this distance (the bursts climb 50-80 m and are seen from afar).</summary>
        private const float FireworksRange = 300f;

        /// <summary>Ours: the shortest time between two launches of one emitter, so a looping chain can't flood clients.</summary>
        private static readonly TimeSpan FireworksInterval = TimeSpan.FromSeconds(1);

        private static readonly Dictionary<ulong, DateTime> lastLaunch = new();

        private static readonly Kind spawnerKind = new()
        {
            Name = "creature spawner",
            Events = new[] { CreatureSpawns, CreatureDies, CreatureEntersCombat, CreatureExitsCombat, CreatureClicked, CreatureToldToWalk },
            Actions = new[] { SpawnCreature, DespawnCreature, FactionAlly, FactionNeutral, FactionEnemy, EquipWeapon, UnequipWeapon,
                WalkRoute, SetMood, SetStance, PerformEmote, SayText, PerformEverything, FocusOnNode, StopFocusing, DamageCreature,
                CombatLinkTarget, SpawnerSetTactics, SpawnerDeactivateAi, SetWeaponVisuals }
        };

        private static readonly Dictionary<uint, Kind> kindCache = new();

        /// <summary>
        /// Every other placed prop: only "When a Luminary clicks this object..." (576311), which the 29 Aug 2016 update
        /// gave every prop (P6432; storytools-695.md §4.15). No actions, so it can't be a Link's target.
        /// </summary>
        private static readonly Kind clickOnlyKind = new() { Name = "prop", Events = new[] { ClickedEvent } };

        #endregion

        #region links

        private static readonly List<WorldPropBindingModel> bindings = new();

        #endregion

        #region play mode

        /// <summary>A linkable prop's state while its site is in Play Mode.</summary>
        private class Running
        {
            public ulong Guid;
            public uint PropId;
            public Kind Kind;
            public System.Numerics.Vector3 Position;
            public float Scale = 1f;
            /// <summary>The prop definition's name (a spawner's creature kind is found from it).</summary>
            public string Name = "";
            /// <summary>The owner's name for the prop (PropBase 0x19), "" when none: a spawner's creature is shown by it (6.30).</summary>
            public string CustomName = "";
            public bool On;
            public bool Locked;
            public bool Cog1, Cog2;
            public bool TimerRunning;
            public TimeSpan TimerLeft;
            public DateTime TimerEnds;
            public ulong Creature;
            public DateTime? RespawnAt;
            public bool NodeActive;
            /// <summary>A spawner creature's mood: the Story Node Mood selection it last played (218 calm, 219 angry, 220 happy, 221 sad).</summary>
            public uint Mood = 218;
            /// <summary>
            /// The chain that showed this Story Node's text (its triggering character and creature): "When the text on this
            /// node expires..." runs in it, so P5964's example once the creature has said this text, it says the next
            /// one reaches the same creature through the next node's fallback (TASKS 2.34; [I]: carrying the
            /// chain across the delay is ours).
            /// </summary>
            public Context TextContext;
            /// <summary>
            /// The chain that last started this timer: "When this timer completes..." runs in it (TASKS 2.34; [I] ours, as
            /// <see cref="TextContext"/>; a timer started by nothing in particular completes with no triggering character).
            /// </summary>
            public Context TimerContext;
            /// <summary>Counting Node / Scoreboard: the count and its maximum (EditableProperties 33 / 35, 0-99).</summary>
            public int Count, Max;
            /// <summary>Story Node: when its shown text expires (<see cref="NodeTextExpires"/>), null when none is showing.</summary>
            public DateTime? TextExpiresAt;
            /// <summary>Respawn Point 2701: whether Flee may bring players here (row 103 at Play start; Links 577530 / 577531).</summary>
            public bool Enabled;
            public readonly HashSet<Player> Inside = new();
            /// <summary>Story creatures inside a Linking Area (for its creature enters / leaves events).</summary>
            public readonly HashSet<ulong> CreaturesInside = new();
        }

        /// <summary>
        /// A chain of Links: who or what set it off — a player (switch, area) and/or a creature (spawner events) — and the
        /// nodes met on the way. <see cref="Player"/> / <see cref="Creature"/> are also "the creature in the chain" that
        /// actions work on, and a Link may change them (a spawner's "walk along their route" puts its own creature in,
        /// <c>ctx with { Creature = ... }</c>).
        /// <para>
        /// The <b>triggering character</b> (TASKS 2.34; 11 Oct 2016, P6536: whichever entity started the action; P6537
        /// an NPC walking into a trigger volume → the NPC; P6538 a player clicking an NPC → the player) is
        /// <see cref="TriggerPlayer"/> / <see cref="TriggerCreature"/>: set once from the constructor's player / creature
        /// where the chain starts and copied unchanged by every <c>with</c>, so no Link in between can swap it. Only
        /// "...parse every entity in this area..." starts a sub-chain per entity with that entity as its trigger
        /// (wording, L23). Read by the IF Gate's character checks, the Score Node's "triggering Luminary", Control Point
        /// "Attempt to control", reward chest loot and the Combat Node's ability target.
        /// </para>
        /// </summary>
        private record Context(Player Player, ulong Creature, ulong DamageNode = 0, ulong StoryNode = 0, ulong FocusNode = 0,
            ulong CombatNode = 0)
        {
            /// <summary>The player who kicked the chain off (null when a creature or a timer did).</summary>
            public Player TriggerPlayer { get; init; } = Player;

            /// <summary>The creature that kicked the chain off, when no player did it (P6537); 0 otherwise.</summary>
            public ulong TriggerCreature { get; init; } = Player == null ? Creature : 0;
        }

        private class Site
        {
            public ulong ClaimId;
            public uint Zone;
            public readonly Dictionary<ulong, Running> Props = new();
            /// <summary>
            /// The world clock's hour (0-23) when the Server Time Nodes last looked (<see cref="Update"/>); set at Play
            /// start, so the hour a site starts in does not fire.
            /// </summary>
            public int LastHour;
        }

        private static readonly Dictionary<ulong, Site> sites = new();

        /// <summary>Counting Node actions / events (TASKS 2.2 / 2.3; plan-storytools-next.md Spec 7).</summary>
        private const uint CountUp = 577248, CountDown = 577249, CountToMax = 577250, CountToZero = 577251,
            CountReachedMax = 557290, CountReachedZero = 565055, CountIncreased = 577247, CountDecreased = 577092;

        /// <summary>Random Link Filter: "...Assign potential action..." (its outgoing Links) and "...Trigger Random Action."</summary>
        private const uint RandomPotential = 577591, RandomTrigger = 577593;

        /// <summary>States waiting for the next tick (coalesced: the last value per prop and key goes out).</summary>
        private static readonly Dictionary<(ulong Guid, string Key), (uint Zone, System.Numerics.Vector3 At, uint Value)> pendingStates = new();

        private static readonly HashSet<ulong> pendingResets = new();
        /// <summary>Links followed per chain at most: a loop of Links (A turns on B, B turns on A) stops there.</summary>
        private const int MaxChain = 64;

        /// <summary>
        /// "Announce Emotes in Chat" (Story Node row 24 <c>npc_emote_spam_enabled</c>, text 576504, checkbox, default 0):
        /// the chat line each mood / stance / emote selection prints, the client's own "[*speaker*] ..." emote texts
        /// (the third-person lines its player emotes use; the line for each word is matched by its wording [I, strong]).
        /// Talk (Stop) 253 has no line. [I] Moods and stances are announced too (the player's /sit, /lie, /angry... have
        /// such lines); live's exact choice is not known.
        /// </summary>
        private static readonly Dictionary<uint, uint> AnnounceLines = new()
        {
            // Moods: Calm, Angry, Happy, Sad.
            [218] = 560178, [219] = 560172, [220] = 560174, [221] = 560175,
            // Stances: Standing, Kneeling, Dancing, Sitting, Lying Down, Drunken, Skipping, Sneaking.
            [223] = 560183, [224] = 560180, [246] = 560192, [351] = 572086, [480] = 571885, [250] = 560186, [248] = 560188,
            [251] = 560190,
            // Emotes.
            [455] = 572119, [228] = 560133, [229] = 559358, [230] = 560138, [232] = 576532, [449] = 572094, [231] = 560143,
            [240] = 560163, [451] = 572115, [233] = 560145, [234] = 560148, [817] = 575936, [237] = 560154, [235] = 560150,
            [244] = 559371, [245] = 560170, [238] = 559373, [222] = 560152, [239] = 560160, [452] = 572116, [456] = 572120,
            [241] = 560165, [252] = 560194, [242] = 560168, [217] = 559127, [453] = 572117, [454] = 572118, [450] = 572114,
        };

        private static readonly Dictionary<ulong, Question> questions = new();

        /// <summary>Players on their way to a build site: the site, whether they respawn, and the Respawn Point (2701) they
        /// respawn at (0: the site's Starting Location).</summary>
        private static readonly Dictionary<Player, (ulong ClaimId, bool Respawn, ulong Point)> arriving = new();

        /// <summary>The click-linked props of the sites in Play Mode (asked for every prop streamed to a player).</summary>
        private static readonly HashSet<ulong> clickLinked = new();

        #endregion

        #region packets

        // The ObjectScripting requests (GameScriptingBase 0x111, subs 0x0C-0x16), one method per message (rewrite Phase 4
        // lane L6; until then one Handle(session, request) switch over the sub). Each loads the Links first, as the switch
        // did for every sub; the layouts are in the models (Protocol/Zone/Messages/GameScripting).

        /// <summary>
        /// Subs that change stored Links (AddBinding, RemoveBinding, RemoveAllBindings, RestoreDefaults, RemoveAddBinding)
        /// count against the player's storage limit; a refused one answers "failed".
        /// </summary>
        private static bool MayWrite(Player player, uint sub)
        {
            bool allowed = player.StorageLimiter.TryTake();
            if (!allowed)
                log.Warn($"{player.CharacterName}: Link change (sub 0x{sub:X}) refused: too many too fast.");
            return allowed;
        }

        /// <summary>SupportedObjectsRequest (0x0C): the props the player may link.</summary>
        public static void SupportedObjects(Player player)
        {
            EnsureLoaded();
            SendSupportedObjects(player);
        }

        /// <summary>SupportedEventsRequest (0x0D): the events a prop offers.</summary>
        public static void SupportedEvents(Player player, ulong prop)
        {
            EnsureLoaded();
            Kind kind = KindOfProp(prop);
            player.Send(new ObjectScriptingSupportedEventsResponse
            {
                Prop = prop, Result = kind != null ? ResultOk : ResultFailed, Definitions = ObjectScriptingDefinition.Of(EventsOf(prop))
            });
        }

        /// <summary>SupportedActionsRequest (0x0E): the actions a prop offers.</summary>
        public static void SupportedActions(Player player, ulong prop)
        {
            EnsureLoaded();
            Kind kind = KindOfProp(prop);
            player.Send(new ObjectScriptingSupportedActionsResponse
            {
                Prop = prop, Result = kind != null ? ResultOk : ResultFailed, Definitions = ObjectScriptingDefinition.Of(ActionsOf(prop))
            });
        }

        /// <summary>
        /// SupportedActionsEventsAndDefaultsRequest (0x0F), what the prop menu's Script button sends (Prop.SetupScript
        /// FUN_1435fafc0 → FUN_142f489e0): the menu closed, its name label goes (Props.MenuName.cs); then the prop's actions,
        /// events and (none) default Links.
        /// </summary>
        public static void SupportedActionsEventsAndDefaults(Player player, ulong prop)
        {
            EnsureLoaded();
            Props.HideMenuName(player);
            Kind kind = KindOfProp(prop);
            player.Send(new ObjectScriptingSupportedActionsEventsAndDefaultsResponse
            {
                Prop = prop,
                Result = ResultOk,
                Actions = ObjectScriptingDefinition.Of(ActionsOf(prop)),
                Events = ObjectScriptingDefinition.Of(EventsOf(prop)),
                DefaultCount = 0,                    // default links
            });
            log.Info($"{player.CharacterName} opened Links on prop 0x{prop:X} ({kind?.Name ?? "nothing to link"}).");
        }

        /// <summary>AddBindingRequest (0x10): a new Link.</summary>
        public static void AddBinding(Player player, ulong source, ulong target, uint eventId, uint actionId)
        {
            EnsureLoaded();
            bool allowed = MayWrite(player, GameScriptingSub.AddBindingRequest);
            uint result = allowed ? Add(player, source, eventId, target, actionId) : ResultFailed;
            player.Send(new ObjectScriptingAddBindingResponse { SourceProp = source, TargetProp = target, EventId = eventId, ActionId = actionId, Result = result });
        }

        /// <summary>ListBindingsRequest (0x11): a prop's Links.</summary>
        public static void ListBindings(Player player, ulong prop)
        {
            EnsureLoaded();
            SendLinks(player, prop);
        }

        /// <summary>RemoveBindingRequest (0x12): one Link goes.</summary>
        public static void RemoveBinding(Player player, ulong id)
        {
            EnsureLoaded();
            bool allowed = MayWrite(player, GameScriptingSub.RemoveBindingRequest);
            WorldPropBindingModel link;
            lock (sync)
                link = bindings.FirstOrDefault(b => b.Id == id);
            bool ok = allowed && link != null && Props.CanEdit(player, link.SourceId);
            if (ok)
                Delete(new List<WorldPropBindingModel> { link });
            player.Send(new ObjectScriptingRemoveBindingResponse { LinkId = id, Result = ok ? ResultOk : ResultFailed });
            log.Info($"{player.CharacterName} removed link {id}: {(ok ? "ok" : "refused")}.");
        }

        /// <summary>RemoveAllBindingsRequest (0x13): every Link of the prop goes.</summary>
        public static void RemoveAllBindings(Player player, ulong prop)
        {
            EnsureLoaded();
            bool ok = ClearLinks(player, prop, GameScriptingSub.RemoveAllBindingsRequest);
            player.Send(new ObjectScriptingRemoveAllBindingsResponse { Prop = prop, Result = ok ? ResultOk : ResultFailed });
        }

        /// <summary>RestoreDefaultsRequest (0x14): no default Links here, so the prop's Links are cleared, as for 0x13.</summary>
        public static void RestoreDefaults(Player player, ulong prop)
        {
            EnsureLoaded();
            bool ok = ClearLinks(player, prop, GameScriptingSub.RestoreDefaultsRequest);
            player.Send(new ObjectScriptingRestoreDefaultsResponse { Prop = prop, Result = ok ? ResultOk : ResultFailed });
        }

        /// <summary>Remove all / restore defaults: clears the prop's Links when the player may; true when done.</summary>
        private static bool ClearLinks(Player player, ulong prop, uint sub)
        {
            bool allowed = MayWrite(player, sub);
            bool ok = allowed && Props.CanEdit(player, prop);
            if (ok)
            {
                List<WorldPropBindingModel> gone;
                lock (sync)
                    gone = bindings.Where(b => b.SourceId == prop).ToList();
                Delete(gone);
            }
            return ok;
        }

        /// <summary>PotentialLinkRequest (0x15): may this prop be linked (as a target)? Yes when it has actions and the player may edit it.</summary>
        public static void PotentialLink(Player player, ulong prop)
        {
            EnsureLoaded();
            bool ok = KindOfProp(prop) != null && Props.CanEdit(player, prop);
            player.Send(new ObjectScriptingPotentialLinkResponse { Prop = prop, Result = ok ? ResultOk : ResultFailed });
        }

        /// <summary>RemoveAddBindingRequest (0x16): one Link replaced by another.</summary>
        public static void RemoveAddBinding(Player player, ulong id, ulong source, ulong target, uint eventId, uint actionId)
        {
            EnsureLoaded();
            bool allowed = MayWrite(player, GameScriptingSub.RemoveAddBindingRequest);
            WorldPropBindingModel old;
            lock (sync)
                old = bindings.FirstOrDefault(b => b.Id == id);
            // Until 2026-10-26 the old Link was deleted first and stayed deleted when the new one was refused,
            // while the client (FUN_142fef9b0, result ≠ 0) kept showing it (trace/0695/rebase-695.md G1).
            uint result;
            if (!allowed)
                result = ResultFailed;
            else if (old == null || !Props.CanEdit(player, old.SourceId))
                result = RemoveAddRemoveFailed;
            else
                result = ReplaceLink(bindings, sync, old, () => Add(player, source, eventId, target, actionId),
                    gone => Save(c => c.WorldPropBinding.RemoveRange(c.WorldPropBinding.Where(b => b.Id == gone.Id))));
            player.Send(new ObjectScriptingRemoveAddBindingResponse
            {
                LinkId = id, SourceProp = source, TargetProp = target, EventId = eventId, ActionId = actionId, Result = result
            });
        }

        /// <summary>
        /// Any other sub (the replies 1-11 a client might send, unknown ones): logged, not answered. <paramref name="request"/>
        /// is the handler's "sub 0x.. : body bytes" text.
        /// </summary>
        public static void Unhandled(Player player, string request)
        {
            EnsureLoaded();
            log.Info($"{player.CharacterName}: object scripting {request}");
        }

        #endregion
    }
}
