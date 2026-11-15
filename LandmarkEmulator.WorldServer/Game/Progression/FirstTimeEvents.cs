namespace LandmarkEmulator.WorldServer.Game.Progression
{
    /// <summary>
    /// First-time events: the one-off help pages a player sees the first time they open the inventory, equip a pick,
    /// visit the mailbox... (FirstTimeEvents.txt names them; the pages are the client's HelpPages/*_FTE.html).
    ///
    /// Client side (ClientFirstTimeEventManager at ClientPcData +0x75088): a byte "enabled", then the set of events
    /// already seen (+0x75090). Both come in SendSelfToClient (SendFirstTimeEvents, FirstTimeEventsSeen).
    /// FirstTimeEventBase 0x6D, u8 sub:
    ///   client → 1 TriggerRequest, 3 ClearRequest, 4 EnablePacket: the models <see cref="FirstTimeEventTriggerRequest"/>,
    ///            <see cref="FirstTimeEventClearRequest"/>, <see cref="FirstTimeEventEnable"/> (LandmarkEmulator.Protocol,
    ///            Zone/Messages/FirstTimeEvent/) carry their layouts.
    ///   server → 5 ScriptPacket {string function, string params, u32 event, bool clear} (FUN_14357f000 / FUN_143580670):
    ///            runs the Lua function with the comma-separated params ("Table.Method" calls Table:Method), then marks
    ///            the event seen (clear = false) or unseen (FUN_1435802c0). While loading the client queues it.
    ///   server → 2 StatePacket {u32 event, bool clear}: only marks; clear with event -1 forgets every event.
    ///            The models <see cref="FirstTimeEventScript"/> and <see cref="FirstTimeEventState"/> carry both layouts.
    /// The page opens through the client's own ShowHelpWindow(size, page, position) (Scripts/global.lua).
    ///
    /// Most events are noticed by the server: UI events the Flash windows report (UIEventTriggered, see
    /// <see cref="Achievements.UiEvent"/>), equipping a pick or axe, the first wear on gear. Seen events are kept as
    /// <see cref="Unlocks.FirstTimeEventSeen"/>; <see cref="Unlocks.FirstTimeEventsOff"/> records a player who turned
    /// them off.
    /// </summary>
    public static partial class FirstTimeEvents
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>Event ids (FirstTimeEvents.txt).</summary>
        public const uint GrapplingHookRecipe = 8, PulverizerRecipe = 9, CombatPrototypePopup = 10, BuildModeHelp = 11,
            TeleportMenuHelp = 12, TintsTabHelp = 13, BlocksTabHelp = 14, PropsTabHelp = 15, EquipAxe = 16, EquipPick = 17,
            RepairOpen = 18, ClaimPermissions = 19, FirstWear = 21, FriendList = 22, Journal = 23, GuildWindow = 24,
            InventoryOpen = 25, InventoryOverflow = 26, Mailbox = 27, DailyGoals = 34, TweakMode = 35,
            AppearancePurchase = 43, MeshTabHelp = 48;

        /// <summary>
        /// Chaos Cavern events (FirstTimeEvents.txt 36 ChaosCavern, 37 Outpost, 38 LostCrystal; P5732, 7 Jun 2016: first-time
        /// help for Chaos Caverns, Outposts and Lost Crystals; audit-outposts-695.md F7): shown on arriving in a cavern, on
        /// coming near an outpost (where its name shows) and on the first use of a Lost Crystal.
        /// </summary>
        public const uint ChaosCavern = 36, Outpost = 37, LostCrystal = 38;

        /// <summary>
        /// Story-tool event ids (FirstTimeEvents.txt rows ScriptObj*): 28 Logic, 29 Path (Travel Point), 30 Probability
        /// (0.589 "ScriptObjRandom"; in 0.695 row 30 is renamed and the Probability Filter has its own row 46), 32 Text
        /// (Story Node), 33 Timer, 39 Damage, 40 Focus, 41 Reset; 0.695 only: 44 Respawn, 45 Combat, 46 Probability,
        /// 47 Server Time.
        /// </summary>
        public const uint ScriptObjLogic = 28, ScriptObjPath = 29, ScriptObjRandom589 = 30, ScriptObjText = 32,
            ScriptObjTimer = 33, ScriptObjDamage = 39, ScriptObjFocus = 40, ScriptObjReset = 41, ScriptObjRespawn = 44,
            ScriptObjCombat = 45, ScriptObjProbability = 46, ScriptObjServerTime = 47;

        /// <summary>
        /// The help page each event shows (HelpPages/&lt;page&gt;.html) and where (data/definitions/progression/
        /// first-time-help-pages.json, <see cref="Defs.FirstTimeHelpPages"/>, whose meta gives the sizes, the positions
        /// and why each page opens where it does; until step S6 of the rework a table here), read once per definition
        /// snapshot. Events without a page (the recipe and combat-prototype timers) are only marked seen.
        /// </summary>
        private static Dictionary<uint, (string Page, string Position, string Size)> pages
            => DefinitionStore.Derived("L4.FirstTimeEvents.pages", () => Defs.FirstTimeHelpPages.InOrder
                .ToDictionary(p => p.Id, p => (p.Page, p.Position, p.Size)));

        /// <summary>
        /// Story-tool prop id → its first-time event (StoryTools prop ids). 0.695 Probability is 46 (0.589 used row 30, and
        /// had no Respawn Location, Combat Node or Server Time Node).
        /// </summary>
        private static readonly Dictionary<uint, uint> propEvents = new()
        {
            [StoryTools.LogicFilterProp] = ScriptObjLogic,          // 2325
            [StoryTools.TravelPointProp] = ScriptObjPath,           // 2330
            [StoryTools.DiceRollProp] = ScriptObjProbability,       // 2345
            [StoryTools.StoryNodeProp] = ScriptObjText,             // 2344
            [StoryTools.TimerProp] = ScriptObjTimer,                // 2367
            [StoryTools.DamageNodeProp] = ScriptObjDamage,          // 2899
            [StoryTools.FocusNodeProp] = ScriptObjFocus,            // 2898
            [StoryTools.ResetNodeProp] = ScriptObjReset,            // 2900
            [StoryTools.RespawnPointProp] = ScriptObjRespawn,       // 2701
            [StoryTools.CombatNodeProp] = ScriptObjCombat,          // 2940
            [StoryTools.ServerTimeNodeProp] = ScriptObjServerTime,  // 2659
        };

        /// <summary>
        /// UI event (Ui.UIEventTriggered, re/out/ui_events.txt) → first-time event: 2 Build Mode opened, 4 Travel menu,
        /// 10/11/12 Build Mode Tint/Prop/Build tabs, 20 repair station, 21 claim Permissions tab, 23 contacts, 24 journal,
        /// 25 guild, 26 inventory, 27 its Overflow tab, 28 inbox, 30 the journal's Daily Goals category, 31 Tweak Mode;
        /// 0.695: 33 the Crimson Parlor's unlock / purchase buttons (BarberShopWidget.as 401, 410), 34 Build Mode's Mesh
        /// tab (BuildModeWidget.as 337).
        /// </summary>
        private static readonly Dictionary<uint, uint> uiEvents = new()
        {
            [2] = BuildModeHelp, [4] = TeleportMenuHelp, [10] = TintsTabHelp, [11] = PropsTabHelp, [12] = BlocksTabHelp,
            [20] = RepairOpen, [21] = ClaimPermissions, [23] = FriendList, [24] = Journal, [25] = GuildWindow,
            [26] = InventoryOpen, [27] = InventoryOverflow, [28] = Mailbox, [30] = DailyGoals, [31] = TweakMode,
            [33] = AppearancePurchase, [34] = MeshTabHelp
        };

        /// <summary>SendSelfToClient: is the client's first-time event manager on?</summary>
        public static bool Enabled(ulong characterId) => !Unlocks.Values(characterId, Unlocks.FirstTimeEventsOff).Any();

        /// <summary>SendSelfToClient: the events this character has seen.</summary>
        public static List<uint> Seen(ulong characterId) => Unlocks.Values(characterId, Unlocks.FirstTimeEventSeen);

        /// <summary>The client reported a UI event: show its first-time help if it has one.</summary>
        public static void UiEvent(Player session, uint uiEvent)
        {
            if (uiEvents.TryGetValue(uiEvent, out uint id))
                Trigger(session, id);
        }

        /// <summary>A tool was equipped: the pick and axe help pages.</summary>
        public static void Equipped(Player session, uint itemDefinitionId)
        {
            var abilities = Inventory.ItemDefinitionManager.Get(itemDefinitionId)?.Abilities;
            if (abilities == null)
                return;
            if (abilities.Any(a => Abilities.MiningAbilities.Contains(a.AbilityId)))
                Trigger(session, EquipPick);
            else if (abilities.Any(a => Abilities.LoggingAbilities.Contains(a.AbilityId)))
                Trigger(session, EquipAxe);
        }

        /// <summary>
        /// A prop was placed for the first time (Props.Save, next to Achievements.PropPlaced): a story tool shows its help
        /// page once (trace/0695/plan-storytools-next.md Spec 2, TASKS 2.27).
        /// <b>Inferred</b>: the moment. The 0.695 client has the events (FirstTimeEvents.txt 28-47) and pages
        /// (HelpPages/ScriptObj_*_FTE.html) but no caller of its own — no UIEventTriggered for them in the 0.695 Flash
        /// (re/as3_695) and no ClientTimerDefinitions timer — so the live server triggered them; first placement is the
        /// natural point and is kept as an open lead (L23).
        /// </summary>
        public static void PropPlaced(Player session, uint propId)
        {
            if (!propEvents.TryGetValue(propId, out uint id))
                return;
            Trigger(session, id);
        }

        /// <summary>
        /// Shows a first-time event once: the help page (if it has one) and the client's "seen" mark, both in one
        /// ScriptPacket; the seen set is saved. Nothing happens when already seen or the player turned them off.
        /// </summary>
        public static void Trigger(Player session, uint id)
        {
            if (!Enabled(session.PlayerGuid) || !Unlocks.Add(session, Unlocks.FirstTimeEventSeen, id))
                return;
            if (pages.TryGetValue(id, out var page))
                session.Send(new FirstTimeEventScript
                {
                    Function = "ShowHelpWindow", Parameters = $"{page.Size},{page.Page},{page.Position}", Event = id, Clear = false,
                });
            else
                session.Send(new FirstTimeEventState { Event = id, Clear = false });
            log.Debug($"{session.CharacterName}: first-time event {id} ({page.Page ?? "no page"}).");
        }

        /// <summary>
        /// The client's debug ClearRequest: forgets one event, or every event (<see cref="FirstTimeEventClearRequest.All"/>),
        /// and tells the client (StatePacket, clear = true).
        /// </summary>
        public static void Clear(Player player, uint id)
        {
            Player session = player;
            if (id == FirstTimeEventClearRequest.All)
                Unlocks.Clear(session, Unlocks.FirstTimeEventSeen);
            else
                Unlocks.Replace(session, Unlocks.FirstTimeEventSeen, Seen(session.PlayerGuid).Where(e => e != id));
            session.Send(new FirstTimeEventState { Event = id, Clear = true });
        }

        /// <summary>The client's debug EnablePacket: turns the player's first-time events on or off.</summary>
        public static void Enable(Player player, bool enabled)
        {
            Player session = player;
            if (enabled)
                Unlocks.Clear(session, Unlocks.FirstTimeEventsOff);
            else
                Unlocks.Set(session, Unlocks.FirstTimeEventsOff, 1);
        }
    }
}
