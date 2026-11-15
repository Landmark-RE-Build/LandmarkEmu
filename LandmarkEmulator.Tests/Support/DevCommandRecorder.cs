namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Runs one dev command line for the dev-command golden (Rules/DevCommandGoldenTests.cs) and writes down everything
    /// the server did with it, as text lines for <see cref="Golden.MatchText"/>.
    ///
    /// <para><b>The scene.</b> A fresh deterministic <see cref="FakeWorld"/> (manual clock, seeded random numbers, every
    /// module's run-time statics reset) whose settings name the admin "DevAlpha", with two players in the world,
    /// loading screens down, two metres apart on the home continent and introduced to each other (as
    /// <see cref="SweepRecorder"/> builds its scene): the admin "DevAlpha", who runs the command (the
    /// <see cref="DevCommands.Source"/>'s caller, so replies also reach them as a system line), and the player
    /// "DevBravo", who is not an admin. Both are the command's players (<c>everyone</c>), so a line without
    /// <c>@Name</c> runs for both. The stand-ins the sweep pins are pinned here too (<see cref="SweepEnvironment.Pin"/>).
    /// What setting up the scene sent is taken out before the command runs. The command runs on the manual clock's
    /// inline scheduler (<see cref="Determinism.Inline"/>); afterwards the clock moves on by
    /// <see cref="AfterwardsMs"/>, so the timers a command starts (projectile deletes, kick countdowns) fall due and
    /// their continuations run on the test thread too.</para>
    ///
    /// <para><b>What is recorded</b> (one header line per command line, then one line per item):
    /// <list type="bullet">
    ///   <item>the replies <c>DevCommands.Run</c> returned (usage lines, refusals);</item>
    ///   <item>the text of every log line of the <c>DevCommands</c> logger itself, with its level ("Dev command run for
    ///     ...", "Unknown dev command", the commands' own result lines): this is where most dev commands answer, and it
    ///     tells a command that ran from one whose line was skipped. Lines of other loggers are counted per level
    ///     only (their text is not the dev commands' own and changes with moves of the rework);</item>
    ///   <item>the exceptions thrown on the test thread, by type and count (first-chance: also the ones the command's
    ///     catch turned into a usage line or a logged error), and an exception that escaped, if one did;</item>
    ///   <item>every packet each client was sent, as whole wire packets in hex (after the session's Flush);</item>
    ///   <item>which of the two connections the server closed.</item>
    /// </list>
    /// Only the test thread is watched, as in the sweep; answers queued behind thread-pool work are waited for before
    /// the drain (<see cref="SweepRecorder.SettleBackgroundWork"/>), and the ones that still cannot run are counted.</para>
    ///
    /// <para><b>The same in any order.</b> Dev commands read and flip process-wide state that a reset does not put
    /// back (switches held "until the restart", settings read once, caches filled on first use). <see cref="Run"/>
    /// pins that state to a fresh server's values before the line and puts back what was there afterwards
    /// (<see cref="PinnedValues"/>, <see cref="PinnedEmpty"/>), so neither what ran before nor the line itself changes
    /// what the next test sees.</para>
    /// </summary>
    public static class DevCommandRecorder
    {
        /// <summary>The admin's and the second player's character guids.</summary>
        public const ulong AdminGuid = 0x7D30_0001, PlayerGuid = 0x7D30_0002;

        /// <summary>The two players' names; the world's settings name the first one as its admin.</summary>
        public const string AdminName = "DevAlpha", PlayerName = "DevBravo";

        /// <summary>How far the manual clock moves after the command (its timers fall due), in milliseconds.</summary>
        public const int AfterwardsMs = 60_000;

        /// <summary>The logger of the dev commands: its lines are recorded with their text.</summary>
        private static readonly string CommandLogger = typeof(DevCommands).FullName;

        /// <summary>
        /// Runs one command line in a new world and returns its golden lines: the header
        /// <c>&gt; &lt;line&gt;: replies n, A n, B m [| thrown ...] [| escaped ...] [| log ...] [| pending n] [| closed ...]</c>
        /// (A, B: packets the admin / the other player was sent; log: the other loggers' events per level), then
        /// <c>  reply &lt;text&gt;</c>, <c>  log &lt;level&gt; &lt;text&gt;</c>, <c>  A &lt;hex&gt;</c> and <c>  B &lt;hex&gt;</c>.
        /// Call it inside <see cref="Watching"/> and <see cref="SweepEnvironment.Pinned"/>.
        /// </summary>
        public static IEnumerable<string> Run(string line)
        {
            Action restore = Pin();
            try
            {
                return RunInWorld(line);
            }
            finally
            {
                restore();
            }
        }

        private static List<string> RunInWorld(string line)
        {
            using var world = new FakeWorld(c => c.Admins = new List<string> { "character:" + AdminName }, deterministic: true);
            SweepEnvironment.Pin();
            WorldSession admin = null, player = null;
            Determinism.Inline(() =>
            {
                admin = SweepRecorder.Player(AdminGuid, AdminName, 1, new Vector3(10f, 20f, 30f));
                player = SweepRecorder.Player(PlayerGuid, PlayerName, 2, new Vector3(12f, 20f, 30f));
                SweepRecorder.Introduce(admin, player);
                SweepRecorder.Introduce(player, admin);
                FakeWorld.Drain(admin);
                FakeWorld.Drain(player);
            });

            var watch = new Observation();
            List<string> replies = null;
            watch.Start();
            try
            {
                Determinism.Inline(() => replies = DevCommands.Run(new[] { (line, new DevCommands.Source("golden", admin.Player)) },
                    new List<Player> { admin.Player, player.Player }));
                Determinism.Inline(() => world.Advance(AfterwardsMs));
            }
            catch (Exception e)
            {
                watch.Escaped = e.GetType().Name;
            }
            finally
            {
                watch.Stop();
            }
            bool adminClosed = admin.Disconnected, playerClosed = player.Disconnected;
            int pending = SweepRecorder.SettleBackgroundWork(admin, player);
            List<byte[]> toAdmin = FakeWorld.Drain(admin), toPlayer = FakeWorld.Drain(player);

            replies ??= new List<string>();
            var head = new StringBuilder($"> {line}: replies {replies.Count}, A {toAdmin.Count}, B {toPlayer.Count}");
            if (watch.Thrown.Count > 0)
                head.Append(" | thrown ").Append(string.Join(", ", watch.Thrown.OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => $"{p.Key} x{p.Value}")));
            if (watch.Escaped != null)
                head.Append(" | escaped ").Append(watch.Escaped);
            string levels = string.Join(" ", LevelLetters.Where(l => watch.OtherLevels[l.Ordinal] > 0)
                .Select(l => $"{l.Letter}{watch.OtherLevels[l.Ordinal]}"));
            if (levels.Length > 0)
                head.Append(" | log ").Append(levels);
            if (pending > 0)
                head.Append(" | pending ").Append(pending);
            if (adminClosed || playerClosed)
                head.Append(" | closed ").Append(string.Join(",", new[] { adminClosed ? "A" : null, playerClosed ? "B" : null }.Where(x => x != null)));

            var lines = new List<string> { head.ToString() };
            lines.AddRange(replies.Select(r => "  reply " + OneLine(r)));
            lines.AddRange(watch.CommandLines.Select(l => $"  log {l.Letter} {OneLine(l.Text)}"));
            lines.AddRange(toAdmin.Select(p => "  A " + Convert.ToHexString(p)));
            lines.AddRange(toPlayer.Select(p => "  B " + Convert.ToHexString(p)));
            return lines;
        }

        /// <summary>A text on one golden line: line breaks shown as <c>\n</c>.</summary>
        private static string OneLine(string text) => (text ?? "").Replace("\r", "").Replace("\n", "\\n");

        /// <summary>
        /// Runs <paramref name="action"/> (a command's lines) with the log watch installed: an NLog rule that sends every
        /// level of every logger to <see cref="Observation"/>'s target. It is removed again afterwards.
        /// </summary>
        public static void Watching(Action action)
        {
            NLog.Config.LoggingRule rule = LogWatch.Install();
            try
            {
                action();
            }
            finally
            {
                LogWatch.Remove(rule);
            }
        }

        // ------------------------------------------------------------------------------------------------ pinned state

        /// <summary>
        /// Process-wide state a dev command reads or changes that no reset puts back, pinned before every line to the
        /// value it has when a test process starts and put back afterwards (<see cref="Pin"/>), so a line's output does
        /// not depend on what ran before it and a command cannot change what a later test sees:
        /// <list type="bullet">
        ///   <item>run-time switches the commands flip "until the restart", at their initialisers: the dig offset mode,
        ///     the harvest area scale, the cell compare, vertex-only voxels, weapon keywords, the site games' spawn
        ///     teleports and control labels, the Spire's full data, the creature control mode, the emote lead, the
        ///     travel queue's ready text, the shutdown countdown, and the item stats switch at the value FakeWorld
        ///     gives it;</item>
        ///   <item>settings read once from the world configuration and kept (null until first read): pathing, site
        ///     pathing, character stats, movement effects, melee targeters, visible block stances, the prop and tree
        ///     stream ranges, the safe-eject reset, the login and travel queue overrides, the loading-screen distance
        ///     and short-move wait screen, the world id and name text;</item>
        ///   <item>tables and caches filled on first use, empty: the terrain store's cells (testcell, livecell), the
        ///     Spire sites, the recipe and Founder package lookups, and the cave pieces and biome maps per landscape
        ///     with their game data folder (unset: no client files, as at the start of a test process; tests that start
        ///     the in-process environment server set it).</item>
        /// </list>
        /// </summary>
        internal static readonly (Type Type, string Member, object Value)[] PinnedValues =
        {
            (typeof(TerrainEdits), nameof(TerrainEdits.OffsetMode), TerrainEdits.SurfaceMode),
            (typeof(Abilities), nameof(Abilities.HarvestAreaScale), 1f),
            (typeof(Building), nameof(Building.CompareWithClient), false),
            (typeof(BlockData), nameof(BlockData.KeepVertexOnly), false),
            (typeof(WeaponCombat), nameof(WeaponCombat.SendKeywords), true),
            (typeof(InstancedGames), nameof(InstancedGames.SpawnTeleports), true),
            (typeof(InstancedGames), nameof(InstancedGames.ControlLabels), true),
            (typeof(Spire), nameof(Spire.SendFullAtOnce), false),
            (typeof(Creatures), nameof(Creatures.ControlMode), (sbyte)2),
            (typeof(EmoteHolster), "PutAwayLead", TimeSpan.FromMilliseconds(1500)),
            (typeof(TravelQueue), nameof(TravelQueue.ReadyText), 565560u),
            (typeof(Shutdown), "at", null),
            (typeof(Shutdown), "message", ""),
            (typeof(Shutdown), "lastWarning", int.MaxValue),
            (typeof(Shutdown), "kickWarned", false),
            (typeof(Inventory), nameof(Inventory.SendItemStats), false),
            (typeof(Pathing), "enabled", null),
            (typeof(Pathing), "sitesEnabled", null),
            (typeof(CharacterStats), "enabled", null),
            (typeof(MovementEffects), "enabled", null),
            (typeof(WeaponCombat), "meleeTargeters", null),
            (typeof(BlockStance), "visible", null),
            (typeof(Props), "streamRangeOverride", null),
            (typeof(Gathering), "streamRangeOverride", null),
            (typeof(SafeEject), "reset", null),
            (typeof(LoginQueue), nameof(LoginQueue.Override), null),
            (typeof(TravelQueue), nameof(TravelQueue.Override), null),
            (typeof(Teleport), "loadingScreenDistance", null),
            (typeof(Teleport), "shortMoveWaitScreen", null),
            (typeof(Landscapes), "worldId", null),
            (typeof(Landscapes), "worldNameText", null),
            (typeof(RecipeBook), "recipesByItem", null),
            (typeof(Entitlements), "packageOfProp", null),
            (typeof(CavePieces), "gameDirectory", null),
            (typeof(CavePieces), "tileFiles", null),
            (typeof(TerrainMaterials), "gameDirectory", null),
            (typeof(TerrainMaterials), "landscapeWidth", null),
        };

        /// <summary>The tables of the list above that are read-only fields: emptied for the line, refilled after.</summary>
        internal static readonly (Type Type, string Field)[] PinnedEmpty =
        {
            (typeof(LandmarkEmulator.EnvServer.Terrain.TerrainStore), "cells"),
            (typeof(Spire), "sites"),
            (typeof(CavePieces), "zones"),
            (typeof(CavePieces), "pieces"),
            (typeof(TerrainMaterials), "maps"),
            (typeof(TerrainMaterials), "biomeNames"),
            (typeof(TerrainMaterials), "biomeYields"),
            (typeof(TerrainMaterials), "biomeSurfaces"),
            (typeof(TerrainMaterials), "biomeWalls"),
        };

        /// <summary>Sets <see cref="PinnedValues"/> and empties <see cref="PinnedEmpty"/>; the returned action puts back what
        /// was there.</summary>
        private static Action Pin()
        {
            var restore = new List<Action>();
            foreach ((Type type, string member, object value) in PinnedValues)
            {
                FieldInfo field = StaticField(type, member);
                object old = field.GetValue(null);
                field.SetValue(null, value);
                restore.Add(() => field.SetValue(null, old));
            }
            foreach ((Type type, string field) in PinnedEmpty)
                restore.Add(EmptyTable(type, field));
            return () =>
            {
                for (int i = restore.Count - 1; i >= 0; i--)
                    restore[i]();
            };
        }

        /// <summary>Empties a read-only static dictionary of <see cref="PinnedEmpty"/>; the returned action refills it. These
        /// tables have no test seam, so they are found by name like <see cref="PinnedValues"/>.</summary>
        private static Action EmptyTable(Type type, string member)
            => StaticField(type, member).GetValue(null) is IDictionary table
                ? StaticState.EmptyTable(table)
                : throw new InvalidOperationException($"{type.Name}.{member} is not a dictionary: it cannot be emptied.");

        /// <summary>A static field by name, or the backing field of a static auto-property of that name.</summary>
        private static FieldInfo StaticField(Type type, string member)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            return type.GetField(member, flags) ?? type.GetField($"<{member}>k__BackingField", flags)
                ?? throw new MissingFieldException(type.FullName, member);
        }

        // ------------------------------------------------------------------------------------------------ observation

        private static readonly (int Ordinal, char Letter)[] LevelLetters =
            { (0, 'T'), (1, 'D'), (2, 'I'), (3, 'W'), (4, 'E'), (5, 'F') };

        /// <summary>
        /// What one line did on the test thread: the dev commands' own log lines, other loggers' events per level, and
        /// the exceptions thrown (first-chance: caught or not). Active between <see cref="Start"/> and <see cref="Stop"/>
        /// on the thread that called Start.
        /// </summary>
        private sealed class Observation
        {
            [ThreadStatic] private static Observation current;

            public readonly int[] OtherLevels = new int[6];
            public readonly List<(char Letter, string Text)> CommandLines = new();
            public readonly Dictionary<string, int> Thrown = new(StringComparer.Ordinal);
            public string Escaped;

            static Observation()
            {
                AppDomain.CurrentDomain.FirstChanceException += (_, e) =>
                {
                    Observation o = current;
                    if (o == null)
                        return;
                    string type = e.Exception.GetType().Name;
                    o.Thrown[type] = o.Thrown.GetValueOrDefault(type) + 1;
                };
            }

            public void Start() => current = this;

            public void Stop() => current = null;

            /// <summary>Records a log event of the current thread, if a line is being watched on it.</summary>
            public static void Logged(NLog.LogEventInfo e)
            {
                Observation o = current;
                if (o == null || e.Level.Ordinal is < 0 or >= 6)
                    return;
                if (e.LoggerName == CommandLogger)
                    o.CommandLines.Add((LevelLetters[e.Level.Ordinal].Letter, e.FormattedMessage));
                else
                    o.OtherLevels[e.Level.Ordinal]++;
            }
        }

        /// <summary>The NLog target behind <see cref="Watching"/>: hands every event to <see cref="Observation.Logged"/>
        /// on the thread that logged it.</summary>
        private sealed class LogWatch : NLog.Targets.Target
        {
            private const string TargetName = "devcommand-log-watch";
            private static readonly LogWatch Instance = new() { Name = TargetName };

            protected override void Write(NLog.LogEventInfo logEvent) => Observation.Logged(logEvent);

            public static NLog.Config.LoggingRule Install()
            {
                lock (Instance)
                {
                    NLog.Config.LoggingConfiguration config = NLog.LogManager.Configuration;
                    bool fresh = config == null;
                    config ??= new NLog.Config.LoggingConfiguration();
                    config.AddRule(NLog.LogLevel.Trace, NLog.LogLevel.Fatal, Instance, "*");
                    if (fresh)
                        NLog.LogManager.Configuration = config;
                    else
                        NLog.LogManager.ReconfigExistingLoggers();
                    return NLog.LogManager.Configuration.LoggingRules.Last(r => r.Targets.Contains(Instance));
                }
            }

            public static void Remove(NLog.Config.LoggingRule rule)
            {
                lock (Instance)
                {
                    NLog.LogManager.Configuration?.LoggingRules.Remove(rule);
                    NLog.LogManager.ReconfigExistingLoggers();
                }
            }
        }
    }
}
