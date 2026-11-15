// HandlerReadmeTests.cs: the family list of LandmarkEmulator.WorldServer/Network/Handlers/README.md and the handler
// column of docs/protocol.md 1.3, generated from the world server's handler attributes (rewrite step H8;
// docs/refactor-plan.md "Handlers"), so the docs say which class takes which family and cannot fall behind the code.
namespace LandmarkEmulator.Tests.Handlers
{
    /// <summary>
    /// The handler docs, generated from the attributes (rewrite step H8). Two places are written from the same scan:
    /// <list type="bullet">
    ///   <item>the family list of <see cref="ReadmeFile"/>, between the lines <see cref="Begin"/> and <see cref="End"/>:
    ///     one row per zone family a handler takes (its base, name, sub width from <c>Protocol/Zone/ZoneFamilies.cs</c>,
    ///     the handler classes with the module folders their methods are in, the number of message handlers, the family
    ///     fallback), the pre-dispatch stages, and the counts of <c>Tests/Architecture/client-coverage.txt</c> (the client
    ///     packets known and not answered);</item>
    ///   <item>the <c>Handler</c> column of the zone family table in <see cref="ProtocolFile"/> 1.3 (the other columns
    ///     are hand-written; the sub width must still agree with the family table).</item>
    /// </list>
    /// A handler is a <c>[ZoneMessageHandler]</c> method (its family is its model's), a <c>[ZoneSubFallback]</c> or
    /// <c>[ZoneSubMap]</c> method (its class's <c>[ZoneFamily]</c>) or a <c>[ZonePreDispatch]</c> method (a stage, no
    /// family), as <see cref="Architecture.HandlerLocationTests.HandlerMethods"/> finds them. Its folder is the one of the
    /// source file under <c>Network/Handlers/</c> that declares the method (<c>&lt;Class&gt;.cs</c> or a part
    /// <c>&lt;Class&gt;.&lt;Concern&gt;.cs</c>, the location rule of HandlerLocationTests).
    /// <para>
    /// <b>Recording.</b> A commit that adds, moves or removes a handler (or changes the coverage list) rewrites both with
    /// the same run that records the handler-table golden: <c>GOLDEN_RECORD=1 tools/refactor/buildq.sh test</c> (the
    /// test then writes the files and passes). A normal run compares and fails on any difference, printing the expected
    /// text. The files keep their line endings.
    /// </para>
    /// </summary>
    public sealed class HandlerReadmeTests
    {
        /// <summary>The handler folder's README, which holds the generated family list.</summary>
        public const string ReadmeFile = "LandmarkEmulator.WorldServer/Network/Handlers/README.md";

        /// <summary>The protocol document, whose 1.3 table has the generated handler column.</summary>
        public const string ProtocolFile = "docs/protocol.md";

        /// <summary>The first line of the generated block in <see cref="ReadmeFile"/>.</summary>
        internal const string Begin = "<!-- generated: the family list (LandmarkEmulator.Tests/Handlers/HandlerReadmeTests.cs; "
            + "GOLDEN_RECORD=1 rewrites it) -->";

        /// <summary>The last line of the generated block in <see cref="ReadmeFile"/>.</summary>
        internal const string End = "<!-- generated: end of the family list -->";

        private const string HandlersFolder = "LandmarkEmulator.WorldServer/Network/Handlers/";

        /// <summary>The 1.3 table's heading and header row in <see cref="ProtocolFile"/>.</summary>
        private const string ProtocolSection = "### 1.3 Zone packets";
        private const string ProtocolHeader = "| Family | Base | Sub-opcode width | Handler |";

        /// <summary>One handler method: its family (null: a pre-dispatch stage), what makes it one, its class and method,
        /// and the module folder of the file that declares it.</summary>
        internal sealed record Handler(ZoneBase? Family, Type Attribute, string Class, string Method, string Folder, string Stage);

        private static readonly Lazy<List<Handler>> handlers = new(Scan);

        /// <summary>Every handler of the world server (see the class comment), in a fixed order.</summary>
        internal static List<Handler> Handlers() => handlers.Value;

        private static List<Handler> Scan()
        {
            var sources = Repo.SourcesUnder("LandmarkEmulator.WorldServer", "Network/Handlers")
                .ToDictionary(p => p, p => File.ReadAllText(Repo.PathOf(p)), StringComparer.Ordinal);
            var result = new List<Handler>();
            foreach ((MethodInfo method, Type attribute) in Architecture.HandlerLocationTests.HandlerMethods())
            {
                Type declaring = method.DeclaringType;
                ParameterInfo[] parameters = method.GetParameters();
                ZoneBase? family = null;
                string stage = null;
                if (attribute == typeof(ZoneMessageHandlerAttribute))
                    family = FamilyOf(parameters[1].ParameterType);
                else if (attribute == typeof(ZonePreDispatchAttribute))
                    stage = method.GetCustomAttribute<ZonePreDispatchAttribute>().Stage.ToString();
                else
                    family = declaring.GetCustomAttribute<ZoneFamilyAttribute>()?.Family;
                // The model or SubMessage parameter, by its name as the source writes it (a sub map's uint and a stage's
                // parameters are left out: the method name is enough in its class's files).
                string second = attribute == typeof(ZoneMessageHandlerAttribute) || attribute == typeof(ZoneSubFallbackAttribute)
                    ? parameters[1].ParameterType.Name : null;
                result.Add(new Handler(family, attribute, declaring.Name, method.Name, FolderOf(sources, declaring.Name, method.Name, second), stage));
            }
            return result.OrderBy(h => h.Family is ZoneBase f ? (int)(ushort)f : -1).ThenBy(h => h.Class, StringComparer.Ordinal)
                .ThenBy(h => h.Method, StringComparer.Ordinal).ThenBy(h => h.Folder, StringComparer.Ordinal).ToList();
        }

        /// <summary>The family of a model: a new-form model's own, a legacy model's from its opcode's first two wire bytes.</summary>
        private static ZoneBase FamilyOf(Type model)
        {
            ZoneMessageAttribute attribute = model.GetCustomAttribute<ZoneMessageAttribute>()
                ?? throw new InvalidOperationException($"{model.Name} has no [ZoneMessage]");
            if (!attribute.IsLegacy())
                return attribute.Family;
            byte[] wire = ZoneOpcodeCodec.GetOpcodeBytes(attribute.Opcode);
            return (ZoneBase)(ushort)(wire[0] | wire[1] << 8);
        }

        /// <summary>
        /// The module folder (below <c>Network/Handlers/</c>) of the one file of class <paramref name="type"/>
        /// (<c>&lt;Class&gt;.cs</c> or <c>&lt;Class&gt;.&lt;Concern&gt;.cs</c>) that declares method
        /// <paramref name="method"/> with a session first and, when given, a <paramref name="second"/> parameter.
        /// </summary>
        private static string FolderOf(Dictionary<string, string> sources, string type, string method, string second)
        {
            var declaration = new Regex($@"\b{Regex.Escape(method)}\s*\(\s*WorldSession\s+\w+\s*"
                + (second == null ? "" : $@",\s*{Regex.Escape(second)}\s+\w+"));
            List<string> files = sources.Where(s => IsFileOf(s.Key, type) && declaration.IsMatch(s.Value)).Select(s => s.Key).ToList();
            if (files.Count != 1)
                throw new InvalidOperationException($"{type}.{method}: declared in {files.Count} files under {HandlersFolder} "
                    + $"({string.Join(", ", files)}), expected one");
            string relative = files[0][HandlersFolder.Length..];
            int slash = relative.IndexOf('/');
            return slash < 0 ? "(top)" : relative[..slash];
        }

        private static bool IsFileOf(string path, string type)
        {
            string name = Path.GetFileName(path);
            return name == type + ".cs" || name.StartsWith(type + ".", StringComparison.Ordinal) && name.EndsWith(".cs", StringComparison.Ordinal);
        }

        // ------------------------------------------------------------------------------------------------ the text

        /// <summary>A family's sub width as the docs write it (<c>none</c>, <c>u8</c>, <c>u16</c>, <c>u32</c>; a family
        /// with a sequence before its sub: <c>u32 sequence + u8</c>); <c>?</c> for a family the table does not have.</summary>
        internal static string WidthText(ZoneBase family)
        {
            if (!ZoneFamilies.TryGet(family, out ZoneFamily entry))
                return "?";
            string width = entry.Width == SubWidth.None ? "none" : entry.Width.ToString().ToLowerInvariant();
            return entry.Extra == HeaderExtra.Sequence ? "u32 sequence + " + width : width;
        }

        /// <summary>The handler classes of a family with the folders of their methods: <c>`ChatHandler` (Social)</c>,
        /// <c>`PlayerUpdateHandler` (Characters, Combat, Fixtures)</c>; <c>none</c> when no handler takes it.</summary>
        internal static string HandlerText(ZoneBase family)
        {
            List<Handler> of = Handlers().Where(h => h.Family == family).ToList();
            if (of.Count == 0)
                return "none";
            return string.Join(", ", of.GroupBy(h => h.Class).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => $"`{g.Key}` ({string.Join(", ", g.Select(h => h.Folder).Distinct().OrderBy(f => f, StringComparer.Ordinal))})"));
        }

        /// <summary>The generated block of <see cref="ReadmeFile"/>, its marker lines included, with <c>\n</c> line ends.</summary>
        internal static string FamilyList()
        {
            List<Handler> all = Handlers();
            var text = new StringBuilder();
            text.Append(Begin).Append('\n');
            text.Append("| Base | Family | Sub | Handlers (module folder) | Messages | Fallback |\n");
            text.Append("|---|---|---|---|---|---|\n");
            foreach (IGrouping<ZoneBase, Handler> family in all.Where(h => h.Family != null).GroupBy(h => (ZoneBase)h.Family))
            {
                int messages = family.Count(h => h.Attribute == typeof(ZoneMessageHandlerAttribute));
                List<string> fallbacks = family.Where(h => h.Attribute == typeof(ZoneSubFallbackAttribute) || h.Attribute == typeof(ZoneSubMapAttribute))
                    .Select(h => $"`{h.Class}.{h.Method}`" + (h.Attribute == typeof(ZoneSubMapAttribute) ? " (sub map)" : "")).ToList();
                text.Append($"| 0x{(ushort)family.Key:X} | {family.Key} | {WidthText(family.Key)} | {HandlerText(family.Key)} | {messages} | "
                    + (fallbacks.Count == 0 ? "-" : string.Join(", ", fallbacks)) + " |\n");
            }
            text.Append('\n');
            text.Append("| Pre-dispatch stage | Handler (module folder) |\n");
            text.Append("|---|---|\n");
            foreach (Handler stage in all.Where(h => h.Stage != null).OrderBy(h => (int)Enum.Parse<ZonePreDispatchStage>(h.Stage)))
                text.Append($"| {stage.Stage} | `{stage.Class}.{stage.Method}` ({stage.Folder}) |\n");
            text.Append('\n');
            int families = all.Where(h => h.Family != null).Select(h => h.Family).Distinct().Count();
            int messageHandlers = all.Count(h => h.Attribute == typeof(ZoneMessageHandlerAttribute));
            int fallbackCount = all.Count(h => h.Attribute == typeof(ZoneSubFallbackAttribute) || h.Attribute == typeof(ZoneSubMapAttribute));
            text.Append($"{families} families, {messageHandlers} message handlers, {fallbackCount} family fallbacks, "
                + $"{all.Count(h => h.Stage != null)} pre-dispatch stages.");
            (int listed, string reasons) = Coverage();
            text.Append($" Known, not answered: `{Architecture.ClientCoverageTests.ListFile}` lists {listed} client packets ({reasons}).\n");
            text.Append(End).Append('\n');
            return text.ToString();
        }

        /// <summary>The number of lines of the client coverage list and their reasons with counts, in the list's reason order.</summary>
        private static (int Lines, string Reasons) Coverage()
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(Repo.PathOf(Architecture.ClientCoverageTests.ListFile)))
            {
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string reason = words.Length > 3 ? words[3].TrimEnd(':') : "?";
                counts[reason] = counts.GetValueOrDefault(reason) + 1;
            }
            string[] order = Architecture.ClientCoverageTests.Reasons;
            return (counts.Values.Sum(), string.Join(", ", counts.OrderBy(c => Array.IndexOf(order, c.Key) is int i && i >= 0 ? i : order.Length)
                .ThenBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key} {c.Value}")));
        }

        // ------------------------------------------------------------------------------------------------ the facts

        [Fact]
        public void TheReadmeFamilyList_IsTheHandlersAttributes()
        {
            string path = Repo.PathOf(ReadmeFile);
            string file = File.ReadAllText(path);
            string newline = file.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            string text = file.Replace("\r\n", "\n");
            int begin = text.IndexOf(Begin + "\n", StringComparison.Ordinal);
            int end = text.IndexOf(End + "\n", StringComparison.Ordinal);
            Assert.True(begin >= 0 && end > begin, $"{ReadmeFile} has no generated block (the lines '{Begin}' ... '{End}')");
            string current = text[begin..(end + End.Length + 1)];
            string expected = FamilyList();
            if (Golden.Recording)
            {
                if (current != expected)
                    File.WriteAllText(path, (text[..begin] + expected + text[(end + End.Length + 1)..]).Replace("\n", newline));
                Console.WriteLine($"[GOLDEN] recorded the family list of {ReadmeFile}");
                return;
            }
            Assert.True(current == expected, $"the family list of {ReadmeFile} is not the handlers' (re-record with GOLDEN_RECORD=1 "
                + "in the commit that changed the handlers). Expected:\n" + expected);
        }

        [Fact]
        public void TheProtocolFamilyTable_NamesEachFamilysHandler()
        {
            string path = Repo.PathOf(ProtocolFile);
            string file = File.ReadAllText(path);
            string newline = file.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            List<string> lines = file.Replace("\r\n", "\n").Split('\n').ToList();
            int section = lines.IndexOf(ProtocolSection);
            Assert.True(section >= 0, $"{ProtocolFile} has no '{ProtocolSection}'");
            int header = lines.FindIndex(section, l => l.StartsWith("| Family |", StringComparison.Ordinal));
            Assert.True(header > section, $"no family table under '{ProtocolSection}'");
            Assert.Equal(ProtocolHeader, lines[header]);
            var wrong = new List<string>();
            int rows = 0;
            for (int i = header + 2; i < lines.Count && lines[i].StartsWith('|'); i++, rows++)
            {
                string[] cells = lines[i].Split('|').Select(c => c.Trim()).ToArray();
                Assert.True(cells.Length == 6, $"{ProtocolFile} line {i + 1}: four cells expected: {lines[i]}");
                var family = (ZoneBase)ushort.Parse(cells[2][2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                string width = WidthText(family);
                if (!cells[3].StartsWith(width, StringComparison.Ordinal))
                    wrong.Add($"line {i + 1}: the sub width of {family} 0x{(ushort)family:X} is {width} (Protocol/Zone/ZoneFamilies.cs), the table says '{cells[3]}'");
                string handler = HandlerText(family);
                if (cells[4] == handler)
                    continue;
                if (Golden.Recording)
                    lines[i] = $"| {cells[1]} | {cells[2]} | {cells[3]} | {handler} |";
                else
                    wrong.Add($"line {i + 1}: the handler of {family} is '{handler}', the table says '{cells[4]}'");
            }
            Assert.True(rows > 0, $"the family table under '{ProtocolSection}' has no rows");
            Assert.True(wrong.Count == 0, $"{ProtocolFile} {ProtocolSection} (re-record the handler column with GOLDEN_RECORD=1; a width is "
                + "fixed by hand):\n" + string.Join("\n", wrong));
            if (Golden.Recording)
            {
                string written = string.Join("\n", lines).Replace("\n", newline);
                if (written != file)
                    File.WriteAllText(path, written);
                Console.WriteLine($"[GOLDEN] recorded the handler column of {ProtocolFile} {ProtocolSection}");
            }
        }

        /// <summary>Not an empty proof: the scan finds the families, folders and stages every client session needs, and
        /// the counts agree with the dispatcher's own registration.</summary>
        [Fact]
        public void TheScan_FindsTheKnownHandlers()
        {
            List<Handler> all = Handlers();
            // Claims 0xF9: the family's class, and the two subs other modules own (part of the coverage of the cross-module rule).
            Assert.Equal("`ClaimsContestHandler` (Economy), `ClaimsHandler` (Sites), `ClaimsSetAdvetureModeHandler` (Games)",
                HandlerText(ZoneBase.Claims));
            Assert.True(HandlerText(ZoneBase.Command).Contains("`CommandHandler` (Core, Social)", StringComparison.Ordinal), HandlerText(ZoneBase.Command));
            Assert.Contains(all, h => h.Family == ZoneBase.Claims && h.Method == "Other" && h.Attribute == typeof(ZoneSubFallbackAttribute));
            Assert.Equal("none", HandlerText(ZoneBase.SendSelfToClient));
            FakeWorld.EnsureMessageTable();
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            Assert.Equal(dispatcher.PreDispatchHandlers.Count, all.Count(h => h.Stage != null));
            Assert.Equal(dispatcher.HandledModels.Count, all.Count(h => h.Attribute == typeof(ZoneMessageHandlerAttribute)));
            Assert.All(all.Where(h => h.Attribute == typeof(ZoneSubFallbackAttribute) || h.Attribute == typeof(ZoneSubMapAttribute)),
                h => Assert.Contains((ZoneBase)h.Family, dispatcher.FamilyClasses));
            Assert.False(all.Any(h => h.Folder == "(top)"), "a handler directly in Network/Handlers/");
        }
    }
}
