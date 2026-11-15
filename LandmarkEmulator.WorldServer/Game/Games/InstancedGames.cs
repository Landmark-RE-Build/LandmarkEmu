namespace LandmarkEmulator.WorldServer.Game.Games
{
    /// <summary>
    /// Site games (instanced games): a Game Table placed on a build site makes the site host a game of its rule set
    /// (IgRuleSetPlacementProps: prop 1346 Deathmatch, 1347 Team Deathmatch, 1226 Team Zone Control, 2313 Adventure).
    /// Players standing on the site see it in the walk-on window and join or leave with its buttons. See
    /// docs/instanced-games.md for the packets.
    ///
    /// Games are not stored: they follow the placed Game Tables (checked every two seconds), so picking the table up
    /// ends the game and a server restart brings back an idle game for every table.
    ///
    /// Flow: Started ("Waiting for players...") until the rule set's minimum have joined → WaitingForReady (the
    /// countdown, general setting 4) → Running (time limit, point limit) → Victory (the end-of-game scoreboard opens)
    /// → Finishing ("Game over! Resetting in N seconds") → Started again with whoever stayed. In a running game the
    /// players hurt each other (FFA: everyone; team games: the other team), kills score, and the dead respawn at the
    /// game's spawn points after the respawn delay instead of seeing the death window.
    ///
    /// The 0.695 Game Table rework (teams / names / switching from the table's general settings, rules switched in the
    /// editor, Score / Victory Nodes, point-grant events) is in InstancedGames.Rework.cs; the editor in
    /// InstancedGames.Editor.cs, the Game Finder in InstancedGames.Finder.cs, queues in InstancedGames.Queue.cs.
    /// </summary>
    public static partial class InstancedGames
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();
        private static readonly object sync = new();

        // InstancedGameRequest types (i16). Client → server: 1 GainAuthorship (Claims.RequestGainActiveAuthorshipOfGame),
        // 2 LoseAuthorship, 3 Join (Claims.JoinInstancedGame, walk-on "Join"), 7 Leave, 8 Respawn (u64 = the game),
        // 9 JoinTeam (0.695 only: InstancedGameRequestJoinTeamPacket, value = the team; see SwitchTeam).
        // Server → client (HandleGameRequestPacket FUN_143438d00): 4 left the queue, 5 queue position, 6 membership:
        // result 1 with value 1 = in the game (manager +0x38 = game), 0 = out of it (FUN_143432090 clears the game).
        private const short RequestGainAuthorship = 1, RequestLoseAuthorship = 2, RequestJoin = 3, RequestMembership = 6,
            RequestLeave = 7, RequestRespawn = 8, RequestJoinTeam = 9;

        /// <summary>
        /// Game states (walk-on status text FUN_142d1d3b0; the client's state switch FUN_14343ff60: 3/4/6 show the game
        /// HUD, 4 plays the countdown sound, 6 the start-of-match sound, 7 opens the end-of-game scoreboard, 0/1/2/9
        /// put the HUD away). The HUD packet carries the state again for its message line (FUN_143432bd0).
        /// </summary>
        public const uint StateNone = 0, StateConfigured = 1, StateIdle = 2, StateStarted = 3, StateWaitingForReady = 4,
            StateReady = 5, StateRunning = 6, StateVictory = 7, StateFinishing = 8, StateRestarting = 9;

        // Event types (HandleGameEventPacket FUN_143437440): kill feed lines and their sounds.
        private const uint EventEnemyKill = 1, EventTeamKill = 2, EventSelfKill = 3, EventEnvironmentKill = 4;

        /// <summary>How long the end-of-game scoreboard stays before the reset countdown, and that countdown.</summary>
        private static readonly TimeSpan VictoryTime = TimeSpan.FromSeconds(10), FinishingTime = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan SyncInterval = TimeSpan.FromSeconds(2);

        /// <summary>
        /// Steps a capture's HUD control indicator (sub 9) is re-sent in: 5 = every 20 % (10 until the 2026-10-18
        /// bandwidth audit R6, which halved the HUD resends during a capture: 2 → 1 a second per capturing point with the
        /// default 5 s CaptureSeconds). The overhead PropInteraction bar is unaffected (it runs on the client's clock)
        /// [I ours: live's HUD step is not known].
        /// </summary>
        private const float CaptureHudSteps = 5f;
        private static readonly TimeSpan ArrivalGrace = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Spawn props (IgPropRoleProps): 1371 spawn location (start / respawn / exit); team spawns of role 2 in team order
        /// (rows 4, 5, 17, 18): 1223 TeamSpawner - Blue, 1367 - Red, and the 0.695 3012 - Yellow, 3013 - Green (texts
        /// 577680-577683), team t (0-based) using the t-th.
        /// </summary>
        private const uint SpawnLocationProp = 1371, TeamSpawnProp0 = 1223, TeamSpawnProp1 = 1367, TeamSpawnProp2 = 3012, TeamSpawnProp3 = 3013;
        private static readonly uint[] teamSpawnProps = { TeamSpawnProp0, TeamSpawnProp1, TeamSpawnProp2, TeamSpawnProp3 };
        private static readonly HashSet<uint> spawnProps = new() { SpawnLocationProp, TeamSpawnProp0, TeamSpawnProp1, TeamSpawnProp2, TeamSpawnProp3 };

        /// <summary>A rule set's settings, resolved from the Ig* tables (see <see cref="LoadRules"/>).</summary>
        public class Rules
        {
            public uint Id;
            public uint NameId;
            public string Name = "";
            /// <summary>0 = free for all. IgRuleSets DEFAULT_TEAM_COUNT (column 3), unless the game's settings change it.</summary>
            public int TeamCount;
            /// <summary>
            /// IgRuleSets HAS_FFA_TEAM_BY_DEFAULT (column 4): 1 only for 2 Deathmatch and 7 FFA Zone Control, 0 for 5 All
            /// Scoring (agent-leads-sweep.md L97) [P table]. The free-for-all sets whose players fight each other.
            /// </summary>
            public bool HasFfaTeam;
            public int MinPlayers = 2, MaxPlayers = 16;
            public int TimeLimitSeconds = 600;
            public int PointLimit, TeamPointLimit;
            public int PointsPerKill = 1, PenaltyPerDeath, SelfKillPenalty, EnvironmentPenalty;
            public int RespawnDelaySeconds = 6;
            public int CountdownMs = 30000;
            /// <summary>
            /// Nobody is anybody's enemy: one team, or free for all without PvP Allowed (ApplyGeneral). The score bars
            /// show only with a score to reach; the Game Finder lists it as PvE. (Before the 0.695 settings this meant
            /// the Adventure table; its site story now follows the rule set, <see cref="PlaysStory"/>.)
            /// </summary>
            public bool Cooperative;
            /// <summary>The rule set's parameter values by IgRuleTypeParameters id (after IgRuleParameters overrides).</summary>
            public Dictionary<uint, int> Values = new();
            /// <summary>The parameters a Game Table's settings window offers, in order.</summary>
            public List<Parameter> Parameters = new();
            /// <summary>The rule set's IgRules rows: (rule index, rule type).</summary>
            public List<(uint Index, uint Type)> RuleRows = new();
            /// <summary>Difficulty tier shown by the walk-on window (IgGeneralSetting 10; 0 = none).</summary>
            public int Difficulty;
            /// <summary>Players may watch (IgGeneralSetting 8) / hit each other (11; never in cooperative games).</summary>
            public bool AllowsObservers = true, PvP = true;
            /// <summary>Zone control (rule type 11): control points (prop 1224) are taken by standing on them.</summary>
            public bool ZoneControl;
            public int PointsPerCapture, PointsPerTick;
            public float TickSeconds = 10f, CaptureSeconds = 5f;
            /// <summary>Rule type 1 "Time Limit" is on (0.695 Game Table: a game without it runs until a victory).</summary>
            public bool HasTimeLimit = true;
            /// <summary>
            /// Rule type 2 "Score On Enemy Kill" is on: kills of enemy players and of creatures score Points Per Kill
            /// (29 Sep 2016: "If you want killing other players or NPCs in the game to award points, add the Score on
            /// Enemy Kill setting").
            /// </summary>
            public bool KillScoring = true;
            /// <summary>
            /// Per server team (index 0 = the client's team 1): the general settings InstancedGames_TeamName1-4,
            /// InstancedGame_AllowPlayersTeam1-4 and InstancedGames_VictoryMessageTeam1-4 (RefIgGeneralSettingsTypes
            /// 14-16 / 21, 17-20, 25-28). Empty name / message = the client's default (<see cref="TeamName(Game, int)"/>).
            /// </summary>
            public string[] TeamNames = Array.Empty<string>(), VictoryMessages = Array.Empty<string>();
            public bool[] TeamOpen = Array.Empty<bool>();
            /// <summary>InstancedGames_AllowSwitch (12): players may change team while a round is on (before it, always).</summary>
            public bool AllowSwitch;
            /// <summary>InstancedGames_Min / MaxPlayersPerTeam (2 / 3) as set on the table.</summary>
            public int MinPerTeam = 1, MaxPerTeam = 16;
        }

        private class Participant
        {
            public Player Session;
            public int Team;
            /// <summary>Free-for-all side for control points (a number per player in the game).</summary>
            public int Slot;
            public int Kills, Deaths, Score;
            /// <summary>Dead, back at a spawn point at this time.</summary>
            public DateTime? RespawnAt;
            /// <summary>
            /// Being moved to a spawn point (a re-zone). Game state, HUD, team list, scoreboard and the revive wait until
            /// the client has finished it (<see cref="SyncArrived"/>).
            /// </summary>
            public bool Arriving;
            /// <summary>When the re-zone was seen finished; the player is synced a moment later.</summary>
            public DateTime? ArrivedAt;
        }

        /// <summary>A control point (prop 1224) in a zone control round.</summary>
        private class ControlPoint
        {
            public ulong Guid;
            public Vector3 Position;
            public float Radius = 5f;
            public string Name = "";
            /// <summary>The side holding it (team, or player slot in free-for-all); -1 nobody.</summary>
            public int Owner = -1;
            /// <summary>The side taking it and how far (0-1).</summary>
            public int Capturer = -1;
            public float Progress;
            /// <summary>
            /// While one side stands on it: when its capture would have started at a steady rate (now − Progress × Time to
            /// Capture) and the player shown taking it; null when nobody is taking it (PropInteraction).
            /// </summary>
            public DateTime? CaptureOrigin;
            public ulong CapturePlayer;
        }

        private class Game
        {
            public ulong Guid;
            public uint PropId;
            public ulong ClaimId;
            public uint Zone;
            public Vector3 Position;
            public string CustomName = "";
            public Rules Rules;
            public uint State = StateIdle;
            public DateTime StateEnds;
            public DateTime RoundEnds;
            public int[] TeamScores = Array.Empty<int>();
            public int WinnerTeam = -1;
            public ulong WinnerPlayer;
            /// <summary>Winner banner text and when to (re)apply it (see <see cref="ShowBanner"/>).</summary>
            public string BannerText;
            public DateTime BannerAt, BannerAgainAt;
            public readonly List<Participant> Players = new();
            public readonly List<ControlPoint> Points = new();
            /// <summary>Players watching without playing (ObserverRegistration).</summary>
            public readonly HashSet<Player> Observers = new();
            public DateTime NextScoreTick, LastControlTick;
            public int NextSlot;
            /// <summary>The adventure was completed ("Give reward and teleport to a Chaos Cavern"): after the scoreboard
            /// its players go underground.</summary>
            public bool ToCavern;
            /// <summary>Hosting switched off in the game editor (Disable Game): no rounds, can't be joined.</summary>
            public bool Disabled;
            /// <summary>Players with the game editor open (authorship), and the recipe they last got.</summary>
            public readonly HashSet<Player> Editors = new();
            public string EditorRecipe = "";
            /// <summary>Players waiting to join (InstancedGames.Queue.cs).</summary>
            public readonly List<Queued> Queue = new();
            /// <summary>
            /// What the score HUD's progress bars last showed everyone (<see cref="BarKey"/>): the HUD goes out again only
            /// when this changes (<see cref="RefreshBars"/>), never per tick.
            /// </summary>
            public string ShownBars = "";
            /// <summary>The site was in Play Mode before this round put it there (an Adventure table round): restored after.</summary>
            public bool WasPlaying;

            public bool CanJoin => !Disabled && State != StateVictory && State != StateFinishing && Players.Count < Rules.MaxPlayers;
            public Participant Find(Player session) => Players.FirstOrDefault(p => p.Session == session);
        }

        private const uint AdventureRuleSet = 8;
        private static readonly Dictionary<ulong, Game> gamesByClaim = new();
        private static Dictionary<uint, uint> placementProps;   // controller prop → rule set
        private static Dictionary<uint, Rules> rules;
        private static DateTime nextSync = DateTime.MinValue;

        /// <summary>
        /// Rule sets from the client tables: IgRuleSets (name, team count, players per team), IgGeneralSetting (setting
        /// 2 min players, 3 max players, 4 countdown ms) and the rules' parameters: IgRules lists a set's rule types,
        /// IgRuleTypeParameters their parameters with defaults, and IgRuleParameters overrides them per rule, in the
        /// same order as the type's parameters (row ids ascending).
        /// </summary>
        /// <summary>IgRuleTypeParameters rows by rule type (ids ascending = the type's parameter order).</summary>
        private static Dictionary<uint, List<(uint Id, uint Type, uint NameId, string Min, string Max, string Default)>> typeParamRows;
        /// <summary>IgRuleParameters override values by IgRules row, in the type's parameter order.</summary>
        private static Dictionary<uint, List<string>> ruleOverrides;

        /// <summary>Server tick: follows the placed Game Tables and runs each game's clock.</summary>
        public static void Update()
        {
            EnsureLoaded();
            DateTime now = GameClock.UtcNow;
            List<Action> later;
            lock (sync)
            {
                later = deferred.ToList();
                deferred.Clear();
            }
            foreach (Action action in later)
                action();
            List<Game> banners;
            lock (sync)
                banners = gamesByClaim.Values.Where(g => g.BannerText != null && (now >= g.BannerAt || now >= g.BannerAgainAt)).ToList();
            foreach (Game game in banners)
                ShowBanner(game, now);
            List<Player> due;
            lock (sync)
            {
                due = cavernTrips.Where(t => now >= t.Due).Select(t => t.Session).ToList();
                cavernTrips.RemoveAll(t => now >= t.Due);
            }
            foreach (Player session in due)
                if (PlayerManager.Snapshot().Contains(session))
                    Caves.TravelRandom(session);
            if (now >= nextSync)
            {
                nextSync = now + SyncInterval;
                SyncWithProps();
                List<Game> edited;
                lock (sync)
                    edited = gamesByClaim.Values.Where(g => g.Editors.Count > 0).ToList();
                foreach (Game game in edited)
                    RefreshEditors(game);
                List<Game> queued;
                lock (sync)
                    queued = gamesByClaim.Values.Where(g => g.Queue.Count > 0).ToList();
                foreach (Game game in queued)
                    TickQueue(game, now);
                TickFinder();
            }
            List<Game> games;
            lock (sync)
                games = gamesByClaim.Values.ToList();
            foreach (Game game in games)
                Tick(game, now);
        }

        private static void Tick(Game game, DateTime now)
        {
            // Players who went to another landscape are out of the game.
            List<Participant> gone;
            lock (sync)
                gone = game.Players.Where(p => p.Session.ZoneId != game.Zone).ToList();
            foreach (Participant player in gone)
                RemovePlayer(game, player, "left the landscape");

            List<Participant> respawns;
            lock (sync)
                respawns = game.State == StateRunning
                    ? game.Players.Where(p => p.RespawnAt is DateTime at && at <= now).ToList()
                    : new List<Participant>();
            foreach (Participant player in respawns)
                Respawn(game, player);
            SyncArrived(game, now);

            switch (game.State)
            {
                case StateIdle:
                case StateStarted:
                    // NPCs count toward the minimum players to start, not the maximum (dev reply, 29 Sep 2016; TASKS 3.21):
                    // the site's living story creatures fill missing places, at least one real player needed.
                    if (game.Players.Count > 0 && game.Players.Count + StoryTools.LiveCreaturesOn(game.ClaimId) >= game.Rules.MinPlayers)
                        BeginCountdown(game, now);
                    else if (game.State == StateIdle && game.Players.Count > 0)
                        SetState(game, StateStarted);
                    else if (game.State == StateStarted && game.Players.Count == 0)
                        SetState(game, StateIdle);
                    break;
                case StateWaitingForReady:
                    if (game.Players.Count == 0 || game.Players.Count + StoryTools.LiveCreaturesOn(game.ClaimId) < game.Rules.MinPlayers)
                        SetState(game, game.Players.Count > 0 ? StateStarted : StateIdle);
                    else if (now >= game.StateEnds)
                        StartRound(game, now);
                    break;
                case StateRunning:
                    if (game.Players.Count == 0)
                        SetState(game, StateIdle);
                    else if (game.Rules.HasTimeLimit && now >= game.RoundEnds)
                        EndRound(game, now, "time is up");
                    else if (game.Rules.ZoneControl)
                        TickControlPoints(game, now);
                    break;
                case StateVictory:
                    if (now >= game.StateEnds)
                    {
                        game.StateEnds = now + FinishingTime;
                        SetState(game, StateFinishing);
                        if (game.ToCavern)
                            SendToCaverns(game, now);
                    }
                    break;
                case StateFinishing:
                    if (now >= game.StateEnds)
                    {
                        ResetScores(game);
                        SetState(game, game.Players.Count > 0 ? StateStarted : StateIdle);
                        SendScoreboard(game);
                    }
                    break;
            }
        }

        private static readonly TimeSpan BannerDelay = TimeSpan.FromSeconds(1.2);

        /// <summary>Players leaving a completed adventure for a Chaos Cavern, and when they go.</summary>
        private static readonly List<(Player Session, DateTime Due)> cavernTrips = new();

        /// <summary>
        /// Moves a player to one of the game's spawn points on the site: their team's spawn props in team games
        /// (1223 / 1367), else spawn locations (1371) or any spawn prop; next to the Game Table when there are none.
        /// </summary>
        /// <summary>Dev "gametp off": respawn in place (no spawn teleports), for isolating client problems.</summary>
        public static bool SpawnTeleports { get; set; } = true;

        /// <summary>Dev "gamelabels off": no PropState / PropInteraction (control-point labels and bars), for isolating client problems.</summary>
        public static bool ControlLabels { get; set; } = true;

        /// <summary>
        /// HUD sub 9 (0.589 reader FUN_14342ba40 → FUN_143427640, handler FUN_143432bd0; 0.695 FUN_1434dbe10 →
        /// FUN_1434d7120, handler FUN_1434e2f70 → GameData.InstancedGameScoreHUD): the round counter entry (its label
        /// heads the HUD), entry lists of round timers, wave progress and control indicators, the progress-bar groups
        /// (<see cref="WriteBars"/>), two more entry lists the handler does not read, then u32 state for the message line
        /// (3 "Waiting for players...", 4 the countdown, 8 "Game over! Resetting in N seconds" with N = 1 + the next
        /// u32 / 1000) and that u32.
        /// </summary>
        /// <summary>The control-point labels each client was last sent (session, game) → key (PropState).</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Player, ulong), string> shownPropStates = new();

        /// <summary>The capture bar each client was last sent per control point: (session, point) → key.</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Player, ulong), string> shownInteractions = new();
    }
}
