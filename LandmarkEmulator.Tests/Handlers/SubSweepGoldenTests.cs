namespace LandmarkEmulator.Tests.Handlers
{
    /// <summary>
    /// The sub-sweep golden (docs/refactor-plan.md, step 1b-sweep): the main proof that the server rework does not change
    /// what the server does with a client packet. For every zone family the 0.695 client knows
    /// (<c>Tests/Data/client-subs-695.tsv</c>, read by <see cref="SweepCatalog"/>), for every sub-opcode of it (u8
    /// families: all 256 values, also those the server does not read), the server is fed these bodies after the sub
    /// bytes:
    /// <list type="bullet">
    ///   <item><c>empty</c>: nothing (only the opcode bytes);</item>
    ///   <item><c>zero1</c>, <c>zero2</c>, <c>zero4</c>, <c>zero7</c>: 1, 2, 4 and 7 zero bytes (shorter than the first
    ///     u8 / u16 / u32 / u64 a read may take);</item>
    ///   <item><c>zero64</c>: 64 zero bytes (every count, id and length 0);</item>
    ///   <item><c>ff64</c>: 64 bytes 0xFF (every count and length huge, every id -1);</item>
    ///   <item>every body the existing tests feed for that sub (<see cref="SweepFixtures"/>: well-formed requests that get
    ///     past the length checks).</item>
    /// </list>
    /// A family with a sub-opcode also gets one packet with the base only, no sub bytes (<c>- base-only</c>, the
    /// shortest packet of the family).
    /// Each case runs in a fresh deterministic world with a sender and an observer in range (<see cref="SweepRecorder"/>),
    /// and the golden records both clients' packets byte for byte, the OpcodeStats "unanswered" entries, the
    /// exceptions thrown by type, the log events per level and the connections closed. One golden file per family:
    /// <c>Golden/Sweep/&lt;base&gt;-&lt;name&gt;.txt</c>, one header line per case and one line per packet.
    ///
    /// <para><b>The admin pass.</b> Both sweep players have plain accounts, so the admin gates refuse. A second run
    /// (<see cref="AdminFamily_MatchesTheGolden"/>) feeds the Admin family 0x1F and the Command 0x1E subs the client's
    /// packet-id table lists as admin commands (<see cref="SweepCatalog.AdminCommandSubs"/>) with both players named in
    /// the world's <c>Admins</c> setting, and records them the same way into <c>Golden/Sweep/Admin/</c>.</para>
    ///
    /// <para><b>How a later step uses it.</b> A structural commit (a handler moved, a switch case turned into a sub
    /// model) must leave every file identical. A difference is shown at its first line: the family, the sub and the
    /// body name say which packet now behaves differently. The only accepted differences are the malformed-input rows
    /// a step approves by hand and lists in its commit (docs/refactor-plan.md).</para>
    ///
    /// <para><b>Recording</b> (Golden/README.md): <c>GOLDEN_RECORD=1 TEST_FILTER=SubSweepGolden
    /// tools/refactor/buildq.sh test</c> on a commit without product changes, then a normal run and a
    /// <c>TEST_ORDER=reverse</c> run must pass with the same files.</para>
    ///
    /// <para><b>Repeatable.</b> Every family is run twice in a row and only the second pass is recorded. The first pass
    /// is a warm-up: some modules load a table or fill a cache the first time any packet needs it (and log or throw
    /// while doing so); after the warm-up every case sees the steady state, whatever ran before it in the process.
    /// The tables and connections FakeWorld's reset leaves alone (and other tests leave set) are pinned for every case by
    /// <see cref="SweepEnvironment"/>. Cases whose output still depends on something the seams of step 1a-det do not
    /// cover are left out and listed in <see cref="PendingNondeterminism"/> with the cause.</para>
    /// </summary>
    public sealed class SubSweepGoldenTests : IDisposable
    {
        /// <summary>Leave the process as production code expects it (system clock, unseeded random numbers).</summary>
        public void Dispose() => FakeWorld.Reset();

        /// <summary>The theory rows: one per family of the table, by base opcode.</summary>
        public static IEnumerable<object[]> Families => SweepCatalog.Families.Select(f => new object[] { f.Key });

        /// <summary>
        /// The canned bodies every sub gets: empty, the short zero bodies (1, 2, 4 and 7 bytes: shorter than the u8 /
        /// u16 / u32 / u64 a read may expect first, so a lenient or strict read shows up), 64 zero bytes and 64 bytes 0xFF.
        /// </summary>
        private static readonly (string Name, byte[] Body)[] Canned =
        {
            ("empty", Array.Empty<byte>()),
            ("zero1", new byte[1]),
            ("zero2", new byte[2]),
            ("zero4", new byte[4]),
            ("zero7", new byte[7]),
            ("zero64", new byte[64]),
            ("ff64", Enumerable.Repeat((byte)0xFF, 64).ToArray()),
        };

        /// <summary>
        /// The case name of the packet with the base only (no sub bytes at all), fed once to every family with a
        /// sub-opcode (shown with the sub "-"; for a family without one it would be the <c>empty</c> case).
        /// </summary>
        internal const string BaseOnly = "base-only";

        /// <summary>
        /// Cases left out of the golden because their output is not the same from run to run, keyed
        /// "family sub body" as the golden lines show them, with the cause (file:line of the product code) for the step
        /// that adds the missing seam. Empty: every case of the table repeats.
        /// </summary>
        internal static readonly Dictionary<string, string> PendingNondeterminism = new(StringComparer.Ordinal)
        {
        };

        /// <summary>The theory rows of the admin pass: Command (its admin subs only) and the Admin family.</summary>
        public static IEnumerable<object[]> AdminFamilies => new[] { "0x001E", "0x001F" }.Select(k => new object[] { k });

        [Theory]
        [MemberData(nameof(Families))]
        public void Family_MatchesTheGolden(string family)
        {
            SweepCatalog.Family f = SweepCatalog.Get(family);
            MatchSweep($"Sweep/{f.GoldenName}", f, Cases(f), admins: false,
                $"Sub sweep of family {f.Key} {f.Name} ({(f.WidthBytes == 0 ? "no" : f.Width)} sub-opcode, width from: {f.WidthSource}): per case 'sub body: A <packets to the sender> "
                + "B <packets to the observer> | unanswered | thrown | log levels | closed', then the packets (SubSweepGoldenTests).");
        }

        /// <summary>
        /// The admin pass (see the class summary): the family's admin cases (<see cref="AdminCases"/>) with both players
        /// admins, recorded as <c>Golden/Sweep/Admin/&lt;base&gt;-&lt;name&gt;.txt</c> in the same form as the plain pass.
        /// </summary>
        [Theory]
        [MemberData(nameof(AdminFamilies))]
        public void AdminFamily_MatchesTheGolden(string family)
        {
            SweepCatalog.Family f = SweepCatalog.Get(family);
            MatchSweep($"Sweep/Admin/{f.GoldenName}", f, AdminCases(f), admins: true,
                $"Admin pass of the sub sweep, family {f.Key} {f.Name} ({f.Width} sub-opcode, width from: {f.WidthSource}): both players "
                + "are admins (SweepRecorder.AdminEntries); lines as in the plain sweep (SubSweepGoldenTests.AdminFamily_MatchesTheGolden).");
        }

        /// <summary>
        /// The cases of the admin pass: for Command 0x1E those whose sub is an admin command of the client's packet-id
        /// table (<see cref="SweepCatalog.AdminCommandSubs"/>) or one of the plain Command subs the server gates as an
        /// admin command (<see cref="SweepCatalog.ServerAdminCommandSubs"/>), for any other family (the Admin family
        /// 0x1F) all of them.
        /// </summary>
        internal static List<SweepRecorder.Case> AdminCases(SweepCatalog.Family family)
        {
            HashSet<long> admin = SweepCatalog.AdminCommandSubs.Concat(SweepCatalog.ServerAdminCommandSubs).ToHashSet();
            return Cases(family).Where(c => family.Base != 0x1E || c.Sub is long sub && admin.Contains(sub)).ToList();
        }

        /// <summary>
        /// Every case of a family, in golden order: for a family with a sub-opcode first the packet with the base only
        /// (<see cref="BaseOnly"/>), then the subs ascending, each with the canned bodies, then the fixtures.
        /// </summary>
        internal static List<SweepRecorder.Case> Cases(SweepCatalog.Family family)
        {
            IEnumerable<long?> subs = family.SubsToFeed()
                .Concat(SweepFixtures.All.Where(x => x.Family == family.Base).Select(x => x.Sub))
                .Distinct().OrderBy(s => s);
            var cases = new List<SweepRecorder.Case>();
            if (family.WidthBytes > 0 && !PendingNondeterminism.ContainsKey($"{family.Key} - {BaseOnly}"))
                cases.Add(new SweepRecorder.Case(null, BaseOnly, family.Wire(null, Array.Empty<byte>())));
            foreach (long? sub in subs)
            {
                IEnumerable<(string Name, byte[] Body)> bodies = Canned
                    .Concat(SweepFixtures.For(family.Base, sub).Select(x => ("fixture:" + x.Name, x.Body)));
                foreach ((string name, byte[] body) in bodies)
                    if (!PendingNondeterminism.ContainsKey($"{family.Key} {family.Show(sub)} {name}"))
                        cases.Add(new SweepRecorder.Case(sub, name, family.Wire(sub, body)));
            }
            return cases;
        }

        /// <summary>
        /// Records a family's cases twice (a warm-up pass, see the class summary, then the compared one) and compares
        /// the second with the golden <paramref name="name"/>. A case of the compared pass whose background work did not
        /// settle in time (<see cref="SweepRecorder.SettleVariable"/>) is never recorded, and a golden difference then
        /// says that the timeout, a machine-load flake, is the likely cause.
        /// </summary>
        private static void MatchSweep(string name, SweepCatalog.Family f, List<SweepRecorder.Case> cases, bool admins, string description)
        {
            string text = null;
            List<string> timeouts = null;
            SweepEnvironment.Pinned(() => SweepRecorder.Watching(() =>
            {
                Record(f, cases, admins);           // warm-up pass, not compared
                SweepRecorder.TakeTimeouts();       // a slow warm-up does not count
                text = Record(f, cases, admins);
                timeouts = SweepRecorder.TakeTimeouts();
            }));
            if (timeouts.Count > 0 && Golden.Recording)
                Assert.Fail($"Golden '{name}' not recorded: {SweepRecorder.TimeoutNote(timeouts)}");
            try
            {
                Golden.MatchText(name, text, description);
            }
            catch (XunitException e) when (timeouts.Count > 0)
            {
                throw new XunitException(e.Message + "\n" + SweepRecorder.TimeoutNote(timeouts));
            }
        }

        private static string Record(SweepCatalog.Family family, List<SweepRecorder.Case> cases, bool admins = false)
        {
            var text = new StringBuilder();
            foreach (SweepRecorder.Case c in cases)
                foreach (string line in SweepRecorder.Run(family, c, admins))
                    text.Append(line).Append('\n');
            return text.ToString();
        }

        // ------------------------------------------------------------------------------------------------ the table

        /// <summary>The table lists every family the server has a client model for (a legacy model that reads, or a new-form
        /// model of the client-to-server direction), so no handled family goes unswept.</summary>
        [Fact]
        public void TheTable_HasEveryFamilyTheServerReads()
        {
            FakeWorld.EnsureMessageTable();
            HashSet<ushort> families = SweepCatalog.Families.Select(f => f.Base).ToHashSet();
            List<string> missing = ProtocolAssembly.Assembly.GetTypes()
                .Select(t => (Type: t, Attribute: t.GetCustomAttribute<ZoneMessageAttribute>()))
                .Where(x => x.Attribute != null && (x.Attribute.IsLegacy()
                    ? typeof(IReadable).IsAssignableFrom(x.Type) : x.Attribute.Direction != Direction.ToClient))
                .Where(x => !families.Contains(x.Attribute.IsLegacy() ? BaseOf(x.Attribute.Opcode) : (ushort)x.Attribute.Family))
                .Select(x => $"{x.Type.Name} ({x.Attribute.Opcode})").ToList();
            Assert.True(missing.Count == 0, "client models whose family is not in client-subs-695.tsv: " + string.Join(", ", missing));
        }

        /// <summary>
        /// Where the table says the server's model reads the sub, the server reads it in that width: the new-form dispatcher
        /// once a family has moved (the old legacy SubRequest8 / 16 / 32 models are all retired),
        /// which reads the sub with the family's width in <see cref="ZoneFamilies"/>. A family has moved when it has a
        /// [ZoneFamily] handler class or client-to-server models; its legacy SubRequestN model may then be retired
        /// (docs/packets/recipe.md "Retire") and this check reads the width from the family table instead.
        /// </summary>
        [Fact]
        public void TheTablesWidths_AreWhatTheServerReads()
        {
            FakeWorld.EnsureMessageTable();
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            ZoneMessageRegistry registry = ZoneMessageManager.Instance.Registry;
            var wrong = new List<string>();
            int checkedFamilies = 0, movedFamilies = 0;
            foreach (SweepCatalog.Family f in SweepCatalog.Families.Where(f => f.WidthSource == "model"))
            {
                var opcode = (ZoneMessageOpcode)(uint)((f.Base & 0xFF) << 8 | f.Base >> 8);
                IReadable model = ZoneMessageManager.Instance.GetZoneMessage(opcode, ClientProtocol.LandmarkClientProtocol_709);
                var family = (ZoneBase)f.Base;
                bool moved = Enum.IsDefined(family) && (dispatcher.FamilyClasses.Contains(family) || registry.HasModels(family, Direction.ToServer));
                // A legacy model with its own reader (Voice, Teleport ...): the table says what it reads. (The old SubRequest8 /
                // 16 / 32 carriers, whose sub width this read from the type, are gone since Phase 5 core step 5.)
                string width = null;
                string reader = model?.GetType().Name;
                if (model == null && moved)
                {
                    // A retired family: the dispatcher reads its header with the family table's width.
                    width = ZoneFamilies.All[family].Width switch
                    {
                        SubWidth.U8 => "u8",
                        SubWidth.U16 => "u16",
                        SubWidth.U32 => "u32",
                        SubWidth w => w.ToString(),
                    };
                    reader = $"the dispatcher (ZoneFamilies {family})";
                    movedFamilies++;
                }
                if (model == null && !moved)
                    wrong.Add($"{f.Key}: no model and no [ZoneFamily] class or client models");
                else if (width != null && width != f.Width)
                    wrong.Add($"{f.Key}: table {f.Width}, {reader} reads {width}");
                if (width != null)
                    checkedFamilies++;
            }
            Assert.True(wrong.Count == 0, string.Join("; ", wrong));
            Assert.True(checkedFamilies >= 30, $"only {checkedFamilies} families checked");
            // At least one family is checked through the family table (FirstTimeEvent 0x6D retired its legacy model).
            Assert.True(movedFamilies >= 1, "no retired family checked");
        }

        /// <summary>Every sweep golden file belongs to a family of the table (a renamed family leaves no stale file).</summary>
        [Fact]
        public void EveryGoldenFile_BelongsToAFamily()
        {
            string folder = Path.Combine(Golden.Folder, "Sweep");
            HashSet<string> expected = SweepCatalog.Families.Select(f => f.GoldenName + ".txt").ToHashSet(StringComparer.Ordinal);
            List<string> stale = Directory.Exists(folder)
                ? Directory.EnumerateFiles(folder, "*.txt").Select(Path.GetFileName).Where(n => !expected.Contains(n)).ToList()
                : new List<string>();
            Assert.True(stale.Count == 0, "sweep goldens without a family in client-subs-695.tsv: " + string.Join(", ", stale));
            // The admin pass: exactly one file per row of AdminFamilies.
            string admin = Path.Combine(folder, "Admin");
            HashSet<string> adminExpected = AdminFamilies.Select(r => SweepCatalog.Get((string)r[0]).GoldenName + ".txt")
                .ToHashSet(StringComparer.Ordinal);
            List<string> adminFiles = Directory.Exists(admin)
                ? Directory.EnumerateFiles(admin, "*.txt").Select(Path.GetFileName).ToList()
                : new List<string>();
            Assert.True(adminFiles.All(adminExpected.Contains), "admin sweep goldens without a row in AdminFamilies: "
                + string.Join(", ", adminFiles.Where(n => !adminExpected.Contains(n))));
        }

        /// <summary>The case list is what the class summary promises (a guard for the sweep's own inputs).</summary>
        [Fact]
        public void TheCases_CoverEverySubWithTheCannedBodiesAndTheFixtures()
        {
            SweepCatalog.Family claims = SweepCatalog.Get("0x00F9");
            Assert.Equal("u8", claims.Width);
            Assert.Equal(1 + 256 * Canned.Length, Cases(claims).Count);
            Assert.Null(Cases(claims)[0].Sub);
            Assert.Equal(BaseOnly, Cases(claims)[0].BodyName);
            Assert.Equal("F900", Convert.ToHexString(Cases(claims)[0].Wire));
            Assert.Equal(new[] { "empty", "zero1", "zero2", "zero4", "zero7", "zero64", "ff64" },
                Cases(claims).Skip(1).Take(Canned.Length).Select(c => c.BodyName).ToArray());
            SweepCatalog.Family command = SweepCatalog.Get("0x001E");
            List<SweepRecorder.Case> commandCases = Cases(command);
            Assert.Contains(commandCases, c => c.Sub == 0x5B && c.BodyName == "fixture:random-roll");
            Assert.Equal(1 + command.SubsToFeed().Count * Canned.Length + 1, commandCases.Count);
            // The admin pass: every admin command of the client's table is a Command row of the sweep's table, fed with
            // the three canned bodies; the Admin family is fed whole.
            Assert.Equal(284, SweepCatalog.AdminCommandSubs.Count);
            Assert.Equal(0x3EB, SweepCatalog.AdminCommandSubs[0]);
            Assert.Equal(0x50F, SweepCatalog.AdminCommandSubs[^1]);
            Assert.True(SweepCatalog.AdminCommandSubs.All(s => command.SubsToFeed().Contains(s)), "an admin command sub is not a Command row");
            Assert.Equal(new long[] { 0x3EA, 0x4FA }, SweepCatalog.ServerAdminCommandSubs);
            Assert.True(SweepCatalog.ServerAdminCommandSubs.All(s => command.SubsToFeed().Contains(s) && !SweepCatalog.AdminCommandSubs.Contains(s)),
                "a server-gated admin sub is not a plain Command row");
            Assert.Equal((SweepCatalog.AdminCommandSubs.Count + 2) * Canned.Length, AdminCases(command).Count);
            SweepCatalog.Family adminFamily = SweepCatalog.Get("0x001F");
            Assert.Equal(Cases(adminFamily).Count, AdminCases(adminFamily).Count);
            SweepCatalog.Family keepAlive = SweepCatalog.Get("0x0063");
            Assert.Equal(new[] { "empty", "zero1", "zero2", "zero4", "zero7", "zero64", "ff64", "fixture:keep-alive-2000", "fixture:keep-alive-5000" },
                Cases(keepAlive).Select(c => c.BodyName).ToArray());
            // The wire form: base little endian, then the sub in the family's width.
            Assert.Equal("0C010500000001", Convert.ToHexString(SweepCatalog.Get("0x010C").Wire(5, new byte[] { 1 })));
            Assert.Equal("1E005B00", Convert.ToHexString(command.Wire(0x5B, Array.Empty<byte>())));
            Assert.Equal("260001000000", Convert.ToHexString(SweepCatalog.Get("0x0026").Wire(1, Array.Empty<byte>())));
            Assert.Empty(PendingNondeterminism.Keys.Where(k => !SweepCatalog.Families.Any(f => k.StartsWith(f.Key + " ", StringComparison.Ordinal))));
        }

        /// <summary>The family base of an opcode enum value (its first two wire bytes, read as the client's u16).</summary>
        private static ushort BaseOf(ZoneMessageOpcode opcode)
        {
            string hex = ((uint)opcode).ToString("X");
            if (hex.Length % 2 != 0)
                hex = "0" + hex;
            byte[] bytes = Convert.FromHexString(hex.PadLeft(4, '0'));
            return (ushort)(bytes[0] | bytes[1] << 8);
        }
    }
}
