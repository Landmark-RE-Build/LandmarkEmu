// StoryTools.PropState.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// Prop state shown by the 0.695 client (UpdatePropInteractionState): Logic Filter lights and Counting Node / Scoreboard
// numbers, queued per prop and key and flushed once per tick to the viewers, the Edit Mode count, a prop setting
// change, and a prop's state for a player it is streamed to.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        // ---- Prop state shown by the 0.695 client (TASKS 2.19) ---------------------------------------------------------

        /// <summary>
        /// Logic Filter lights: EditableProperties 107 / 108 (script_logic_gate_a blue, _b yellow). The 0.695 client shows a
        /// prop setting's state from UpdatePropInteractionState type 2 {u64 prop, u32 2, i32 key hash, u32 value, u32 -1,
        /// u64 0, u32 0, u32 0, u8 0}: FUN_1430ac970 → ClientPropSettingBehavior → FUN_1434777a0 passes the value to
        /// FUN_1430aa110 (light on when non-zero) (trace/0695/plan-storytools-next.md §0.3, Spec 5).
        /// </summary>
        public const string LogicGateA = "script_logic_gate_a", LogicGateB = "script_logic_gate_b";

        /// <summary>Counting Node / Scoreboard rows 33 (Starting Count; also the shown count's state key) and 35 (Max).</summary>
        public const string CounterCurrent = "prop_component_counter_current", CounterMax = "prop_component_counter_max";

        /// <summary>Viewers of a prop's state: players within this distance (ours).</summary>
        private const float StateRange = 100f;

        private static void QueueState(Site site, Running r, string key, uint value) => QueueState(site.Zone, r.Position, r.Guid, key, value);

        private static void QueueState(uint zone, System.Numerics.Vector3 at, ulong guid, string key, uint value)
        {
            lock (sync)
                pendingStates[(guid, key)] = (zone, at, value);
        }

        /// <summary>
        /// A Counting Node / Scoreboard's number outside Play Mode: its Starting Count (row 33) within its Max Count (row
        /// 35). [I] (storytools-695.md §6.7; L20): what the disc shows in Edit Mode is not stated; the Starting Count lets
        /// the builder see the number the story will start from, and is what §6.7 sends on leaving Play Mode.
        /// </summary>
        private static uint EditCount(ulong guid)
            => (uint)Math.Clamp((int)PropSettings.Get(guid, CounterCurrent), 0, Math.Clamp((int)PropSettings.Get(guid, CounterMax), 0, 99));

        /// <summary>
        /// A prop's setting changed in its window (PropSettings.Change) or by dev "propset": a Counting Node / Scoreboard
        /// whose site is not playing shows its new Starting Count (TASKS 2.19). In Play Mode the running count stays as it
        /// is (settings are read at the next Play start).
        /// </summary>
        public static void SettingChanged(ulong guid, string key)
        {
            // A Respawn Point's "Enabled" box: its enabled / disabled look (P6178; Props.RespawnLookChanged).
            if (key == PropSettings.RespawnPointEnabled)
            {
                Props.RespawnLookChanged(guid);
                return;
            }
            if (key is not (CounterCurrent or CounterMax) || SiteOf(guid) != null || Props.Find(guid) is not Props.PlacedProp p
                || p.PropId is not (CountingNodeProp or ScoreboardProp))
                return;
            QueueState(p.Zone, new System.Numerics.Vector3(p.Spawn.Position.X, p.Spawn.Position.Y, p.Spawn.Position.Z), guid,
                CounterCurrent, EditCount(guid));
        }

        /// <summary>
        /// A prop setting's state as the client shows it: <see cref="UpdatePropInteractionState"/> behaviour 2 (setting),
        /// the setting's key hash, the value, previous -1, no numbers or strings.
        /// </summary>
        private static UpdatePropInteractionState State(ulong guid, string key, uint value) => new()
        {
            Prop = guid,
            Behaviour = UpdatePropInteractionState.Setting,
            Key = PropSettings.KeyHash(key),
            Value = value,
            Previous = uint.MaxValue,
        };

        /// <summary>Sends the queued states, one packet per prop and key for all its viewers.</summary>
        private static void FlushStates()
        {
            List<KeyValuePair<(ulong Guid, string Key), (uint Zone, System.Numerics.Vector3 At, uint Value)>> due;
            lock (sync)
            {
                if (pendingStates.Count == 0)
                    return;
                due = pendingStates.ToList();
                pendingStates.Clear();
            }
            foreach (var ((guid, key), (zone, at, value)) in due)
            {
                // A Counting Node / Logic Filter is not in the world while its site plays (Props.PlayModeVisibility.cs):
                // its states go to nobody then (bandwidth); it gets its state again when it is spawned (SendStateTo).
                Props.PlayModeSight sight = Props.SightOf(guid);
                if (sight == Props.PlayModeSight.Nobody)
                    continue;
                ZonePacket packet = ZonePacket.Of(State(guid, key, value));
                foreach (Player p in PlayerManager.InZone(zone))
                    if (p.RezoneTarget == null && System.Numerics.Vector3.Distance(p.Position, at) <= StateRange
                        && Props.Sees(p, sight))
                        p.Send(packet);
            }
        }

        /// <summary>
        /// An on/off prop's state while its site is in Play Mode (Links may have switched it), or null when its site is
        /// not playing — the prop's own Disabled flag (PropBase SetPropEnable) holds then. Read by the moving platform
        /// (Props.Platforms: linking and triggering work with the Moving Platform, P2668).
        /// </summary>
        public static bool? PlayModeOn(ulong guid)
        {
            lock (sync)
                foreach (Site s in sites.Values)
                    if (s.Props.TryGetValue(guid, out Running r))
                        return r.On;
            return null;
        }

        /// <summary>A prop came into a player's view: its current story state (Logic Filter lights in Play Mode).</summary>
        public static void SendStateTo(Player session, ulong guid)
        {
            Running r = null;
            lock (sync)
                foreach (Site s in sites.Values)
                    if (s.Props.TryGetValue(guid, out r))
                        break;
            if (r == null)
            {
                // Not playing: a Counting Node / Scoreboard still shows its number (its Starting Count, [I] L20); a Logic
                // Filter shows its lights off, the client's own look without a state, so nothing is sent for it.
                if (Props.Find(guid) is Props.PlacedProp p && p.PropId is CountingNodeProp or ScoreboardProp)
                    session.Send(State(guid, CounterCurrent, EditCount(guid)));
                return;
            }
            if (r.PropId is CountingNodeProp or ScoreboardProp)
            {
                session.Send(State(guid, CounterCurrent, (uint)r.Count));
                return;
            }
            // What Links switched while the site plays (ShowOn), for a player the prop is streamed to now (prop streaming,
            // Props.Stream.cs, or after a re-zone): a door / gate / lever a Link opened plays its open move (the spawn
            // shows the closed one), a light a Link switched gets its effect as the Link left it (the spawn shows it as
            // built, Props.SendSpawns: on unless switched off with SetPropEnable).
            if (PropAnimations.SetFor(r.PropId) != 0)
            {
                if (r.On)
                    PropAnimations.Send(session, r.PropId, guid, PropAnimations.Open);
            }
            else if (PropEffects.HasEffect(r.PropId) && Props.Find(guid) is Props.PlacedProp built && r.On == built.Disabled)
                PropEffects.Send(session, r.PropId, guid, r.On);
            if (r.PropId != LogicFilterProp)
                return;
            session.Send(State(guid, LogicGateA, r.Cog1 ? 1u : 0u));
            session.Send(State(guid, LogicGateB, r.Cog2 ? 1u : 0u));
        }
    }
}
