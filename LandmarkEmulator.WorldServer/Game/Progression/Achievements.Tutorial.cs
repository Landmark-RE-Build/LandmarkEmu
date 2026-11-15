namespace LandmarkEmulator.WorldServer.Game.Progression
{
    /// <summary>
    /// The three advanced tutorial goals the wiki lists but the Feb 2017 AchievementInitialize capture lacks (TASKS 6.57,
    /// OPEN-LEADS L42, trace/0695/goals-audit-695.md "Tutorial goals built from the wiki"): Getting Crafty, Building Block
    /// Basics and Modular Thinking. Evidence: <b>[P]</b> client text / table / decompile / capture pattern, <b>[W]</b> wiki
    /// page, <b>[N]</b> patch note or developer post, <b>[I]</b> inferred.
    ///
    /// <para><b>Where they sit.</b> Three more advanced tutorial goals about crafting and the block building tools were
    /// added, of which only the first could be completed at first (26 Apr 2016, P4787); Building Block Basics is
    /// followed by Modular Thinking (29 Apr, P4994), the last building tutorial (dev post, forum 57063) [N]: Getting
    /// Crafty → Building Block Basics → Modular Thinking. They follow 685 Becoming a
    /// Luminary, the last goal of the captured chain [I]: the captured Getting Started records carry their predecessor in
    /// the record's 7th u32 of the 10 after the points field (477 → 478, 478 → 480, 685 → 477; no other record uses
    /// it) [P], and the captured player had not finished 685 (objective 1319 still active), which is why the goals after
    /// it are not in the capture (a goal arrives only once the one before it is complete, as the tiers do,
    /// Achievements.Tiers.cs) [I]. So each is sent with AchievementAdd when the one before it completes, its record names
    /// that one as predecessor, and the Getting Started tracker moves on to it (<see cref="GettingStarted"/>).</para>
    ///
    /// <para><b>Records</b> (data/definitions/achievements/tutorial.json since step S5 of the rework). Made from 471 Your Home Is Your Castle (same layout, subcategory 235 Getting Started,
    /// tutorial quality 7, bundle id 1051 like every captured Getting Started record) [P], with: ids of ours that no
    /// client table or capture uses (achievements 9001-9003, objectives 9011-9037: the capture's achievements end at
    /// 1490 and its objectives at 2209, Recipes.TRACKER / VISIBILITY ids end at 1584); the client's own name, description
    /// and objective texts (576237-576292, 577049; in both 0.589 and 0.695) [P]; counts and the 30 Lumens / 5 Luminary
    /// Score reward from the wiki pages [W]; sort indices 1006-1008 after the captured 1001-1005 [I]; icons of the
    /// matching captured goals (649 That's So Metal, 512 Who Makes the World?, 530 Building Better Worlds) [I].</para>
    ///
    /// <para><b>Steps.</b> The objectives come one at a time, in order (ObjectiveActivated when the one before is done):
    /// Swapping the selection and paint steps of Building Block Basics (11 May 2016, P5324) only means something if the
    /// order matters, and a player describes Modular Thinking as steps that follow one another (forum 57064 #138)
    /// [N→I]. The order: Getting Crafty as the wiki lists it; Building Block Basics in text order
    /// with selection before paint (P5324); Modular Thinking in text order with the final-pass Entry step (577049, which
    /// replaced the doorway copy 576286 / "select Paste with Interior Empty Space" 576290 that the wiki no longer lists)
    /// in the doorway's place, and Redo right after Undo (a new edit clears the redo list) [I].</para>
    ///
    /// <para><b>Rewards.</b> 30 Lumens and 5 points each [W]. The wiki's reward lists leave out designs (471 shows only
    /// Lumens there, the capture gives 13 castle designs), so: Building Block Basics also gives the 8 Modular Castle
    /// design items with a client file (4098-4105) — Modular Thinking asks the player to place the Modular Castle Long
    /// Room, Window and Entry, so they must come before it, and the wipe took the Modular Castle designs from every
    /// player so the tutorial could hand them out as intended (7 Jun 2016, P5750) [I,
    /// OPEN-LEADS U-DC3]; Modular Thinking gives the Architecture Tools: an updated set is its reward (25 May, P5544),
    /// two designs of odd / even nested arcs for finishing it, and the planned set of odd / even nested arcs and
    /// arches, angled lines and columns (Domino, forum 57063 #1 / #34) [N] = items 4358 / 4359 Architecture
    /// Tools - Even / Odd Radius Arcs, 4391 / 4392 Even / Odd Radius Arches, 1742 Angled Lines, 4393 Pillars [P names].</para>
    /// </summary>
    public static partial class Achievements
    {
        /// <summary>Our ids for the three goals (no capture / client table uses 9001-9003).</summary>
        public const uint GettingCrafty = 9001, BuildingBlockBasics = 9002, ModularThinking = 9003;

        /// <summary>Getting Crafty's objectives (texts 576246, 576247, 576256, 576249, 576250).</summary>
        private const uint PlaceReplicator = 9011, CraftCutPlainWood = 9012, CraftFarseerPick = 9013,
            CraftSmeltedCopper = 9014, CraftCutAgate = 9015;

        /// <summary>Building Block Basics' objectives (texts 576275-576284).</summary>
        private const uint OpenBlocksTab = 9021, UseAddTool = 9022, PlaceBlocks = 9023, UseDeleteTool = 9024,
            DeleteBlocks = 9025, UseSelectionTool = 9026, PaintSelection = 9027, CopyBlocks = 9028, PasteBlocks = 9029;

        /// <summary>Modular Thinking's objectives (texts 576285, 577049, 576287, 576292, 576288, 576289, 576291).</summary>
        private const uint PlaceLongRoom = 9031, PasteEntry = 9032, UndoBuild = 9033, RedoBuild = 9034,
            WindowSurroundingAir = 9035, WindowInteriorAir = 9036, WindowAsDelete = 9037;

        /// <summary>One goal: texts, predecessor, icon, sort index, steps (objective id, text, count) and reward items.</summary>
        private sealed record TutorialGoal(uint Id, uint NameText, uint DescriptionText, uint After, uint Icon, uint Sort,
            (uint Id, uint Text, uint Required)[] Steps, uint[] Items);

        /// <summary>
        /// The three goals (data/definitions/progression/tutorial-goals.json, <see cref="Defs.TutorialGoals"/>; until step
        /// S6 of the rework a table here), read once per definition snapshot.
        /// </summary>
        private static TutorialGoal[] TutorialGoals => DefinitionStore.Derived("L4.Achievements.TutorialGoals", () => Defs.TutorialGoals.InOrder
            .Select(g => new TutorialGoal(g.Id, g.NameText, g.DescriptionText, g.After, g.Icon, g.Sort,
                g.Steps.Select(st => (st.Id, st.Text, st.Required)).ToArray(), g.Items.ToArray()))
            .ToArray());

        private static Dictionary<uint, TutorialGoal> TutorialGoalsById
            => DefinitionStore.Derived("L4.Achievements.TutorialGoalsById", () => TutorialGoals.ToDictionary(g => g.Id));

        /// <summary>The goal that unlocks one of the three, or 0 for any other goal.</summary>
        private static uint TutorialPredecessor(uint id) => TutorialGoalsById.TryGetValue(id, out TutorialGoal g) ? g.After : 0;

        /// <summary>Goals whose objectives come one at a time, in order.</summary>
        private static bool IsStepGoal(uint id) => TutorialGoalsById.ContainsKey(id);

        /// <summary>
        /// A step goal: activates its first objective that isn't done, unless one is already active (call under
        /// <see cref="sync"/>). Sends ObjectiveActivated when <paramref name="notify"/> is set; at zone-in the record carries
        /// the state instead.
        /// </summary>
        private static void ActivateNextStep(ulong character, Achievement a, List<CharacterObjectiveModel> saves, Player notify)
        {
            foreach (Objective o in a.Objectives)
            {
                byte state = StateOf(character, o, a).State;
                if (state == 2)
                    continue;
                if (state == 1)
                    return;
                Set(character, a, o, 1, 0, saves);
                notify?.Send(Activated(a, o));
                return;
            }
        }

        /// <summary>
        /// Zone-in (under <see cref="sync"/>): a step goal the character has (its predecessor complete) with no active step —
        /// e.g. 685 was completed before these goals existed — gets its next step active.
        /// </summary>
        private static void CatchUpSteps(ulong character, List<CharacterObjectiveModel> saves)
        {
            foreach (TutorialGoal goal in TutorialGoals)
                if (achievements.TryGetValue(goal.Id, out Achievement a) && IsAvailable(character, a) && !IsComplete(character, a))
                    ActivateNextStep(character, a, saves, null);
        }

        private static string TextOf(uint id) => LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(id)?.Trim() ?? "";

        // ---- Hooks (each names what the server sees and its evidence) -------------------------------------------------

        /// <summary>
        /// UI events (UiBase 0x17, Ui.UIEventTriggered from the Flash UI, re/out/ui_events.txt) [P]: 12 Build Mode's Blocks
        /// tab (BuildModeWidget.switchView BUILD_VIEW; Designs 9, Tint 10, Props 11 are the other tabs, Props being
        /// [Shift-2] in 1305's text); 17 / 18 / 19 the Fine Tuning window (TweakMode.swf) confirmed with Paste Air
        /// (Voxel.SetShouldPasteAir 2) / Interior Air (3) / Remove Voxels selected — the client fires these only there,
        /// and they match the three Window steps, so live most likely counted those steps by them [I]. The event does not
        /// name the design; the paste itself (<see cref="Pasted"/>) counts too when it is the Window.
        /// </summary>
        private static void TutorialUiEvent(Player session, uint eventId)
        {
            switch (eventId)
            {
                case 12: Progress(session, OpenBlocksTab); break;
                case 17: Progress(session, WindowSurroundingAir); break;
                case 18: Progress(session, WindowInteriorAir); break;
                case 19: Progress(session, WindowAsDelete); break;
            }
        }

        /// <summary>
        /// ToolPacketActivate (ToolBase 0x117 sub 1, Building.Tools.cs) [P]: ToolTypes 10 StampBrush = the Add Tool [1],
        /// 6 SubtractiveBrush = the Delete (Remove) Tool [2], 2 Selection = the Selection Tool [3]. "…to select some blocks
        /// on your site" is not checked: selecting sends nothing until a copy [P], so the switch counts [I].
        /// </summary>
        public static void ToolActivated(Player session, uint tool)
        {
            switch (tool)
            {
                case 10: Progress(session, UseAddTool); break;
                case 6: Progress(session, UseDeleteTool); break;
                case 2: Progress(session, UseSelectionTool); break;
            }
        }

        /// <summary>
        /// An applied build edit (VoxelConstructionApplyDiffRequest, Building.ApplyDiff). Operation kind 6 is set only by the Paint cursor's
        /// apply (FUN_1436d5480, next to VoxelPaintCursor's vtable methods → FUN_1430b9560 sets request +0xe0 = 6), which
        /// paints the cursor's selection volume [P kind, I class]; the Paint tool being the active tool counts too.
        /// </summary>
        public static void BuildEdit(Player session, uint kind)
        {
            if (kind == 6 || Building.ActiveTool(session) == Building.ToolType.PaintBrush)
                Progress(session, PaintSelection);
        }

        /// <summary>A successful undo / redo (VoxelConstruction sub 3 {u32 0 undo / 1 redo}, Building.UndoRedo) [P].</summary>
        public static void UndoRedone(Player session, bool redo) => Progress(session, redo ? RedoBuild : UndoBuild);

        /// <summary>A copy with something in it (ClientSelectionAreaRequest action 0, BuildingClipboard.Copy) [P].</summary>
        public static void Copied(Player session) => Progress(session, CopyBlocks);

        /// <summary>
        /// A successful on-grid paste (ClientSelectionAreaRequest action 4, BuildingClipboard.Paste) [P]: the clipboard
        /// (no design) for "Paste [Ctrl-V] the blocks you copied"; a design by its shown name — Modular Castle Long Room
        /// (574304), Modular Castle Entry (574310), and Modular Castle Window (574311) with the request's paste mode (u32
        /// after the block list, cursor +0x2c8: 2 Paste Air = with surrounding empty space, 3 Paste Interior Air) or its
        /// "Remove voxels" flag (u8 after it, cursor +0x2c4 = Paste as Delete; writer FUN_1430b96a0, request constructor
        /// FUN_1430b3990 +0x148 / +0x14c; modes from the Fine Tuning menu FUN_1436b14b0, trace/0695/ruin-stamping.md §1.2).
        /// Off-grid pastes (0xF4 sub 5 OffGridPasteClientRequest, same paste mode / Remove-voxels arguments from the cursor)
        /// report here too (Building.OffGridPaste).
        /// </summary>
        public static void Pasted(Player session, string designName, uint mode, bool asDelete)
        {
            if (string.IsNullOrEmpty(designName))
            {
                Progress(session, PasteBlocks);
                return;
            }
            if (designName.Equals(TextOf(574304), StringComparison.OrdinalIgnoreCase))
                Progress(session, PlaceLongRoom);
            else if (designName.Equals(TextOf(574310), StringComparison.OrdinalIgnoreCase))
                Progress(session, PasteEntry);
            else if (designName.Equals(TextOf(574311), StringComparison.OrdinalIgnoreCase))
            {
                if (asDelete)
                    Progress(session, WindowAsDelete);
                else if (mode == 2)
                    Progress(session, WindowSurroundingAir);
                else if (mode == 3)
                    Progress(session, WindowInteriorAir);
            }
        }

        /// <summary>A prop placed: a Replicator (crafting station 53, its props found by name, CraftingStations) [P].</summary>
        private static void TutorialPropPlaced(Player session, uint propId)
        {
            if (CraftingStations.StationForProp(propId) == 53)
                Progress(session, PlaceReplicator);
        }

        /// <summary>
        /// A craft finished (Crafting.Update) [P], <paramref name="crafts"/> times: Cut Plain Wood, Farseer Pick, Smelted
        /// Copper, Cut Agate by item name. The counts are crafts, not items: one Smelted Copper craft makes 150 (Recipes 38),
        /// so "Craft Smelted Copper (3)" can only mean three crafts [I].
        /// </summary>
        private static void TutorialCrafted(Player session, uint item, uint crafts)
        {
            switch (ItemName(item).Trim())
            {
                case "Cut Plain Wood": Progress(session, CraftCutPlainWood, crafts); break;
                case "Farseer Pick": Progress(session, CraftFarseerPick, crafts); break;
                case "Smelted Copper": Progress(session, CraftSmeltedCopper, crafts); break;
                case "Cut Agate": Progress(session, CraftCutAgate, crafts); break;
            }
        }
    }
}
