// ClientCoverageTests.cs: the client coverage list (rewrite step H7b; docs/refactor-plan.md "The ratchets"): every
// packet the 0.695 client sends (Tests/Data/client-subs-695.tsv) is answered by the server or listed in
// client-coverage.txt with what the server does with it instead, so the coverage is visible and can only grow.
namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// The client coverage list (rewrite step H7b): every client-to-server row of <c>Tests/Data/client-subs-695.tsv</c>
    /// (direction <c>C&gt;S</c> or <c>both</c>; a row whose sub is not a compiled constant, <c>-</c> in a family with a
    /// sub-opcode, has no number to check and is left out) is either answered by the world server or a line of
    /// <see cref="ListFile"/>.
    /// <para>
    /// Answered: a pre-dispatch stage takes the packet before any model (the WorldEditing 0x10C relay, the telemetry
    /// reports of <c>Game.Operations.Telemetry.IsTelemetry</c>), or a new-form client model reads it and a handler takes
    /// that model. Every other packet is listed, with the reason (<see cref="Reasons"/>) the receive path gives it:
    /// <list type="bullet">
    ///   <item><c>nohandler</c>: a client model reads it, no handler takes it (counted unanswered);</item>
    ///   <item><c>fallback</c>: no model; the family's <c>[ZoneSubFallback]</c> gets it as a <c>SubMessage</c>;</item>
    ///   <item><c>legacy</c>: no new-form model; the legacy opcode path reads its model, and no handler takes it;</item>
    ///   <item><c>unread</c>: nothing reads it (no model, no fallback): counted unanswered.</item>
    /// </list>
    /// The list may only shrink: a packet that gets a handler takes its line off in the same commit
    /// (<see cref="TheList_HoldsOnlyUnansweredPackets"/>), and a packet that loses one fails until it is listed
    /// (<see cref="EveryUnansweredClientPacket_IsListed"/>). One block per lane: the packet's owner in
    /// <c>tools/refactor/packet-owners.tsv</c> (<see cref="PacketOwners.LaneOf"/>).
    /// </para>
    /// </summary>
    public sealed class ClientCoverageTests
    {
        /// <summary>The committed list.</summary>
        public const string ListFile = "LandmarkEmulator.Tests/Architecture/client-coverage.txt";

        /// <summary>What the server does with a listed packet (see the class comment).</summary>
        internal static readonly string[] Reasons = { "nohandler", "fallback", "legacy", "unread" };

        /// <summary>One unanswered client packet: (family, sub), its owner lane, the reason and a description.</summary>
        internal sealed record Unanswered(ushort Family, long? Sub, string Lane, string Reason, string Text)
        {
            public string Key => $"0x{Family:X} {Show(Sub)}";

            /// <summary>The line of <see cref="ListFile"/> for this packet.</summary>
            public string Line => $"{Lane}  0x{Family:X}  {Show(Sub)}  {Reason}: {Text}";
        }

        /// <summary>One line of <see cref="ListFile"/>.</summary>
        internal sealed record Listed(int Line, string Lane, ushort Family, long? Sub, string Reason, string Text)
        {
            public string Key => $"0x{Family:X} {Show(Sub)}";
        }

        private static string Show(long? sub) => sub is long v ? $"0x{v:X}" : "-";

        /// <summary>Every client-to-server row of the client's table: (family, sub), in table order, each once.</summary>
        private static IEnumerable<(SweepCatalog.Family Family, long? Sub, string ServerName)> ClientRows()
            => SweepCatalog.Families.SelectMany(f => f.Rows
                .Where(r => r.Direction is "C>S" or "both" && (r.Sub != null || f.WidthBytes == 0))
                .GroupBy(r => r.Sub)
                .OrderBy(g => g.Key)
                .Select(g => (f, g.Key, g.Select(r => r.ServerName).FirstOrDefault(n => n.Length > 0) ?? "")));

        private static readonly Lazy<(int Rows, List<Unanswered> Unanswered)> computed = new(Compute);

        private static (int, List<Unanswered>) Compute()
        {
            FakeWorld.EnsureMessageTable();
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            ZoneMessageRegistry registry = ZoneMessageManager.Instance.Registry;
            Dictionary<ZoneBase, string> fallbacks = Fallbacks();
            var result = new List<Unanswered>();
            int rows = 0;
            foreach ((SweepCatalog.Family f, long? sub, string serverName) in ClientRows())
            {
                rows++;
                byte[] wire = f.Wire(sub, new byte[64]);
                string named = serverName.Length > 0 ? $" ({serverName})" : "";
                // The pre-dispatch stages, in the receive path's order: BeforeOpcode (the WorldEditing bytes 0C 01), then,
                // for an opcode the codec knows, BeforeModel (the telemetry reports).
                if (f.Base == WorldEditingBase)
                    continue;
                (ZoneMessageOpcode? opcode, _) = ZoneOpcodeCodec.GetOpcode(wire);
                if (opcode is ZoneMessageOpcode known && Telemetry.IsTelemetry(known))
                    continue;
                var family = (ZoneBase)f.Base;
                uint? key = registry.Families.TryGetValue(family, out ZoneFamily table) && table.Width == SubWidth.None || sub == null
                    ? null : (uint)sub;
                string lane = PacketOwners.LaneOf(f.Base, sub);
                if (registry.TryGetModel(new ZoneMessageKey(family, key, Direction.ToServer), out Type model))
                {
                    if (!dispatcher.HandledModels.Contains(model))
                        result.Add(new Unanswered(f.Base, sub, lane, "nohandler", $"{model.Name} reads it, no handler takes it{named}"));
                    continue;
                }
                if (dispatcher.Decode(null, wire, Direction.ToServer).Outcome == ZoneDispatchOutcome.Fallback)
                {
                    result.Add(new Unanswered(f.Base, sub, lane, "fallback", $"{fallbacks[family]} gets it{named}"));
                    continue;
                }
                IReadable legacy = opcode is ZoneMessageOpcode o
                    ? ZoneMessageManager.Instance.GetZoneMessage(o, ClientProtocol.LandmarkClientProtocol_709) : null;
                result.Add(legacy != null
                    ? new Unanswered(f.Base, sub, lane, "legacy", $"the legacy path reads {legacy.GetType().Name}, no handler takes it{named}")
                    : new Unanswered(f.Base, sub, lane, "unread", (opcode is ZoneMessageOpcode n ? $"no model reads {n}" : "an opcode the codec does not know")
                        + $": counted unanswered{named}"));
            }
            return (rows, result);
        }

        /// <summary>WorldEditingBase 0x10C: taken whole by the BeforeOpcode stage (<see cref="TheWorldEditingStage_TakesItsFamily"/>).</summary>
        private const ushort WorldEditingBase = 0x10C;

        /// <summary>The family fallback of each [ZoneFamily] class of the world server: <c>Class.Method</c>.</summary>
        private static Dictionary<ZoneBase, string> Fallbacks()
        {
            var result = new Dictionary<ZoneBase, string>();
            foreach (Type type in typeof(WorldSession).Assembly.GetTypes())
                if (type.GetCustomAttribute<ZoneFamilyAttribute>() is ZoneFamilyAttribute family)
                    foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
                        if (method.GetCustomAttribute<ZoneSubFallbackAttribute>() != null)
                            result[family.Family] = $"{type.Name}.{method.Name}";
            return result;
        }

        private static readonly Regex ListLine = new(@"^(\S+)\s+0x([0-9A-F]+)\s+(0x[0-9A-F]+|-)\s+([a-z]+):\s*(\S.*)$");

        /// <summary>The list's lines: <c>#</c> lines are comments; every other non-empty line is
        /// <c>&lt;lane&gt; &lt;family&gt; &lt;sub&gt; &lt;reason&gt;: &lt;text&gt;</c>. A line of another shape throws.</summary>
        private static readonly Lazy<List<Listed>> list = new(() =>
        {
            string[] lines = File.ReadAllLines(Repo.PathOf(ListFile.Split('/')));
            var result = new List<Listed>();
            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n].Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                Match m = ListLine.Match(line);
                if (!m.Success)
                    throw new FormatException($"{ListFile} line {n + 1}: expected \"<lane> <family> <sub> <reason>: <text>\", got \"{line}\"");
                long? sub = m.Groups[3].Value == "-" ? null : Convert.ToInt64(m.Groups[3].Value, 16);
                result.Add(new Listed(n + 1, m.Groups[1].Value, (ushort)Convert.ToUInt32(m.Groups[2].Value, 16), sub,
                    m.Groups[4].Value, m.Groups[5].Value));
            }
            return result;
        });

        [Fact]
        public void TheCoverage_IsComputed()
        {
            // A wrong table path or an empty dispatcher would make every other test here pass vacuously.
            (int rows, List<Unanswered> unanswered) = computed.Value;
            Assert.True(rows > 400, $"{rows} client-to-server rows read from client-subs-695.tsv");
            Assert.True(rows - unanswered.Count > 250, $"{rows - unanswered.Count} of {rows} client packets answered");
            Assert.NotEmpty(unanswered);
        }

        /// <summary>The coverage treats WorldEditing 0x10C as answered because the BeforeOpcode stage relays it whole.</summary>
        [Fact]
        public void TheWorldEditingStage_TakesItsFamily()
        {
            FakeWorld.EnsureMessageTable();
            Assert.Equal("LandmarkEmulator.WorldServer.Network.Handlers.WorldEditingHandler.Cursor",
                ZoneMessageManager.Instance.Dispatcher.PreDispatchHandlers[ZonePreDispatchStage.BeforeOpcode]);
            Assert.Equal((ushort)ZoneBase.WorldEditing, WorldEditingBase);
        }

        /// <summary>The list is well formed: a known reason, one line per (family, sub), one block per lane (decision B13).</summary>
        [Fact]
        public void TheList_IsWellFormed()
        {
            var wrong = new List<string>();
            var lanesSeen = new List<string>();
            foreach (Listed l in list.Value)
            {
                if (!Reasons.Contains(l.Reason))
                    wrong.Add($"line {l.Line}: unknown reason \"{l.Reason}\" (reasons: {string.Join(", ", Reasons)})");
                if (lanesSeen.Count > 0 && lanesSeen[^1] != l.Lane && lanesSeen.Contains(l.Lane))
                    wrong.Add($"line {l.Line}: lane {l.Lane} has a second block (one block per lane)");
                if (lanesSeen.Count == 0 || lanesSeen[^1] != l.Lane)
                    lanesSeen.Add(l.Lane);
            }
            wrong.AddRange(list.Value.GroupBy(l => l.Key).Where(g => g.Count() > 1).Select(g => $"{g.Key} is listed {g.Count()} times"));
            Assert.Empty(wrong, $"{ListFile} lines");
        }

        /// <summary>Every client packet the server does not answer is listed (the failure gives the lines to add).</summary>
        [Fact]
        public void EveryUnansweredClientPacket_IsListed()
        {
            HashSet<string> listed = list.Value.Select(l => l.Key).ToHashSet();
            Assert.Empty(computed.Value.Unanswered.Where(u => !listed.Contains(u.Key)).Select(u => u.Line),
                $"client packets the server does not answer, not on {ListFile} (add these lines, in their lane's block)");
        }

        /// <summary>Every listed packet is still unanswered: one that got a handler takes its line off (coverage grew).</summary>
        [Fact]
        public void TheList_HoldsOnlyUnansweredPackets()
        {
            HashSet<string> unanswered = computed.Value.Unanswered.Select(u => u.Key).ToHashSet();
            Assert.Empty(list.Value.Where(l => !unanswered.Contains(l.Key)).Select(l => $"line {l.Line}: {l.Key}"),
                $"{ListFile} lines of packets the server answers now, or that are no client packet of client-subs-695.tsv (remove them)");
        }

        /// <summary>Each line's lane and reason are the packet's owner and what the receive path does with it today.</summary>
        [Fact]
        public void EachLine_SaysWhatTheServerDoes()
        {
            Dictionary<string, Unanswered> unanswered = computed.Value.Unanswered.ToDictionary(u => u.Key);
            Assert.Empty(list.Value
                    .Where(l => unanswered.TryGetValue(l.Key, out Unanswered u) && (u.Lane != l.Lane || u.Reason != l.Reason))
                    .Select(l => $"line {l.Line}: {l.Key} is {l.Lane} {l.Reason}, the code says: {unanswered[l.Key].Line}"),
                $"{ListFile} lines whose lane or reason is not what the code has");
        }
    }
}
