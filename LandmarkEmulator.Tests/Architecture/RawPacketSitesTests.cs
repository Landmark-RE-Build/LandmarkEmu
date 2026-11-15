namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// Ratchet R0 (a), raw packet sites (docs/refactor-plan.md, "Phase 2", the ratchets): counts the places that build,
    /// send or pick apart packet bytes by hand instead of through a packet model, per lane, and compares the
    /// counts with <see cref="BaselineFile"/>. The rework turns these sites into models one family at a time; the
    /// count of a group may only fall (<see cref="Ratchet"/> has the rules and the file format).
    /// <para>
    /// What is counted, in the code only (comments and string literals are skipped, <see cref="SourceText"/>), in every
    /// <c>.cs</c> file of <see cref="Scanned"/> outside the message models (the login, gateway and shared models in their
    /// projects' <c>Network/Message/Model/</c>, and the zone models' own project <c>LandmarkEmulator.Protocol</c>, where
    /// they live since step W0.3): see <see cref="Kinds"/>.
    /// </para>
    /// <para>
    /// Groups: one per lane (since step W0.8, so a lane works only in its own block): the lane that owns the
    /// site's file in <c>tools/refactor/lanes.tsv</c> (<see cref="Lanes"/>), <c>core</c> for the files no lane edits
    /// (the session, the Player, the other projects' hosts and the shared code). A site that moves between two lanes'
    /// files lowers the one line and raises the other by the same amount in one commit.
    /// </para>
    /// <para>
    /// The allow-list (rewrite step W3.6, <see cref="AllowListFile"/>): the sites that stay raw, each (file, kind) with its
    /// exact count and a reason, one block per lane. They are not counted in <see cref="BaselineFile"/>. The raw send API
    /// is closed (<see cref="ClosedKinds"/>): every raw send left is on the allow-list, and the send members are internal.
    /// Since rewrite step H7b every raw site left is on the allow-list, each with its category (<see cref="Reasons"/>):
    /// <see cref="BaselineFile"/> has no count line, so a site the allow-list does not name fails
    /// (<see cref="EveryRawSite_IsOnTheAllowList"/>).
    /// </para>
    /// </summary>
    public class RawPacketSitesTests
    {
        /// <summary>The committed counts.</summary>
        public const string BaselineFile = "LandmarkEmulator.Tests/Architecture/raw-packet-sites.txt";

        /// <summary>The sites that stay raw by design, per (file, kind), with the reason (rewrite step W3.6).</summary>
        public const string AllowListFile = "LandmarkEmulator.Tests/Architecture/raw-packet-allowlist.txt";

        /// <summary>
        /// The reasons an allow-list line may give (the word before its colon; the file's header says what each means): the
        /// categories of rewrite step H7b (format: a file-format reader or writer; codec: codec infrastructure; tunnel and
        /// relay; dev: a developer tool; decision: an open decision the text names) and W3.6's transport.
        /// </summary>
        internal static readonly string[] Reasons = { "format", "codec", "transport", "tunnel", "relay", "dev", "decision" };

        /// <summary>
        /// The kinds of the raw send API, closed since rewrite step W3.6: none of them has a line in <see cref="BaselineFile"/>,
        /// so a site of one is on the allow-list or fails.
        /// </summary>
        internal static readonly string[] ClosedKinds = { "enqueue-raw", "enqueue-all-raw", "send-raw", "raw-message" };

        /// <summary>The projects whose code is scanned: every project that sends, receives or relays game packets.</summary>
        internal static readonly string[] Scanned =
        {
            "LandmarkEmulator.AuthServer",
            "LandmarkEmulator.CommerceServer",
            "LandmarkEmulator.Definitions",
            "LandmarkEmulator.EnvServer",
            "LandmarkEmulator.EnvServer.Core",
            "LandmarkEmulator.Gateway",
            "LandmarkEmulator.GatewayServer",
            "LandmarkEmulator.Internal",
            "LandmarkEmulator.Parser",
            "LandmarkEmulator.Shared",
            "LandmarkEmulator.SocialServer",
            "LandmarkEmulator.WorldChannel",
            "LandmarkEmulator.WorldServer",
        };

        /// <summary>The projects of the solution that are not scanned, each with the reason.</summary>
        internal static readonly Dictionary<string, string> NotScanned = new()
        {
            ["LandmarkEmulator.Protocol"] = "the packet models' own project: raw reads and writes belong there",
            ["LandmarkEmulator.Tests"] = "tests build client packets by hand on purpose",
            ["LandmarkEmulator.Database"] = "database code, no packets",
            ["LandmarkEmulator.Database.Auth"] = "database code, no packets",
            ["LandmarkEmulator.Database.Character"] = "database code, no packets",
            ["LandmarkEmulator.Database.Social"] = "database code, no packets",
            ["LandmarkEmulator.Database.World"] = "database code, no packets",
            ["LandmarkEmulator.ClientLaunch"] = "starts the client: sign-in maths and in-memory patches, no game packets",
            ["LandmarkEmulator.LaunchPad"] = "the launcher application, no game packets",
            ["LandmarkEmulator.PatchPacks"] = "the update-pack file format, no game packets",
            ["LandmarkEmulator.WebAPI"] = "the web sign-in and patch host (HTTP), no game packets",
            ["LandmarkLocal"] = "the local-play launcher, no game packets",
            ["LandmarkLocal.Core"] = "the local-play launcher, no game packets",
        };

        /// <summary>
        /// An optional namespace (or <c>global::</c> alias) in front of a type name in a constructor call, as in
        /// <c>new LandmarkEmulator.Shared.Network.GamePacketWriter(</c> or <c>new global::LandmarkEmulator.Shared.Network.GamePacketReader(</c>.
        /// </summary>
        private const string Qualified = @"(?:global\s*::\s*)?(?:[A-Za-z_]\w*\s*\.\s*)*";

        /// <summary>
        /// A target-typed constructor of <paramref name="type"/>: a declaration that names the type and is given
        /// <c>new(</c> (<c>GamePacketWriter w = new();</c>, <c>private readonly GamePacketReader r = new(body);</c>,
        /// <c>RawZoneMessage m = new() { ... }</c>), counted like <c>new Type(</c> (Phase 6).
        /// </summary>
        private static string TargetTyped(string type) => @"\b" + Qualified + type + @"\s*\??\s+@?[A-Za-z_]\w*\s*=\s*new\s*\(";

        /// <summary>The kinds of raw site: (name in the baseline file, what it matches in code).</summary>
        internal static readonly (string Kind, Regex Pattern, int Arguments)[] Kinds =
        {
            // A body written field by field: a writer of its own, or the GamePacketWriter.Build(write) helper. The type
            // may be written with its namespace or global:: (Phase 5 core step 5: such constructors were not counted).
            ("new-writer", new Regex(@"\bnew\s+" + Qualified + @"GamePacketWriter\s*\(|" + TargetTyped("GamePacketWriter")), -1),
            ("writer-build", new Regex(@"\bGamePacketWriter\s*\.\s*Build\s*\("), -1),
            // A body read field by field.
            ("new-reader", new Regex(@"\bnew\s+" + Qualified + @"GamePacketReader\s*\(|" + TargetTyped("GamePacketReader")), -1),
            // A send of an opcode and bytes (the model form takes one argument), to one session or to a set of them.
            // A declaration ("void EnqueueMessage(") does not count; in the Player's own files the pass-throughs of the
            // send API do not either (PlayerPassThroughs).
            ("enqueue-raw", new Regex(@"(?<!\bvoid\s+)\bEnqueueMessage\s*\("), 2),
            ("enqueue-all-raw", new Regex(@"(?<!\bvoid\s+)\bEnqueueToAll\s*\("), 2),
            // A whole wire packet sent as bytes.
            ("send-raw", new Regex(@"(?<!\bvoid\s+)\bSendRaw\s*\("), -1),
            // Bytes wrapped as a zone message (rewrite step W3.6): the one public way to send bytes once the raw send API
            // became internal (ZonePacket.Of, then Send). A target-typed new() of a declaration that names the type counts
            // too; one with no type in sight (an argument, a return) is not seen, so write the type there.
            ("raw-message", new Regex(@"\bnew\s+" + Qualified + @"RawZoneMessage\b|" + TargetTyped("RawZoneMessage")), -1),
            // Fields read or written by hand (BitConverter.ToString is a hex dump for a log line, not counted).
            ("bitconverter-read", new Regex(@"\bBitConverter\s*\.\s*To(?!String\b)\w+\s*\("), -1),
            ("bitconverter-bytes", new Regex(@"\bBitConverter\s*\.\s*GetBytes\s*\("), -1),
            ("binary-primitives", new Regex(@"\bBinaryPrimitives\s*\.\s*\w+\s*\("), -1),
            // A body (or part of one) written as hex.
            ("hex-body", new Regex(@"\bConvert\s*\.\s*FromHexString\s*\("), -1),
            // A model turned into wire bytes by hand in game code (Phase 4 core step 3), to be sent or measured as bytes
            // instead of through Send / SendImmediate. Only under WorldServer Game/ (KindScopes): the services tunnel
            // whole packets with it on purpose.
            ("zonewire-encode", new Regex(@"\bZoneWire\s*\.\s*Encode\s*\("), -1),
        };

        /// <summary>The kinds counted only under one folder (repository-relative prefix); every other kind everywhere.</summary>
        internal static readonly Dictionary<string, string> KindScopes = new()
        {
            ["zonewire-encode"] = "LandmarkEmulator.WorldServer/Game/",
        };

        /// <summary>The kind is counted in the file at <paramref name="path"/> (<see cref="KindScopes"/>).</summary>
        internal static bool Counted(string path, string kind)
            => !KindScopes.TryGetValue(kind, out string prefix) || path.StartsWith(prefix, StringComparison.Ordinal);

        /// <summary>
        /// The patterns of <see cref="Kinds"/> that the Player's own files (<see cref="IsPlayerFile"/>) are scanned with
        /// instead: there a pass-through of the send API is not a site, a member that only hands its own parameters on to
        /// the session's member of the same name (<c>void EnqueueMessage(...) =&gt; Session.EnqueueMessage(</c>, the Player
        /// facade of rewrite step P2). The raw site is its caller, counted there. Anywhere else such a forwarder is a site
        /// like any other call.
        /// </summary>
        internal static readonly Dictionary<string, Regex> PlayerPassThroughs = new()
        {
            ["enqueue-raw"] = new Regex(@"(?<!\bvoid\s+)(?<!" + PassThrough("EnqueueMessage") + @")\bEnqueueMessage\s*\("),
            ["send-raw"] = new Regex(@"(?<!\bvoid\s+)(?<!" + PassThrough("SendRaw") + @")\bSendRaw\s*\("),
        };

        /// <summary>The Player's files: <c>LandmarkEmulator.WorldServer/Game/Entities/Player*.cs</c> (repository-relative).</summary>
        internal static bool IsPlayerFile(string path)
            => Regex.IsMatch(path, @"^LandmarkEmulator\.WorldServer/Game/Entities/Player[^/]*\.cs$");

        /// <summary>The pattern a kind is matched with in the file at <paramref name="path"/>.</summary>
        internal static Regex PatternFor(string path, string kind, Regex pattern)
            => IsPlayerFile(path) && PlayerPassThroughs.TryGetValue(kind, out Regex player) ? player : pattern;

        /// <summary>
        /// The text before a pass-through's call, <c>void Name(parameters) =&gt; Session.</c>: an expression-bodied member
        /// of the same name that forwards to the session (used as a negative lookbehind in <see cref="PlayerPassThroughs"/>).
        /// </summary>
        private static string PassThrough(string name) => @"\bvoid\s+" + name + @"\s*\([^()]*\)\s*=>\s*Session\s*\.\s*";

        private const string Header =
            "Ratchet R0 (a): raw packet sites per lane: one block each, the lane of the site's file in tools/refactor/lanes.tsv\n"
            + "(since step W0.8; LandmarkEmulator.Tests/Architecture/RawPacketSitesTests.cs; docs/refactor-plan.md, \"Phase 2\",\n"
            + "the ratchets). A count may only fall; it never rises: new code uses a model.\n"
            + "\n"
            + "Kinds: new-writer / writer-build (a body written by hand), new-reader (read by hand), enqueue-raw /\n"
            + "enqueue-all-raw (EnqueueMessage / EnqueueToAll with an opcode and bytes), send-raw (SendRaw), raw-message (new\n"
            + "RawZoneMessage), bitconverter-read (BitConverter.To*), bitconverter-bytes (BitConverter.GetBytes), binary-primitives\n"
            + "(BinaryPrimitives.*), hex-body (Convert.FromHexString), zonewire-encode (ZoneWire.Encode, in WorldServer Game/ only).\n"
            + "\n"
            + "Rewrite step H7b: every raw site left is on raw-packet-allowlist.txt, each (file, kind) with its exact count, its\n"
            + "category and reason (format, codec, transport, tunnel, relay, dev, decision), so this file has no count line: a raw\n"
            + "site the allow-list does not name fails here. When a site goes, lower or remove its allow-list line.\n"
            + "\n"
            + "Before: W3.6 closed the raw send API (enqueue-raw, enqueue-all-raw, send-raw and raw-message are on the allow-list\n"
            + "only). Phase 5 core step 5 (a tooling fix, the one rise of this file): new-writer / new-reader also count a\n"
            + "constructor whose type is written with its namespace or global::; the one site this newly counted was the vault\n"
            + "writer in L12's DevCommands.Items.cs, allow-listed since W3.6.";

        internal static readonly Ratchet Counts = new(BaselineFile, Header, Kinds.Select(k => k.Kind).ToList(), Count);

        /// <summary>The group a repository-relative path belongs to: its lane (see the class comment).</summary>
        internal static string GroupOf(string path) => Lanes.Of(path);

        private static bool IsModel(string path) => path.Contains("/Network/Message/Model/", StringComparison.Ordinal);

        /// <summary>Every raw site of the scanned code, allow-listed or not: (repository-relative path, kind), one per site.</summary>
        private static readonly Lazy<List<(string Path, string Kind)>> AllSites = new(Scan);

        private static List<(string Path, string Kind)> Scan()
        {
            var found = new List<(string Path, string Kind)>();
            foreach (string path in Scanned.SelectMany(p => Repo.SourcesUnder(p)).Where(p => !IsModel(p)))
            {
                string code = SourceText.Code(File.ReadAllText(Repo.PathOf(path.Split('/'))));
                foreach ((string kind, Regex pattern, int arguments) in Kinds.Where(k => Counted(path, k.Kind)))
                    foreach (Match m in PatternFor(path, kind, pattern).Matches(code))
                    {
                        if (arguments >= 0 && SourceText.ArgumentCount(code, m.Index + m.Length - 1) != arguments)
                            continue;
                        found.Add((path, kind));
                    }
            }
            return found;
        }

        /// <summary>The sites the lanes' counts are made of: every site whose (file, kind) the allow-list does not name.</summary>
        private static Dictionary<(string Group, string Kind), List<string>> Count()
        {
            HashSet<(string Path, string Kind)> allowed = AllowList.Value.Select(a => (a.Path, a.Kind)).ToHashSet();
            var found = new Dictionary<(string Group, string Kind), List<string>>();
            foreach ((string path, string kind) in AllSites.Value.Where(s => !allowed.Contains(s)))
            {
                string group = GroupOf(path);
                if (!found.TryGetValue((group, kind), out List<string> list))
                    found[(group, kind)] = list = new List<string>();
                list.Add(path);
            }
            return found;
        }

        /// <summary>One line of <see cref="AllowListFile"/>.</summary>
        internal sealed record Allowed(int Line, string Lane, string Path, string Kind, int Count, string Reason, string Text);

        /// <summary>The allow-list's lines (<see cref="ParseAllowList"/>).</summary>
        internal static readonly Lazy<List<Allowed>> AllowList
            = new(() => ParseAllowList(File.ReadAllLines(Repo.PathOf(AllowListFile.Split('/')))));

        private static readonly Regex AllowLine = new(@"^(\S+)\s+(\S+)\s+(\S+)\s+(\d+)\s+([a-z]+):\s*(\S.*)$");

        /// <summary>
        /// The lines of the allow-list: <c>#</c> lines are comments; every other non-empty line is
        /// <c>&lt;lane&gt; &lt;path&gt; &lt;kind&gt; &lt;count&gt; &lt;reason&gt;: &lt;text&gt;</c>. A line of another shape throws.
        /// </summary>
        internal static List<Allowed> ParseAllowList(string[] lines)
        {
            var result = new List<Allowed>();
            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n].Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                Match m = AllowLine.Match(line);
                if (!m.Success)
                    throw new FormatException($"{AllowListFile} line {n + 1}: expected \"<lane> <path> <kind> <count> <reason>: <text>\", got \"{line}\"");
                result.Add(new Allowed(n + 1, m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value,
                    int.Parse(m.Groups[4].Value, NumberStyles.None, CultureInfo.InvariantCulture), m.Groups[5].Value, m.Groups[6].Value));
            }
            return result;
        }

        [Fact]
        public void EveryProject_IsScannedOrExcludedWithAReason()
        {
            List<string> projects = Regex.Matches(Repo.Read("LandmarkEmulator.sln"), "\"([^\"\\\\]+)\\\\[^\"\\\\]+\\.csproj\"")
                .Select(m => m.Groups[1].Value).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToList();
            Assert.True(projects.Count > 20, $"{projects.Count} projects found in LandmarkEmulator.sln");
            Assert.Empty(projects.Where(p => !Scanned.Contains(p) && !NotScanned.ContainsKey(p)),
                "projects neither scanned nor excluded: add each to Scanned, or to NotScanned with the reason");
            Assert.Empty(Scanned.Concat(NotScanned.Keys).Where(p => !projects.Contains(p)), "listed projects not in the solution");
            Assert.Empty(Scanned.Where(NotScanned.ContainsKey), "projects both scanned and excluded");
        }

        [Fact]
        public void TheScan_FindsTheKnownRawSites()
        {
            // A wrong root or a broken pattern would make the ratchet pass vacuously. Three guards that do not depend on
            // how many sites the lanes have left (Phase 4 core-unblock: a lane that converts the last site of a kind
            // removes the kind's line, and the total keeps falling towards 0):
            // - the scan reads the solution's sources (a wrong root reads none);
            // - every kind the allow-list still names is found (a kind with no line left may be 0, as the Falls check
            //   then also expects);
            // - every pattern finds its one site in a sample that has one site of each kind
            //   (TheScan_FindsOneSiteOfEachKindInASample).
            int files = Scanned.SelectMany(p => Repo.SourcesUnder(p)).Count(p => !IsModel(p));
            Assert.True(files > 500, $"{files} source files scanned");
            // Since rewrite step H7b the counts are the allow-list's (the baseline has no line): a kind it names must be found.
            Dictionary<string, int> totals = Kinds.ToDictionary(k => k.Kind, k => AllSites.Value.Count(s => s.Kind == k.Kind));
            Dictionary<string, int> allowed = Kinds.ToDictionary(k => k.Kind,
                k => Counts.Baseline.Where(b => b.Key.Kind == k.Kind).Sum(b => b.Value)
                    + AllowList.Value.Where(a => a.Kind == k.Kind).Sum(a => a.Count));
            foreach ((string kind, _, _) in Kinds)
                Assert.True(totals[kind] > 0 || allowed[kind] == 0, $"no {kind} site found, the baseline and the allow-list have {allowed[kind]}");
        }

        /// <summary>
        /// Every kind's pattern finds the one site of that kind in a sample source (the patterns' own vacuity check, which
        /// holds however few sites the code has left).
        /// </summary>
        [Fact]
        public void TheScan_FindsOneSiteOfEachKindInASample()
        {
            var sample = new Dictionary<string, string>
            {
                ["new-writer"] = "var w = new GamePacketWriter();",
                ["writer-build"] = "byte[] b = GamePacketWriter.Build(w => w.Write(1));",
                ["new-reader"] = "var r = new GamePacketReader(body);",
                ["enqueue-raw"] = "session.EnqueueMessage(ZoneMessageOpcode.Ping, body);",
                ["enqueue-all-raw"] = "viewers.EnqueueToAll(ZoneMessageOpcode.Ping, body);",
                ["send-raw"] = "session.SendRaw(packet);",
                ["raw-message"] = "var m = new RawZoneMessage { Opcode = ZoneMessageOpcode.Ping };",
                ["bitconverter-read"] = "uint v = BitConverter.ToUInt32(body, 0);",
                ["bitconverter-bytes"] = "byte[] g = BitConverter.GetBytes(guid);",
                ["binary-primitives"] = "uint p = BinaryPrimitives.ReadUInt32LittleEndian(body);",
                ["hex-body"] = "byte[] h = Convert.FromHexString(\"00\");",
                ["zonewire-encode"] = "byte[] e = ZoneWire.Encode(packet);",
            };
            Assert.Equal(Kinds.Select(k => k.Kind).OrderBy(k => k), sample.Keys.OrderBy(k => k));
            string code = SourceText.Code(string.Join("\n", sample.Values));
            foreach ((string kind, Regex pattern, int arguments) in Kinds)
            {
                int hits = pattern.Matches(code).Count(m => arguments < 0 || SourceText.ArgumentCount(code, m.Index + m.Length - 1) == arguments);
                Assert.True(hits == 1, $"{kind}: {hits} sites in the sample");
            }
        }

        /// <summary>
        /// A constructor whose type carries its namespace or the global:: alias is a site too (Phase 5 core step 5: the
        /// vault writer in DevCommands.Items.cs was written that way and not counted), and so is a target-typed new() of
        /// a declaration that names the type (Phase 6).
        /// </summary>
        [Theory]
        [InlineData("new-writer", "var w = new LandmarkEmulator.Shared.Network.GamePacketWriter(output);")]
        [InlineData("new-writer", "var w = new global::LandmarkEmulator.Shared.Network.GamePacketWriter();")]
        [InlineData("new-reader", "var r = new LandmarkEmulator.Shared.Network.GamePacketReader(body);")]
        [InlineData("new-reader", "var r = new global::LandmarkEmulator.Shared.Network.GamePacketReader(body);")]
        // A target-typed new() of a declaration that names the type (Phase 6).
        [InlineData("new-writer", "GamePacketWriter w = new();")]
        [InlineData("new-writer", "private readonly LandmarkEmulator.Shared.Network.GamePacketWriter writer = new(output);")]
        [InlineData("new-reader", "GamePacketReader? r = new(body);")]
        [InlineData("raw-message", "RawZoneMessage m = new() { Opcode = ZoneMessageOpcode.Ping };")]
        public void AQualifiedConstructor_IsCounted(string kind, string source)
        {
            string code = SourceText.Code(source);
            foreach ((string name, Regex pattern, int arguments) in Kinds)
            {
                int hits = pattern.Matches(code).Count(m => arguments < 0 || SourceText.ArgumentCount(code, m.Index + m.Length - 1) == arguments);
                Assert.True(hits == (name == kind ? 1 : 0), $"{name}: {hits} sites in \"{source}\"");
            }
        }

        [Fact]
        public void TheScan_SkipsCommentsAndLiterals()
        {
            const string source = "// new GamePacketWriter(\n/* SendRaw(x) */ string s = \"EnqueueMessage(a, b)\";\n"
                + "string t = $\"{(ok ? \"BitConverter.ToInt32(\" : @\"x\"\"\")} Convert.FromHexString(\";\n"
                + "string u = \"\"\"\n BinaryPrimitives.ReadInt32LittleEndian(\n \"\"\"; char q = '\"';\n"
                + "session.EnqueueMessage(ZoneMessageOpcode.Ping, Build(w => { w.Write(1, 2); }));\n"
                + "session.EnqueueMessage(new Ping());\n";
            string code = SourceText.Code(source);
            Assert.Equal(source.Length, code.Length);
            foreach ((string kind, Regex pattern, int arguments) in Kinds)
            {
                List<Match> hits = pattern.Matches(code)
                    .Where(m => arguments < 0 || SourceText.ArgumentCount(code, m.Index + m.Length - 1) == arguments).ToList();
                Assert.Equal(kind == "enqueue-raw" ? 1 : 0, hits.Count, $"{kind} in the sample");
            }
        }

        [Theory]
        [InlineData("LandmarkEmulator.WorldServer/Game/Entities/Player.cs", 2)]
        [InlineData("LandmarkEmulator.WorldServer/Game/Entities/Player.Items.cs", 2)]
        [InlineData("LandmarkEmulator.WorldServer/Game/Social/Groups.cs", 3)]
        [InlineData("LandmarkEmulator.WorldServer/Game/Entities/NpcEntity.cs", 3)]
        [InlineData("LandmarkEmulator.SocialServer/Player.cs", 3)]
        public void APassThroughOfTheSendApi_IsNotASite_InThePlayerOnly(string path, int sites)
        {
            const string source = "public void EnqueueMessage(ZoneMessageOpcode opcode, byte[] data) => Session.EnqueueMessage(opcode, data);\n"
                + "public void SendRaw(byte[] packet) => Session.SendRaw(packet);\n"
                + "public void Other(ZoneMessageOpcode opcode, byte[] data) => Session.EnqueueMessage(opcode, data);\n"
                + "public void Relay(byte[] packet) => Session.SendRaw(packet);\n"
                + "player.EnqueueMessage(ZoneMessageOpcode.Ping, body);\n"
                + "player.SendRaw(packet);\n";
            string code = SourceText.Code(source);
            foreach ((string kind, Regex pattern, int arguments) in Kinds)
            {
                List<Match> hits = PatternFor(path, kind, pattern).Matches(code)
                    .Where(m => arguments < 0 || SourceText.ArgumentCount(code, m.Index + m.Length - 1) == arguments).ToList();
                // In the Player's files the two same-name pass-throughs do not count, the differently named forwarders and
                // the callers do (2 per kind); anywhere else the pass-throughs count too (3 per kind).
                Assert.Equal(kind is "enqueue-raw" or "send-raw" ? sites : 0, hits.Count, $"{kind} in the sample of {path}");
            }
        }

        /// <summary>
        /// The allow-list is well formed: a known kind and reason, a count above 0, the lane of the file, one line per
        /// (file, kind), one block per lane (decision B13).
        /// </summary>
        [Fact]
        public void TheAllowList_IsWellFormed()
        {
            List<Allowed> lines = AllowList.Value;
            Assert.NotEmpty(lines);
            var wrong = new List<string>();
            var lanesSeen = new List<string>();
            foreach (Allowed a in lines)
            {
                string at = $"line {a.Line} ({a.Path} {a.Kind})";
                if (!Kinds.Any(k => k.Kind == a.Kind))
                    wrong.Add($"{at}: unknown kind (kinds: {string.Join(", ", Kinds.Select(k => k.Kind))})");
                if (!Reasons.Contains(a.Reason))
                    wrong.Add($"{at}: unknown reason \"{a.Reason}\" (reasons: {string.Join(", ", Reasons)})");
                if (a.Count == 0)
                    wrong.Add($"{at}: a count of 0 is not written; remove the line");
                if (Lanes.Of(a.Path) != a.Lane)
                    wrong.Add($"{at}: the file is lane {Lanes.Of(a.Path)} in tools/refactor/lanes.tsv, the line says {a.Lane}");
                if (!File.Exists(Repo.PathOf(a.Path.Split('/'))))
                    wrong.Add($"{at}: no such file");
                if (lanesSeen.Count > 0 && lanesSeen[^1] != a.Lane && lanesSeen.Contains(a.Lane))
                    wrong.Add($"{at}: lane {a.Lane} has a second block (one block per lane)");
                if (lanesSeen.Count == 0 || lanesSeen[^1] != a.Lane)
                    lanesSeen.Add(a.Lane);
            }
            wrong.AddRange(lines.GroupBy(a => (a.Path, a.Kind)).Where(g => g.Count() > 1)
                .Select(g => $"{g.Key.Path} {g.Key.Kind} is listed {g.Count()} times"));
            Assert.Empty(wrong, $"{AllowListFile} lines");
        }

        /// <summary>
        /// Every allow-list line has exactly the sites its file has of its kind: one more fails (new raw code is a model, the
        /// list only shrinks), one fewer fails until the count is lowered (or the line removed) in the same commit.
        /// </summary>
        [Fact]
        public void TheAllowList_IsWhatTheCodeHas()
            => Assert.Empty(AllowList.Value
                    .Select(a => (Line: a, Found: AllSites.Value.Count(s => s.Path == a.Path && s.Kind == a.Kind)))
                    .Where(x => x.Found != x.Line.Count)
                    .Select(x => $"line {x.Line.Line}: {x.Line.Path} has {x.Found} {x.Line.Kind} site(s), the line says {x.Line.Count}"),
                $"{AllowListFile} counts (a rise is new raw code: use a model; a fall: lower the count or remove the line)");

        /// <summary>
        /// The raw send API is closed (rewrite step W3.6): no lane has a line of a send kind (<see cref="ClosedKinds"/>), so
        /// every raw send is on the allow-list, and the world server's byte senders are not public (the dev tools, the
        /// tunnels and the relay call them from inside the world server; code elsewhere has models to send).
        /// </summary>
        [Fact]
        public void TheRawSendApi_IsClosed()
        {
            Assert.Empty(Counts.Baseline.Keys.Where(k => ClosedKinds.Contains(k.Kind)).Select(k => $"{k.Group} {k.Kind}"),
                $"{BaselineFile} lines of a closed kind");
            Assert.Empty(Counts.Sites.Where(s => ClosedKinds.Contains(s.Key.Kind))
                    .Select(s => $"{s.Key.Group} {s.Key.Kind}: {string.Join(", ", s.Value.Distinct())}"),
                "raw sends outside the allow-list (send a model: Send, SendToAll, SendImmediate)");
            const BindingFlags members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (Type type in new[] { typeof(WorldSession), typeof(LandmarkEmulator.WorldServer.Game.Entities.Player) })
            {
                MethodInfo enqueue = type.GetMethod("EnqueueMessage", members, new[] { typeof(ZoneMessageOpcode), typeof(byte[]) });
                MethodInfo sendRaw = type.GetMethod("SendRaw", members, new[] { typeof(byte[]) });
                Assert.True(enqueue is { IsAssembly: true }, $"{type.Name}.EnqueueMessage(ZoneMessageOpcode, byte[]) is internal");
                Assert.True(sendRaw is { IsAssembly: true }, $"{type.Name}.SendRaw(byte[]) is internal");
            }
        }

        /// <summary>
        /// Every raw site left is on the allow-list with its category (rewrite step H7b): the baseline has no count line, so
        /// the count left is explained line by line, and <see cref="RawSites_DoNotRise"/> fails on any site the allow-list
        /// does not name.
        /// </summary>
        [Fact]
        public void EveryRawSite_IsOnTheAllowList()
        {
            Assert.Empty(Counts.Baseline.Select(b => $"{b.Key.Group} {b.Key.Kind} {b.Value}"),
                $"{BaselineFile} count lines (every raw site is on {AllowListFile} with its category and reason)");
            Assert.Equal(AllSites.Value.Count, AllowList.Value.Sum(a => a.Count));
        }

        [Fact]
        public void RawSites_DoNotRise()
            => Assert.Empty(Counts.Rises(), $"raw packet sites above {BaselineFile}, which has no count line since rewrite "
                + $"step H7b: every site left is on {AllowListFile} (new code builds or reads its packet through a model; a "
                + "site that moves to another file moves its allow-list line, with the same count, in the same commit)");

        [Fact]
        public void Baseline_IsLoweredWhenRawSitesFall()
            => Assert.Empty(Counts.Falls(), $"raw packet sites below {BaselineFile}: lower the baseline in this commit "
                + $"(edit the lines, or run the tests with {Ratchet.LowerVariable}=1)");
    }
}
