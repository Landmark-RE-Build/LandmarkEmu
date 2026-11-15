namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Runs one case of the sub-sweep golden (Handlers/SubSweepGoldenTests.cs; docs/refactor-plan.md, step 1b-sweep) and
    /// writes down everything the server did with it, as text lines for <see cref="Golden.MatchText"/>.
    ///
    /// <para><b>The scene.</b> A fresh deterministic <see cref="FakeWorld"/> (manual clock, seeded random numbers, every
    /// module's run-time statics reset) with two players in the world, loading screens down, two metres apart on the
    /// home continent and introduced to each other, as PlayerManager does it on a real server (its Enter needs the
    /// database, which tests do not have): the sender "SweepAlpha", who sends the packet, and the observer "SweepBravo",
    /// who only watches, so packets the server relays to players in range show up too. Both have a plain account (no
    /// admin rights: the admin gates are part of what is recorded), a distinct connection id and one starter item. The
    /// admin pass (<c>admins: true</c>, SubSweepGoldenTests.AdminFamily_MatchesTheGolden) runs the same scene with both
    /// accounts named in the world's <c>Admins</c> setting (<see cref="AdminEntries"/>), so the gated paths behind
    /// those checks are recorded too.
    /// What the introduction itself sent is taken out before the packet goes in. The process-wide stand-ins the reset
    /// does not cover (story-tool links, prop settings, the equipment slot table, the environment server) are pinned by
    /// <see cref="SweepEnvironment"/>.</para>
    ///
    /// <para><b>What is recorded</b> (one header line per case, then one line per packet):
    /// <list type="bullet">
    ///   <item>every packet each client was sent, as whole wire packets in hex (after <see cref="FakeWorld.Drain"/>,
    ///     i.e. the session's Flush: opcode bytes included, so header widths count too);</item>
    ///   <item>the <c>OpcodeStats.Unanswered</c> entries the packet added (the research counters that list client
    ///     requests nothing answers);</item>
    ///   <item>the exceptions thrown on the test thread while the server handled it, by type and count, whether the server
    ///     caught them or not (the server's policy is to log and carry on, so they are otherwise invisible), and an
    ///     exception that escaped the receive path, if one did;</item>
    ///   <item>how many log events each level got on the test thread (log text and logger names are not compared: they
    ///     change with every move of the rework);</item>
    ///   <item>which of the two connections the server closed.</item>
    /// </list>
    /// Only the test thread is watched: background work (the failed database saves of a world without a database) runs
    /// on the thread pool at its own time and would make the golden change from run to run. Answers that wait for such
    /// work (queued session events) are waited for before the drain (<see cref="SettleBackgroundWork"/>); the ones
    /// that still cannot run are counted ("pending n").</para>
    /// </summary>
    public static class SweepRecorder
    {
        /// <summary>The sender's and the observer's character guids.</summary>
        public const ulong SenderGuid = 0x7D10_0001, ObserverGuid = 0x7D10_0002;

        /// <summary>The guid of the sender's starter item: the first item <see cref="FakeWorld.Item"/> makes after a reset.</summary>
        public const ulong SenderItem = 0x5000_0001;

        /// <summary>
        /// The world's <c>Admins</c> setting in the admin pass: both sweep accounts by account name (the form a server
        /// owner writes, <c>account:&lt;username&gt;</c>; the usernames are the characters' names in lower case).
        /// </summary>
        public static readonly IReadOnlyList<string> AdminEntries = new[] { "account:sweepalpha", "account:sweepbravo" };

        /// <summary>The starter item's definition (the one FakeWorld sessions get by default).</summary>
        private const uint StarterItem = 3253;

        /// <summary>One case of a family: its sub (null: none), the body's name for the golden, the whole wire packet.</summary>
        public sealed record Case(long? Sub, string BodyName, byte[] Wire);

        /// <summary>
        /// Runs a case in a new world and returns its golden lines: the header line
        /// <c>&lt;sub&gt; &lt;body&gt;: A &lt;n&gt; B &lt;m&gt; [| unanswered ...] [| thrown ...] [| log ...] [| closed ...]</c>
        /// (n, m: packets the sender / observer was sent), then <c>  A &lt;hex&gt;</c> / <c>  B &lt;hex&gt;</c> per packet.
        /// Call it inside <see cref="Watching"/> and <see cref="SweepEnvironment.Pinned"/>. With <paramref name="admins"/>
        /// both players are admins (<see cref="AdminEntries"/>); otherwise the world's settings are the defaults.
        /// </summary>
        public static IEnumerable<string> Run(SweepCatalog.Family family, Case c, bool admins = false)
        {
            using var world = admins
                ? new FakeWorld(config => config.Admins = AdminEntries.ToList(), deterministic: true)
                : new FakeWorld(deterministic: true);
            SweepEnvironment.Pin();
            WorldSession alpha = null, bravo = null;
            var watch = new Observation();
            Determinism.Inline(() =>
            {
                alpha = Player(SenderGuid, "SweepAlpha", 1, new Vector3(10f, 20f, 30f));
                bravo = Player(ObserverGuid, "SweepBravo", 2, new Vector3(12f, 20f, 30f));
                Introduce(alpha, bravo);
                Introduce(bravo, alpha);
                FakeWorld.Drain(alpha);
                FakeWorld.Drain(bravo);
            });

            // The 1-minute flush of OpcodeStats (a thread-pool timer) takes the counts out of the dictionary; holding its
            // lock keeps that from happening between the snapshot and the reading.
            ConcurrentDictionary<string, long> counts = OpcodeCounts;
            List<byte[]> toAlpha, toBravo;
            Dictionary<string, long> unanswered;
            lock (counts)
            {
                Dictionary<string, long> before = Unanswered(counts);
                watch.Start();
                try
                {
                    Determinism.Inline(() => FakeWorld.FeedUnchecked(alpha, c.Wire));
                }
                catch (Exception e)
                {
                    watch.Escaped = e.GetType().Name;
                }
                finally
                {
                    watch.Stop();
                }
                unanswered = Unanswered(counts).Select(p => (p.Key, p.Value - before.GetValueOrDefault(p.Key)))
                    .Where(p => p.Item2 != 0).ToDictionary(p => p.Key, p => p.Item2);
            }
            bool alphaClosed = alpha.Disconnected, bravoClosed = bravo.Disconnected;
            int pending = SettleBackgroundWork(alpha, bravo);
            if (pending > 0)
                lock (timeouts)
                    timeouts.Add($"{family.Key} {family.Show(c.Sub)} {c.BodyName} (pending {pending})");
            toAlpha = FakeWorld.Drain(alpha);
            toBravo = FakeWorld.Drain(bravo);

            var head = new StringBuilder($"{family.Show(c.Sub)} {c.BodyName}: A {toAlpha.Count} B {toBravo.Count}");
            if (unanswered.Count > 0)
                head.Append(" | unanswered ").Append(string.Join(", ", unanswered.OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => $"{ShowKey(p.Key)} x{p.Value}")));
            if (watch.Thrown.Count > 0)
                head.Append(" | thrown ").Append(string.Join(", ", watch.Thrown.OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => $"{p.Key} x{p.Value}")));
            if (watch.Escaped != null)
                head.Append(" | escaped ").Append(watch.Escaped);
            string levels = string.Join(" ", LevelLetters.Where(l => watch.Levels[l.Ordinal] > 0)
                .Select(l => $"{l.Letter}{watch.Levels[l.Ordinal]}"));
            if (levels.Length > 0)
                head.Append(" | log ").Append(levels);
            if (pending > 0)
                head.Append(" | pending ").Append(pending);
            if (alphaClosed || bravoClosed)
                head.Append(" | closed ").Append(string.Join(",", new[] { alphaClosed ? "A" : null, bravoClosed ? "B" : null }.Where(x => x != null)));

            var lines = new List<string> { head.ToString() };
            lines.AddRange(toAlpha.Select(p => "  A " + Convert.ToHexString(p)));
            lines.AddRange(toBravo.Select(p => "  B " + Convert.ToHexString(p)));
            return lines;
        }

        /// <summary>
        /// Runs <paramref name="action"/> (a whole family's cases) with the log watch installed: an NLog rule that sends
        /// every level of every logger to <see cref="Observation"/>'s target. It is removed again afterwards, so the rest
        /// of the suite does not pay for formatting debug messages.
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

        // ------------------------------------------------------------------------------------------------ the scene

        /// <summary>A player in the world, as FakeWorld.Session makes one but with its own connection id, an account and
        /// a position, then put on PlayerManager's list with the loading screen down.</summary>
        internal static WorldSession Player(ulong guid, string name, ulong connection, Vector3 position)
        {
            var account = new LandmarkEmulator.Database.Auth.Model.AccountModel { Id = guid, Username = name.ToLowerInvariant() };
            var session = new WorldSession(new FakeLink { ConnectionId = connection }, account, "0.695.0",
                ClientProtocol.LandmarkClientProtocol_709, "");
            CharacterItemModel starter = FakeWorld.Item(StarterItem);
            starter.CharacterId = guid;
            var character = new CharacterModel
            {
                Id = guid,
                Name = name,
                PositionX = position.X,
                PositionY = position.Y,
                PositionZ = position.Z,
                Items = new List<CharacterItemModel> { starter },
            };
            session.CharacterForTests = character;
            session.SetPlayerGuidForTests(guid);
            session.SetInventoryForTests(new Inventory(character));
            session.LastPositionForTests = position;
            session.Player.LoadingScreenDown = true;
            PlayerManager.PlayersForTests.Add(session.Player);
            return session;
        }

        internal static void Introduce(WorldSession viewer, WorldSession subject) => PlayerManager.IntroduceForTests(viewer.Player, subject.Player);

        // ------------------------------------------------------------------------------------------------ background work

        /// <summary>
        /// The environment variable that sets <see cref="SettleLimit"/> in seconds (a positive number; unset or anything
        /// else: <see cref="DefaultSettleSeconds"/>).
        /// </summary>
        public const string SettleVariable = "SWEEP_SETTLE_SECONDS";

        /// <summary>The default settle limit: generous, so a busy machine (another build, the reverse run) still settles.</summary>
        public const double DefaultSettleSeconds = 30;

        /// <summary>How long <see cref="SettleBackgroundWork"/> waits, in real time, for the thread pool.</summary>
        private static readonly TimeSpan SettleLimit = TimeSpan.FromSeconds(
            double.TryParse(Environment.GetEnvironmentVariable(SettleVariable), NumberStyles.Float, CultureInfo.InvariantCulture,
                out double seconds) && seconds > 0 ? seconds : DefaultSettleSeconds);

        /// <summary>The cases whose wait hit <see cref="SettleLimit"/> since the last <see cref="TakeTimeouts"/>.</summary>
        private static readonly List<string> timeouts = new();

        /// <summary>The cases whose background work did not settle in time since the last call (and forgets them).</summary>
        public static List<string> TakeTimeouts()
        {
            lock (timeouts)
            {
                List<string> taken = timeouts.ToList();
                timeouts.Clear();
                return taken;
            }
        }

        /// <summary>The explanation a failure carries when cases timed out (<see cref="TakeTimeouts"/>).</summary>
        public static string TimeoutNote(IReadOnlyCollection<string> cases)
            => $"{cases.Count} case(s) still had queued session events after the settle limit of {SettleLimit.TotalSeconds:0.#} s "
                + $"({string.Join("; ", cases.Take(5))}{(cases.Count > 5 ? "; ..." : "")}). A timeout here is a machine-load flake "
                + "(the thread pool did not finish the handlers' background work in time), not a behaviour change: run the tests "
                + $"again on a quieter machine, or raise the limit with {SettleVariable}=<seconds>.";

        /// <summary>
        /// Waits until every event the two sessions have queued can run, so the drain that follows answers all of them:
        /// returns how many still could not after <see cref="SettleLimit"/> (recorded as "pending n", and listed for
        /// <see cref="TakeTimeouts"/>: no case of the goldens has pending work, so one that does timed out).
        ///
        /// <para>Why: some handlers hand their work to the thread pool and queue the answer as a session event that runs
        /// once the work is done (Commerce's follow / unfollow, template and world NPC jobs: a <c>TaskGenericEvent</c>).
        /// Without this wait the drain raced the pool thread: the same case recorded "A 0" in one run and "A 1" in the
        /// next (InGamePurchase 0x35 with an all-zero body: the pool answered "not followed" in a few microseconds, but
        /// not always before the drain). On a server the answer goes out in the first world tick after the work is
        /// done, so waiting for it is what a client would see. Work that waits for the manual clock never completes
        /// here; it would be counted as pending (the same on every run), but no recorded case has such work, so a
        /// pending count means the limit was hit: SubSweepGoldenTests then refuses to record and adds
        /// <see cref="TimeoutNote"/> to a golden difference.</para>
        /// </summary>
        internal static int SettleBackgroundWork(params WorldSession[] sessions)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                int pending = sessions.Sum(PendingEvents);
                if (pending == 0 || clock.Elapsed >= SettleLimit)
                    return pending;
                Thread.Sleep(1);
            }
        }

        /// <summary>The session's queued events that cannot run yet (its event queue, under its lock; WorldSession.TestSeams.cs).</summary>
        private static int PendingEvents(WorldSession session)
        {
            lock (session.EventLockForTests)
                return session.EventsForTests.Count(e => e != null && !e.CanExecute());
        }

        // ------------------------------------------------------------------------------------------------ OpcodeStats

        /// <summary>OpcodeStats' count table (its <c>counts</c>, through the seam in Network/OpcodeStats.TestSeams.cs).</summary>
        private static ConcurrentDictionary<string, long> OpcodeCounts => OpcodeStats.CountsForTests;

        /// <summary>The "unanswered" entries of the count table (key without the "unanswered\t" prefix).</summary>
        private static Dictionary<string, long> Unanswered(ConcurrentDictionary<string, long> counts)
            => counts.Where(p => p.Key.StartsWith("unanswered\t", StringComparison.Ordinal))
                .ToDictionary(p => p.Key["unanswered\t".Length..], p => p.Value);

        /// <summary>"family\t0x05" as <c>"family" 0x05</c>.</summary>
        private static string ShowKey(string key)
        {
            int tab = key.LastIndexOf('\t');
            return tab < 0 ? $"\"{key}\"" : $"\"{key[..tab]}\" {key[(tab + 1)..]}";
        }

        // ------------------------------------------------------------------------------------------------ observation

        private static readonly (int Ordinal, char Letter)[] LevelLetters =
            { (0, 'T'), (1, 'D'), (2, 'I'), (3, 'W'), (4, 'E'), (5, 'F') };

        /// <summary>
        /// What one case did on the test thread: log events per level and exceptions thrown (first-chance: caught or
        /// not). Active between <see cref="Start"/> and <see cref="Stop"/> on the thread that called Start.
        /// </summary>
        private sealed class Observation
        {
            [ThreadStatic] private static Observation current;

            public readonly int[] Levels = new int[6];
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

            /// <summary>Counts a log event of the current thread, if a case is being watched on it.</summary>
            public static void Logged(NLog.LogLevel level)
            {
                Observation o = current;
                if (o != null && level.Ordinal is >= 0 and < 6)
                    o.Levels[level.Ordinal]++;
            }
        }

        /// <summary>The NLog target behind <see cref="Watching"/>: hands every event to <see cref="Observation.Logged"/>
        /// on the thread that logged it.</summary>
        private sealed class LogWatch : NLog.Targets.Target
        {
            private const string TargetName = "sweep-log-watch";
            private static readonly LogWatch Instance = new() { Name = TargetName };

            protected override void Write(NLog.LogEventInfo logEvent) => Observation.Logged(logEvent.Level);

            public static NLog.Config.LoggingRule Install()
            {
                lock (Instance)
                {
                    // As FeedErrorWatch registers its target: AddRule also registers the target with the configuration.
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
