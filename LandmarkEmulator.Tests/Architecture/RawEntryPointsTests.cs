// RawEntryPointsTests.cs: ratchet R0 (b), the game entry points that take packet bytes or a reader (see the class summary).
using System.Reflection.Emit;

namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// Ratchet R0 (b), raw game entry points (docs/refactor-plan.md, "Phase 2", the ratchets): counts the game-system
    /// methods that still take packet bytes or a packet reader instead of a typed message or values, per lane, and
    /// compares the counts with <see cref="BaselineFile"/>, the lanes' allow-list (one block each). The handler rework
    /// gives each of them a typed signature; the count of a lane may only fall (<see cref="Ratchet"/> has the rules and
    /// the file format).
    /// <para>
    /// Read by reflection from the world server: every public or internal method (not a property or event accessor,
    /// not compiler-generated, not a <c>*ForTests</c> seam) of a type in a <c>LandmarkEmulator.WorldServer.Game</c>
    /// namespace. A method is counted once, under the first of <see cref="Kinds"/> it matches. The group is the lane that
    /// owns the method's source file (<see cref="Lanes"/>; the file comes from the PDB, <see cref="MethodSources"/>;
    /// rewrite step H7a, decision B13 in docs/refactor-plan.md): a method may move to another file or class of its lane,
    /// and what is counted is the lane's total.
    /// </para>
    /// <para>
    /// <c>new GamePacketReader(</c> inside <c>Game/</c> (a body read by hand) is counted by <see cref="RawPacketSitesTests"/>
    /// (kind <c>new-reader</c>).
    /// </para>
    /// <para>
    /// The allow-list (rewrite step H7b, <see cref="AllowListFile"/>): every raw entry point left, one method a line with
    /// its category and reason (the reasons of <see cref="RawPacketSitesTests.Reasons"/>), one block per lane. They are not
    /// counted in <see cref="BaselineFile"/>, which has no count line since H7b: a method the allow-list does not name
    /// fails (<see cref="EveryRawEntry_IsOnTheAllowList"/>), so the count left is explained line by line.
    /// </para>
    /// </summary>
    public class RawEntryPointsTests
    {
        /// <summary>The committed counts.</summary>
        public const string BaselineFile = "LandmarkEmulator.Tests/Architecture/raw-entry-points.txt";

        /// <summary>Every raw entry point left, one method a line with its category and reason (rewrite step H7b).</summary>
        public const string AllowListFile = "LandmarkEmulator.Tests/Architecture/raw-entry-allowlist.txt";

        private const string GameNamespace = "LandmarkEmulator.WorldServer.Game";

        /// <summary>The kinds, in the order a method is tried against them.</summary>
        internal static readonly (string Kind, Func<ParameterInfo[], bool> Matches)[] Kinds =
        {
            // Takes a reader positioned in a packet body.
            ("reader", p => p.Any(x => Element(x) == typeof(GamePacketReader))),
            // Takes the player's session (or, from the module sweeps of rewrite step P5 on, the Player) and packet bytes:
            // the (WorldSession, byte[]) handler shape. A sweep that swaps the type keeps the method in this kind. A
            // model's Source passed along unread (a ReadOnlyMemory<byte> named source: the bytes the client sent, to log
            // or forward next to the typed values, IsForwardedSource) is not packet bytes the method reads.
            ("session-bytes", p => p.Any(IsPlayer) && p.Any(x => IsBytes(x) && !IsForwardedSource(x))),
            // Takes a packet body as bytes.
            ("body-bytes", p => p.Any(x => IsBytes(x) && x.Name == "body")),
            // Takes the session and the sub-opcode: dispatches on the wire number itself.
            ("session-sub", p => p.Any(IsPlayer) && p.Any(x => x.Name == "sub")),
        };

        private const string Header =
            "Ratchet R0 (b): game entry points that take packet bytes or a reader, per lane: one block each, the lane of the\n"
            + "method's source file (LandmarkEmulator.Tests/Architecture/Lanes.cs; since step H7a).\n"
            + "(LandmarkEmulator.Tests/Architecture/RawEntryPointsTests.cs; docs/refactor-plan.md, \"Phase 2\", the ratchets).\n"
            + "A count may only fall; it never rises: a new game method takes a typed message or values.\n"
            + "\n"
            + "Kinds (a method counts once, under the first that fits): reader (a GamePacketReader parameter), session-bytes\n"
            + "(a WorldSession or Player and a byte buffer), body-bytes (a byte buffer named body), session-sub (a\n"
            + "WorldSession or Player and a parameter named sub).\n"
            + "\n"
            + "Rewrite step H7b: every raw entry point left is on raw-entry-allowlist.txt, one method a line with its category and\n"
            + "reason, so this file has no count line: a method the allow-list does not name fails here. When a method gets a\n"
            + "typed signature, its allow-list line goes.";

        internal static readonly Ratchet Counts = new(BaselineFile, Header, Kinds.Select(k => k.Kind).ToList(), Count);

        /// <summary>The player's session or its Player (the type the module sweeps of rewrite step P5 swap).</summary>
        private static bool IsPlayer(ParameterInfo parameter)
            => Element(parameter) == typeof(WorldSession) || Element(parameter) == typeof(Player);

        /// <summary>A parameter's type without <c>ref</c> / <c>out</c> / <c>in</c>.</summary>
        private static Type Element(ParameterInfo parameter)
            => parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType() : parameter.ParameterType;

        /// <summary>A byte buffer: an array, span, memory or segment of bytes.</summary>
        private static bool IsBytes(ParameterInfo parameter)
        {
            Type type = Element(parameter);
            if (type == typeof(byte[]))
                return true;
            if (!type.IsGenericType || type.GetGenericArguments() is not [{ } argument] || argument != typeof(byte))
                return false;
            Type open = type.GetGenericTypeDefinition();
            return open == typeof(Span<>) || open == typeof(ReadOnlySpan<>) || open == typeof(Memory<>)
                || open == typeof(ReadOnlyMemory<>) || open == typeof(ArraySegment<>);
        }

        /// <summary>
        /// A <c>ReadOnlyMemory&lt;byte&gt; source</c> parameter: a model's <see cref="ZoneMessage.Source"/>, the bytes the
        /// client sent, which a system takes next to the typed values only to log them or forward them unread (the
        /// recipe's forwarded families; L3 hit it with a settings change that logs what the client sent, and took the
        /// whole request instead). Any other byte buffer still counts (Phase 4 core-unblock). Since Phase 4 core step 2
        /// (review of wave B, L4) a method whose own body reads bytes (<see cref="ReadsBytes"/>) is not exempt: it parses
        /// what it was given, whatever the parameter is called.
        /// </summary>
        internal static bool IsForwardedSource(ParameterInfo parameter)
            => Element(parameter) == typeof(ReadOnlyMemory<byte>) && parameter.Name == "source"
                && !(parameter.Member is MethodBase method && ReadsBytes(method));

        /// <summary>
        /// The method's own IL calls a byte reader: anything of <see cref="GamePacketReader"/>, <c>BinaryPrimitives</c> or
        /// <c>MemoryMarshal</c>, a <c>BitConverter</c> read (any method but <c>ToString</c>), a byte span's indexer or
        /// slice, a model read (<c>ZoneMessage.TryRead</c>, an <c>IReadable.Read</c>). Logging the bytes
        /// (<c>BitConverter.ToString(source.ToArray())</c>) or passing them on is not reading. Lambdas and local functions
        /// are their own methods and are not looked into.
        /// </summary>
        internal static bool ReadsBytes(MethodBase method)
        {
            byte[] il = method.GetMethodBody()?.GetILAsByteArray();
            if (il == null)
                return false;
            for (int at = 0; at < il.Length;)
            {
                OpCode op = il[at] == 0xFE && at + 1 < il.Length ? TwoByte[il[at + 1]] : OneByte[il[at]];
                at += op.Size;
                if ((op == OpCodes.Call || op == OpCodes.Callvirt || op == OpCodes.Newobj) && at + 4 <= il.Length)
                {
                    MethodBase callee;
                    try
                    {
                        callee = method.Module.ResolveMethod(BitConverter.ToInt32(il, at),
                            method.DeclaringType?.IsGenericType == true ? method.DeclaringType.GetGenericArguments() : null,
                            method.IsGenericMethod ? method.GetGenericArguments() : null);
                    }
                    catch (ArgumentException)
                    {
                        callee = null;
                    }
                    if (callee != null && IsByteReader(callee))
                        return true;
                }
                at += OperandSize(op, il, at);
            }
            return false;
        }

        private static bool IsByteReader(MethodBase callee)
        {
            Type type = callee.DeclaringType;
            if (type == null)
                return false;
            if (type == typeof(GamePacketReader) || type.FullName is "System.Buffers.Binary.BinaryPrimitives" or "System.Runtime.InteropServices.MemoryMarshal")
                return true;
            if (type == typeof(BitConverter))
                return callee.Name != nameof(BitConverter.ToString);
            if (type == typeof(ReadOnlySpan<byte>) || type == typeof(Span<byte>) || type == typeof(ReadOnlyMemory<byte>) || type == typeof(Memory<byte>))
                return callee.Name is "get_Item" or "Slice";
            if (typeof(IReadable).IsAssignableFrom(type) && callee.Name == nameof(IReadable.Read))
                return true;
            return type == typeof(ZoneMessage) && callee.Name.StartsWith("TryRead", StringComparison.Ordinal);
        }

        private static readonly OpCode[] OneByte = new OpCode[256], TwoByte = new OpCode[256];

        static RawEntryPointsTests()
        {
            foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.GetValue(null) is OpCode op)
                {
                    if (op.Size == 1)
                        OneByte[op.Value & 0xFF] = op;
                    else
                        TwoByte[op.Value & 0xFF] = op;
                }
        }

        /// <summary>The operand bytes after an opcode (a switch: its count and targets).</summary>
        private static int OperandSize(OpCode op, byte[] il, int at) => op.OperandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, at),
            _ => 4,
        };

        /// <summary>The module group of a namespace in <see cref="GameNamespace"/>.</summary>
        internal static string GroupOf(string ns)
            => ns == GameNamespace ? "WorldServer/Game" : "WorldServer/" + ns[(GameNamespace.Length + 1)..].Split('.')[0];

        /// <summary>The lane of a game method's source file; a file no lane rule covers is named, so the ratchet fails on it.</summary>
        internal static string LaneOf(MethodInfo method)
        {
            string file = MethodSources.FileOf(method);
            return Lanes.Of(file ?? "") ?? $"(no lane: {file ?? method.DeclaringType.FullName})";
        }

        private static bool IsGenerated(MemberInfo member)
            => member.Name.Contains('<') || member.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false);

        /// <summary>Every game method the ratchet looks at (see the class comment).</summary>
        internal static IEnumerable<MethodInfo> GameMethods()
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance
                | BindingFlags.DeclaredOnly;
            foreach (Type type in typeof(WorldSession).Assembly.GetTypes())
            {
                if (type.Namespace is not { } ns || !(ns == GameNamespace || ns.StartsWith(GameNamespace + ".", StringComparison.Ordinal)))
                    continue;
                if (IsGenerated(type) || (type.DeclaringType != null && IsGenerated(type.DeclaringType)))
                    continue;
                foreach (MethodInfo method in type.GetMethods(all))
                {
                    if (!(method.IsPublic || method.IsAssembly || method.IsFamilyOrAssembly) || method.IsSpecialName || IsGenerated(method)
                        || method.Name.EndsWith("ForTests", StringComparison.Ordinal))
                        continue;
                    yield return method;
                }
            }
        }

        /// <summary>A method as the failure message lists it: <c>Type.Method(ParameterType name, ...)</c>.</summary>
        private static string Describe(MethodInfo method)
        {
            string type = method.DeclaringType.FullName[(method.DeclaringType.Namespace.Length + 1)..].Replace('+', '.');
            return $"{type}.{method.Name}({string.Join(", ", method.GetParameters().Select(p => $"{TypeName(Element(p))} {p.Name}"))})";
        }

        private static string TypeName(Type type)
            => type.IsArray ? TypeName(type.GetElementType()) + "[]"
                : type.IsGenericType ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(TypeName))}>"
                : type.Name;

        /// <summary>The kind each sample signature is counted under (<see cref="Kinds"/>), null for none.</summary>
        [Theory]
        [InlineData(nameof(Samples.Bytes), "session-bytes")]
        [InlineData(nameof(Samples.MemoryBody), "session-bytes")]
        [InlineData(nameof(Samples.ArraySource), "session-bytes")]
        [InlineData(nameof(Samples.ForwardedSource), null)]
        [InlineData(nameof(Samples.LoggedSource), null)]
        [InlineData(nameof(Samples.ParsedSource), "session-bytes")]
        [InlineData(nameof(Samples.IndexedSource), "session-bytes")]
        [InlineData(nameof(Samples.ReaderOfSource), "session-bytes")]
        [InlineData(nameof(Samples.Body), "body-bytes")]
        [InlineData(nameof(Samples.Reader), "reader")]
        [InlineData(nameof(Samples.Sub), "session-sub")]
        [InlineData(nameof(Samples.Typed), null)]
        public void ASignature_CountsUnderItsKind(string method, string kind)
        {
            ParameterInfo[] parameters = typeof(Samples).GetMethod(method)!.GetParameters();
            Assert.Equal(kind, Kinds.Where(k => k.Matches(parameters)).Select(k => k.Kind).FirstOrDefault());
        }

        /// <summary>Sample signatures for <see cref="ASignature_CountsUnderItsKind"/> (not game code: not counted).</summary>
        private static class Samples
        {
            public static void Bytes(Player player, byte[] data) { }
            public static void MemoryBody(Player player, ReadOnlyMemory<byte> body) { }
            public static void ArraySource(Player player, byte[] source) { }
            public static void ForwardedSource(Player player, ulong prop, int value, ReadOnlyMemory<byte> source) { }
            public static string LoggedSource(Player player, ReadOnlyMemory<byte> source) => BitConverter.ToString(source.ToArray());
            public static uint ParsedSource(Player player, ReadOnlyMemory<byte> source)
                => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(source.Span);
            public static byte IndexedSource(Player player, ReadOnlyMemory<byte> source) => source.Span[0];
            public static uint ReaderOfSource(Player player, ReadOnlyMemory<byte> source) => new GamePacketReader(source.ToArray()).ReadUInt();
            public static void Body(byte[] body) { }
            public static void Reader(GamePacketReader reader) { }
            public static void Sub(Player player, uint sub) { }
            public static void Typed(Player player, ulong prop, int value) { }
        }

        /// <summary>
        /// A method as an allow-list line names it: its type below its <c>Game</c> namespace (a nested type with a dot) and
        /// its name, <c>RemoteEnvironmentServer.PayloadCache.Put</c>.
        /// </summary>
        internal static string MemberOf(MethodInfo method)
            => $"{method.DeclaringType.FullName[(method.DeclaringType.Namespace.Length + 1)..].Replace('+', '.')}.{method.Name}";

        /// <summary>One raw entry point of the game code: its lane, member (<see cref="MemberOf"/>), kind and description.</summary>
        internal sealed record Entry(string Lane, string Member, string Kind, string Description);

        /// <summary>Every raw entry point of the game code, allow-listed or not, each under the first kind it matches.</summary>
        private static readonly Lazy<List<Entry>> AllEntries = new(() => GameMethods()
            .Select(m => (Method: m, Kind: Kinds.Where(k => k.Matches(m.GetParameters())).Select(k => k.Kind).FirstOrDefault()))
            .Where(x => x.Kind != null)
            .Select(x => new Entry(LaneOf(x.Method), MemberOf(x.Method), x.Kind, Describe(x.Method)))
            .ToList());

        /// <summary>The entry points the lanes' counts are made of: every one no allow-list line names.</summary>
        private static Dictionary<(string Group, string Kind), List<string>> Count()
        {
            HashSet<(string Lane, string Member, string Kind)> allowed = AllowList.Value.Select(a => (a.Lane, a.Member, a.Kind)).ToHashSet();
            var found = new Dictionary<(string Group, string Kind), List<string>>();
            foreach (Entry entry in AllEntries.Value.Where(e => !allowed.Contains((e.Lane, e.Member, e.Kind))))
            {
                if (!found.TryGetValue((entry.Lane, entry.Kind), out List<string> list))
                    found[(entry.Lane, entry.Kind)] = list = new List<string>();
                list.Add(entry.Description);
            }
            return found;
        }

        /// <summary>One line of <see cref="AllowListFile"/>.</summary>
        internal sealed record Allowed(int Line, string Lane, string Member, string Kind, string Reason, string Text);

        /// <summary>The allow-list's lines (<see cref="ParseAllowList"/>).</summary>
        internal static readonly Lazy<List<Allowed>> AllowList
            = new(() => ParseAllowList(File.ReadAllLines(Repo.PathOf(AllowListFile.Split('/')))));

        private static readonly Regex AllowLine = new(@"^(\S+)\s+(\S+)\s+(\S+)\s+([a-z]+):\s*(\S.*)$");

        /// <summary>
        /// The lines of the allow-list: <c>#</c> lines are comments; every other non-empty line is
        /// <c>&lt;lane&gt; &lt;member&gt; &lt;kind&gt; &lt;reason&gt;: &lt;text&gt;</c>. A line of another shape throws.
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
                    throw new FormatException($"{AllowListFile} line {n + 1}: expected \"<lane> <member> <kind> <reason>: <text>\", got \"{line}\"");
                result.Add(new Allowed(n + 1, m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value, m.Groups[5].Value));
            }
            return result;
        }

        [Fact]
        public void TheScan_FindsTheGameMethods()
        {
            // A wrong namespace or filter would make the ratchet pass vacuously.
            List<MethodInfo> methods = GameMethods().ToList();
            Assert.True(methods.Count > 2000, $"{methods.Count} game methods found");
            Assert.True(methods.Select(m => GroupOf(m.DeclaringType.Namespace)).Distinct().Count() >= 15, "too few modules found");
            Assert.True(AllEntries.Value.Count > 0, "no raw entry point found");
            // Every game method has a source file and a lane (lanes.tsv, or the folder fallback of Lanes.cs).
            List<string> lanes = methods.Select(LaneOf).ToList();
            Assert.Empty(lanes.Where(l => l.StartsWith("(no lane", StringComparison.Ordinal)).Distinct());
            Assert.True(lanes.Distinct().Count() >= 12, "too few lanes found");
        }

        /// <summary>
        /// The allow-list is well formed: a known kind and reason, one line per (lane, member, kind), one block per lane
        /// (decision B13). A line whose lane is not the method's own names no method and fails
        /// <see cref="TheAllowList_IsWhatTheCodeHas"/>.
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
                string at = $"line {a.Line} ({a.Member} {a.Kind})";
                if (!Kinds.Any(k => k.Kind == a.Kind))
                    wrong.Add($"{at}: unknown kind (kinds: {string.Join(", ", Kinds.Select(k => k.Kind))})");
                if (!RawPacketSitesTests.Reasons.Contains(a.Reason))
                    wrong.Add($"{at}: unknown reason \"{a.Reason}\" (reasons: {string.Join(", ", RawPacketSitesTests.Reasons)})");
                if (lanesSeen.Count > 0 && lanesSeen[^1] != a.Lane && lanesSeen.Contains(a.Lane))
                    wrong.Add($"{at}: lane {a.Lane} has a second block (one block per lane)");
                if (lanesSeen.Count == 0 || lanesSeen[^1] != a.Lane)
                    lanesSeen.Add(a.Lane);
            }
            wrong.AddRange(lines.GroupBy(a => (a.Lane, a.Member, a.Kind)).Where(g => g.Count() > 1)
                .Select(g => $"{g.Key.Lane} {g.Key.Member} {g.Key.Kind} is listed {g.Count()} times"));
            Assert.Empty(wrong, $"{AllowListFile} lines");
        }

        /// <summary>
        /// Every allow-list line names a raw entry point the code has, in that lane and kind: a method that got a typed
        /// signature (or moved to another lane or kind) fails until its line goes or follows it in the same commit.
        /// </summary>
        [Fact]
        public void TheAllowList_IsWhatTheCodeHas()
        {
            HashSet<(string, string, string)> found = AllEntries.Value.Select(e => (e.Lane, e.Member, e.Kind)).ToHashSet();
            Assert.Empty(AllowList.Value.Where(a => !found.Contains((a.Lane, a.Member, a.Kind)))
                    .Select(a => $"line {a.Line}: {a.Lane} {a.Member} {a.Kind} is not a raw entry point of the code"),
                $"{AllowListFile} lines to remove (or to correct: the lane of the method's file, the kind it counts under)");
            Assert.Empty(AllEntries.Value.GroupBy(e => (e.Lane, e.Member, e.Kind)).Where(g => g.Count() > 1)
                    .Select(g => $"{g.Key.Lane} {g.Key.Member} {g.Key.Kind}: {string.Join("; ", g.Select(e => e.Description))}"),
                "overloads one allow-list line would name together (give them a typed signature)");
        }

        /// <summary>
        /// Every raw entry point left is on the allow-list with its category (rewrite step H7b): the baseline has no count
        /// line, so <see cref="RawEntryPoints_DoNotRise"/> fails on any method the allow-list does not name.
        /// </summary>
        [Fact]
        public void EveryRawEntry_IsOnTheAllowList()
        {
            Assert.Empty(Counts.Baseline.Select(b => $"{b.Key.Group} {b.Key.Kind} {b.Value}"),
                $"{BaselineFile} count lines (every raw entry point is on {AllowListFile} with its category and reason)");
            Assert.Equal(AllEntries.Value.Count, AllowList.Value.Count);
        }

        [Fact]
        public void RawEntryPoints_DoNotRise()
            => Assert.Empty(Counts.Rises(), $"raw game entry points above {BaselineFile}, which has no count line since "
                + $"rewrite step H7b: every one left is on {AllowListFile} (a new game method takes a typed message or "
                + "values, never packet bytes; a method that moves to another lane moves its allow-list line in the same commit)");

        [Fact]
        public void Baseline_IsLoweredWhenRawEntryPointsFall()
            => Assert.Empty(Counts.Falls(), $"raw game entry points below {BaselineFile}: lower the baseline in this commit "
                + $"(edit the lines, or run the tests with {Ratchet.LowerVariable}=1)");
    }
}
