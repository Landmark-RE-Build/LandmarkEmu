// SelfTest (--self-test): proves IlCompare on small C# samples compiled in memory with Roslyn.
//
// The sample is one class, "Worker", with a fixed block of initialised fields and a list of member snippets that
// exercise every kind of compiler-generated code whose name carries a method ordinal: static and capturing lambdas,
// closures in loops, async methods (also overloaded), iterators, local functions (capturing and static), a generic
// method with a lambda, a property with a lambda, a method-group delegate cache, anonymous types, LINQ, RVA data and a
// nested type with its own lambdas. It also carries metadata that is not IL: a custom attribute with typeof(), string
// and named arguments (on a method, a parameter, a type, a property and a field; one typeof() is generic), a parameter
// with a default value, a generic constraint, an event, an iterator over a nested type (its state machine implements
// IEnumerable<Nested> explicitly, so the interface name is text inside the method names), an explicit interface
// implementation on a nested type, an assembly attribute and an embedded text resource.
//
// Layouts:
//   single  everything in one file, members in list order                         (the "base" build)
//   split   the same class as two partial files, members shuffled across both     (ordinals all change)
//
// Checks:
//   (a) single vs split, --ignore-order                → zero differences (and the raw generated names DO differ,
//                                                        so the normalisation is really exercised)
//   (a2) single vs split, member order counted         → zero method diffs, but member-order differences reported
//   (b) single vs split with one constant changed      → exactly one changed method (Worker::Offset)
//   (c) single vs split in another namespace           → zero differences with --map, differences without it
//   (d) split vs split with two initialised fields moved to the second partial file
//                                                       → exactly .cctor and .ctor changed (initialisation order)
//   (e) split vs split with one attribute argument changed (constructor argument, named argument, on a method /
//       parameter / type / property / field / the assembly) → exactly that one entry changed
//   (f) a renamed parameter, a changed default value, a changed generic constraint → exactly that method changed
//   (g) a changed embedded resource → exactly that resource changed (and --resource-diff shows the changed lines);
//       a resource only on one side → reported as only-in-base / only-in-new
//   (h) the --map of (c) also applies inside typeof() attribute arguments (plain and generic) and inside the names
//       of explicit interface implementations (no old namespace text is left anywhere in the mapped dump)
//   (i) --map-file parsing (comments, blank lines, whitespace, a bad line is an error)
//   (j) --keep-order: member order counts for the named type although --ignore-order is set
//   (k) the "+<git commit>" suffix of AssemblyInformationalVersion does not count; the version number does
//
// All builds are Release + deterministic, like the real verification builds. With "--keep-samples DIR" every sample
// is also written to DIR/<label>/Sample.dll, so it can be inspected with --dump.

using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace IlCompare;

internal static class SelfTest
{
    private const string Usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Threading.Tasks;\n";

    // Initialised fields: their order is the initialisation order inside .cctor / .ctor.
    private const string FieldCounter = "    private static int s_counter = Init(7);";
    private const string FieldSecond = "    private static int s_second = Init(11);";
    private const string FieldTable = "    private static readonly int[] Table = { 1, 2, 3, 5, 8, 13, 21, 34 };";
    private const string FieldOffset = "    private int _offset = 3;";
    private const string FieldItems = "    private readonly List<int> _items = new() { 1, 2, 3 };";
    private const string FieldHook = "    private Func<int, int> _hook;";
    // Uninitialised members with fields (an auto-property's backing field, a field-like event, a field with an
    // attribute). They stay in this fixed block like the fields above: their order is the type's field order, which
    // is compared without --ignore-order (check a2).
    private const string FieldLevel = "    [Marker(typeof(Nested), \"prop\")] public int Level { get; set; }";
    private const string FieldPing = "    public event EventHandler Ping;";
    private const string FieldPlain = "    [Marker(typeof(Nested), \"field\")] public int Plain;";

    private static readonly string[] Members =
    {
        "public int Square(int x) => Map(x, v => v * v);",
        "public int Offset(int x) => x + _offset + 41;",
        "public int AddAll(int bias) { var sum = 0; _items.ForEach(i => sum += i + bias); return sum; }",
        "public int Pick(int a) => Choose(a, v => v > 2);",
        "public int Pick(string s) => Choose(s.Length, v => v < 5);",
        "public async Task<int> LoadAsync(int delay) { await Task.Delay(delay); var r = await Task.FromResult(delay * 2); return r + _offset; }",
        "public async Task<int> LoadAsync(string text) { await Task.Yield(); return text.Length; }",
        "public IEnumerable<int> Evens(int max) { for (int i = 0; i < max; i++) if (i % 2 == 0) yield return i; }",
        "public int Local(int x) { int Twice(int v) => v * 2 + x; static int Thrice(int v) => v * 3; return Twice(x) + Thrice(x); }",
        "public int Generic<T>(T value) => Map(value.GetHashCode(), v => v + typeof(T).Name.Length);",
        "public Func<int, int> Hook => _hook ??= v => v + s_counter;",
        "public Func<int, string> Formatter() => Describe;",
        "public int Linq(int[] values) => values.Where(v => v > _offset).Select(v => v * 2).Sum();",
        "public async Task<int> CapturingAsync(int n) { var list = new List<Func<int>>(); for (int i = 0; i < n; i++) { int j = i; list.Add(() => j + n); } await Task.Yield(); return list.Sum(f => f()); }",
        "public string Anonymous(int x) { var a = new { Id = x, Name = \"n\" + x }; return a.Name + a.Id; }",
        "public int Anonymous2(int x) { var b = new { X = x, Y = x + 1, Z = 2 }; return b.X + b.Y + b.Z; }",
        "private static int Map(int x, Func<int, int> f) => f(x);",
        "private static int Choose(int x, Func<int, bool> p) => p(x) ? x : -x;",
        "private static string Describe(int v) => \"v\" + v;",
        "private static int Init(int v) => v * 3;",
        "public sealed class Nested { private int _n = 1; public int Run(int x) => Apply(x, v => v + _n); public int Run2() { int k = _n; return Apply(k, v => v * k); } private static int Apply(int x, Func<int, int> f) => f(x); }",
        "public static IEnumerable<string> Names() { yield return \"a\"; yield return \"b\"; }",
        "public int Span() { ReadOnlySpan<byte> data = new byte[] { 9, 8, 7, 6, 5, 4, 3, 2, 1 }; return data[3] + Table[2] + s_second; }",
        // metadata that is not IL (checks e - h)
        "[Marker(typeof(Nested), \"note\", Level = 3, Other = typeof(List<Nested>))] public int Tagged([Marker(typeof(Bag), \"p\")] int value = 5) => value;",
        "[AttributeUsage(AttributeTargets.All)] public sealed class MarkerAttribute : Attribute { public MarkerAttribute(Type t, string note) { } public int Level { get; set; } public Type Other { get; set; } }",
        "[Marker(typeof(Worker), \"type\")] public sealed class Bag : IEnumerable<Nested> { IEnumerator<Nested> IEnumerable<Nested>.GetEnumerator() => new List<Nested>().GetEnumerator(); System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => new List<Nested>().GetEnumerator(); }",
        "public IEnumerable<Nested> Many() { yield return new Nested(); }",
        "public int Constrained<T>(T v) where T : IComparable<T> => v.CompareTo(v);",
    };

    /// <summary>The embedded text resource of every sample build (check g changes it).</summary>
    private const string ResourceName = "Sample.notes.txt";
    private const string ResourceText = "alpha\nbeta\ngamma\ndelta\n";

    /// <summary>The assembly attribute of every sample build (check e changes it). Only in the first source file.</summary>
    private const string AssemblyAttribute = "[assembly: System.Reflection.AssemblyMetadata(\"sample\", \"one\")]";

    private static int _failures;

    /// <summary>--keep-samples DIR: also write every compiled sample as DIR/&lt;label&gt;/Sample.dll (for --dump).</summary>
    public static string? KeepDir { get; set; }

    public static int Run()
    {
        _failures = 0;
        Console.WriteLine("IlCompare self-test");

        var single = Build("single", Single("Sample.Space", Members));
        var split = Build("split", Split("Sample.Space", Members, moveInitialisedFields: false));

        // (a) partial split + reordered members, ignore order → zero differences
        var a = Compare(single, split, ignoreOrder: true);
        Check("(a) split into two partial files, members reordered, --ignore-order: zero differences", !a.HasDifferences, a);
        var rawSingle = GeneratedNames(single);
        var rawSplit = GeneratedNames(split);
        Check("(a) the raw compiler-generated names really differ between the builds (ordinals changed)",
            !rawSingle.SetEquals(rawSplit), null);
        foreach (var kind in new[] { "b__", "<>c__DisplayClass", "d__", "g__", "<>9__", "<>f__AnonymousType" })
            Check($"(a) the sample contains generated names with \"{kind}\"", rawSingle.Any(n => n.Contains(kind)), null);
        Check("(a) every method was paired (none only in one side)", a.MethodsOnlyInBase == 0 && a.MethodsOnlyInNew == 0 && a.MethodsCompared > 50, a);
        Check("(a) no naming warnings (every ordinal had a unique owner)", a.Warnings.Count == 0, a);

        // (a2) the same, member order counted → order differences only
        var a2 = Compare(single, split, ignoreOrder: false);
        Check("(a2) without --ignore-order: zero method / type diffs but member-order diffs",
            a2.MethodsChanged == 0 && a2.TypesChanged == 0 && a2.OrderChanged > 0, a2);

        // (b) one constant changed → exactly one changed method
        var changed = Members.Select(m => m.Replace("_offset + 41", "_offset + 42")).ToArray();
        var b = Compare(single, Build("constant", Split("Sample.Space", changed, moveInitialisedFields: false)), ignoreOrder: true);
        var bMethods = b.ChangedMethods.ToList();
        Check("(b) one constant changed: exactly one changed method (Worker::Offset)",
            bMethods.Count == 1 && bMethods[0].Contains("Worker::Offset(int32)") && b.Changed.Count == 1
            && b.MethodsOnlyInBase == 0 && b.MethodsOnlyInNew == 0, b);

        // (c) namespace move: matched with --map, not without
        var moved = Build("moved", Split("Moved.Elsewhere", Members, moveInitialisedFields: false));
        var cMapped = Compare(single, moved, ignoreOrder: true, ("Sample.Space", "Moved.Elsewhere"));
        Check("(c) namespace move with --map Sample.Space=Moved.Elsewhere: zero differences", !cMapped.HasDifferences, cMapped);
        var cPlain = Compare(single, moved, ignoreOrder: true);
        Check("(c) namespace move without --map: the moved methods are only-in-base / only-in-new",
            cPlain.MethodsOnlyInBase > 50 && cPlain.MethodsOnlyInNew > 50, cPlain);

        // (d) initialised fields moved to the other partial file → .cctor and .ctor differ
        var fieldsMoved = Build("fields-moved", Split("Sample.Space", Members, moveInitialisedFields: true));
        var d = Compare(split, fieldsMoved, ignoreOrder: true);
        var dMethods = d.ChangedMethods.ToList();
        Check("(d) initialised fields moved to another partial file: exactly .cctor and .ctor changed",
            dMethods.Count == 2 && dMethods.Any(k => k.EndsWith("Worker::.cctor() : void", StringComparison.Ordinal))
                                && dMethods.Any(k => k.EndsWith("Worker::.ctor() : void", StringComparison.Ordinal)), d);

        // (e) attribute arguments: each change shows up as exactly one changed entry
        var eCases = new (string Label, string From, string To, EntryKind Kind, string Key)[]
        {
            ("constructor argument on a method", "\"note\", Level", "\"note2\", Level", EntryKind.Method, "Worker::Tagged(int32)"),
            ("named argument on a method", "Level = 3", "Level = 4", EntryKind.Method, "Worker::Tagged(int32)"),
            ("argument on a parameter", "(typeof(Bag), \"p\")", "(typeof(Bag), \"q\")", EntryKind.Method, "Worker::Tagged(int32)"),
            ("argument on a type", "\"type\"", "\"type2\"", EntryKind.Shape, "Worker/Bag::<type>"),
            ("argument on a property", "\"prop\"", "\"prop2\"", EntryKind.Shape, "Worker::<type>"),
            ("argument on a field", "\"field\"", "\"field2\"", EntryKind.Shape, "Worker::<type>"),
        };
        foreach (var c in eCases)
        {
            var sources = Split("Sample.Space", Members.Select(m => m.Replace(c.From, c.To)).ToArray(), moveInitialisedFields: false)
                .Select(f => f.Replace(c.From, c.To)).ToArray(); // the fixed field block too
            var edited = Build("e-" + c.Label.Replace(' ', '-'), sources);
            var r = Compare(split, edited, ignoreOrder: true);
            Check($"(e) attribute {c.Label} changed: exactly one changed entry ({c.Key})", OnlyChange(r, c.Kind, c.Key), r);
        }
        var eAsm = Compare(split, Build("e-assembly", Split("Sample.Space", Members, moveInitialisedFields: false, assemblyValue: "two")), ignoreOrder: true);
        Check("(e) assembly attribute changed: exactly the <assembly> entry changed", OnlyChange(eAsm, EntryKind.Assembly, "<assembly>::<metadata>"), eAsm);

        // (f) parameter metadata and generic constraints
        var fCases = new (string Label, string From, string To, string Key, string Line)[]
        {
            ("renamed parameter", "int value = 5) => value;", "int amount = 5) => amount;", "Worker::Tagged(int32)", "param 1 amount"),
            ("changed parameter default value", "int value = 5)", "int value = 6)", "Worker::Tagged(int32)", "param 1 value"),
            ("changed generic constraint", "where T : IComparable<T> =>", "where T : IComparable<T>, new() =>", "Worker::Constrained`1(!!0)", "generic !!0 T"),
        };
        foreach (var c in fCases)
        {
            var edited = Build("f-" + c.Label.Replace(' ', '-'), Split("Sample.Space", Members.Select(m => m.Replace(c.From, c.To)).ToArray(), moveInitialisedFields: false));
            var r = Compare(split, edited, ignoreOrder: true);
            bool ok = OnlyChange(r, EntryKind.Method, c.Key) && r.Changed[0].New[r.Changed[0].Index].StartsWith(c.Line, StringComparison.Ordinal);
            Check($"(f) {c.Label}: exactly one changed method ({c.Key}), first difference on \"{c.Line}...\"", ok, r);
        }

        // (g) embedded resources
        var gChanged = Build("g-resource", Split("Sample.Space", Members, moveInitialisedFields: false), ResourceText.Replace("beta", "BETA"));
        var g = Compare(split, gChanged, ignoreOrder: true, resourceDiff: true);
        Check("(g) changed resource: exactly that resource changed", OnlyChange(g, EntryKind.Resource, "<resources>::" + ResourceName), g);
        string gReport = Report.Markdown(g, "base", "new", new CompareOptions { ResourceDiff = true });
        Check("(g) --resource-diff shows the changed lines", gReport.Contains("\n- beta") && gReport.Contains("\n+ BETA") && gReport.Contains("@@ -1,"), g);
        var gMissing = Compare(split, Build("g-no-resource", Split("Sample.Space", Members, moveInitialisedFields: false), null), ignoreOrder: true);
        Check("(g) resource only in base: reported as only-in-base", gMissing.MetadataOnlyInBase == 1 && gMissing.Changed.Count == 0
            && gMissing.OnlyInBase.Single().EndsWith("<resources>::" + ResourceName, StringComparison.Ordinal), gMissing);

        // (h) the namespace map inside attribute typeof() arguments and explicit interface names
        var dump = new StringWriter();
        var dumpOptions = new CompareOptions { IgnoreOrder = true };
        dumpOptions.Map.Add(("Sample.Space", "Moved.Elsewhere"));
        Comparison.Dump(new[] { new AssemblyImage("Sample", "memory:base", single) }, dumpOptions, dump);
        string mapped = dump.ToString();
        Check("(h) mapped dump: typeof() argument mapped", mapped.Contains("attr Moved.Elsewhere.Worker/MarkerAttribute(typeof(Moved.Elsewhere.Worker/Nested), string \"note\")"), null);
        // (the compiler writes a generic argument of the same assembly without assembly qualification: "List`1[Ns.T]")
        Check("(h) mapped dump: generic typeof() argument mapped", mapped.Contains("property Other = typeof(System.Collections.Generic.List`1[Moved.Elsewhere.Worker/Nested])"), null);
        using (var view = new ModuleView("Sample", "memory:base", single, new NameMap(dumpOptions.Map)))
        {
            string qualified = view.Namer.SerializedType("System.Collections.Generic.Dictionary`2[[System.Int32, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e],[Sample.Space.Worker+Nested, Sample, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null]], System.Private.CoreLib, Version=10.0.0.0");
            Check("(h) assembly-qualified generic serialized name: qualification stripped, nesting '/', map applied",
                qualified == "System.Collections.Generic.Dictionary`2[[System.Int32],[Moved.Elsewhere.Worker/Nested]]", null);
            Check("(h) serialized name of a generated type of the module: resolved and normalised",
                view.Namer.SerializedType("Sample.Space.Worker+<Many>d__" + ManyOrdinal(single)) == "Moved.Elsewhere.Worker/<Many>d__@Many", null);
        }
        Check("(h) mapped dump: explicit interface method name of the iterator mapped",
            mapped.Contains("System.Collections.Generic.IEnumerable<Moved.Elsewhere.Worker.Nested>.GetEnumerator()"), null);
        Check("(h) mapped dump: no \"Sample.Space\" text left anywhere", !mapped.Contains("Sample.Space", StringComparison.Ordinal), null);
        var hPlain = Compare(single, moved, ignoreOrder: true, ("Sample.Space.Worker", "Moved.Elsewhere.Worker"));
        Check("(h) the same move mapped by its type name only: zero differences", !hPlain.HasDifferences, hPlain);

        // (i) --map-file parsing
        var parsed = MapFile.Parse(new[] { "# comment", "", "   A.B = C.D  ", "  # indented comment", "X=Y" }, "test.map");
        Check("(i) --map-file: two entries, comments and blank lines skipped, whitespace trimmed",
            parsed.Count == 2 && parsed[0] == ("A.B", "C.D") && parsed[1] == ("X", "Y"), null);
        bool threw = false;
        try { MapFile.Parse(new[] { "A.B" }, "test.map"); } catch (UsageException e) { threw = e.Message.Contains("test.map line 1"); }
        Check("(i) --map-file: a line without '=' is an error naming the line", threw, null);

        // (j) --keep-order
        var keepOptions = new CompareOptions { IgnoreOrder = true };
        keepOptions.KeepOrder.Add("Sample.Space.Worker");
        var j = Comparison.Run(new[] { new AssemblyImage("Sample", "memory:base", single) },
                               new[] { new AssemblyImage("Sample", "memory:new", split) }, keepOptions);
        Check("(j) --keep-order Sample.Space.Worker with --ignore-order: zero method diffs, member-order diff of Worker reported",
            j.MethodsChanged == 0 && j.OrderChanged > 0 && j.Changed.Any(d => d.Kind == EntryKind.Order && d.Key.EndsWith("Worker::<order>", StringComparison.Ordinal)), j);

        // (k) the source revision in AssemblyInformationalVersion does not count, the version itself does
        string[] Versioned(string version) => Split("Sample.Space", Members, moveInitialisedFields: false)
            .Append($"[assembly: System.Reflection.AssemblyInformationalVersion(\"{version}\")]").ToArray();
        var kGit = Build("k-git", Versioned("1.0.0+0123456789abcdef0123456789abcdef01234567"));
        var kOther = Compare(kGit, Build("k-git2", Versioned("1.0.0+fedcba9876543210fedcba9876543210fedcba98")), ignoreOrder: true);
        var kExport = Compare(kGit, Build("k-export", Versioned("1.0.0")), ignoreOrder: true);
        Check("(k) informational version: another commit, or no commit (export build), gives zero differences",
            !kOther.HasDifferences && !kExport.HasDifferences, kOther.HasDifferences ? kOther : kExport);
        var kVersion = Compare(kGit, Build("k-version", Versioned("1.0.1+0123456789abcdef0123456789abcdef01234567")), ignoreOrder: true);
        Check("(k) informational version: a changed version number is the one <assembly> difference",
            OnlyChange(kVersion, EntryKind.Assembly, "<assembly>::<metadata>"), kVersion);

        Console.WriteLine(_failures == 0 ? "self-test: PASSED" : $"self-test: FAILED ({_failures} checks)");
        return _failures == 0 ? 0 : 1;
    }

    private static void Check(string what, bool ok, CompareResult? result)
    {
        Console.WriteLine((ok ? "  PASS  " : "  FAIL  ") + what);
        if (ok)
            return;
        _failures++;
        if (result != null)
        {
            Console.WriteLine("        " + Report.Summary(result));
            foreach (var line in Report.Markdown(result, "base", "new", new CompareOptions()).Split('\n').Take(120))
                Console.WriteLine("        | " + line.TrimEnd('\r'));
        }
    }

    /// <summary>Exactly one difference in total: an entry of this kind whose key ends with / contains <paramref name="key"/>.</summary>
    private static bool OnlyChange(CompareResult r, EntryKind kind, string key) =>
        r.Changed.Count == 1 && r.Changed[0].Kind == kind && r.Changed[0].Key.Contains(key, StringComparison.Ordinal)
        && r.OnlyInBase.Count == 0 && r.OnlyInNew.Count == 0 && r.AssembliesOnlyInBase.Count == 0 && r.AssembliesOnlyInNew.Count == 0;

    private static CompareResult Compare(byte[] baseImage, byte[] newImage, bool ignoreOrder, params (string, string)[] map)
        => Compare(baseImage, newImage, ignoreOrder, false, map);

    private static CompareResult Compare(byte[] baseImage, byte[] newImage, bool ignoreOrder, bool resourceDiff, params (string, string)[] map)
    {
        var options = new CompareOptions { IgnoreOrder = ignoreOrder, ResourceDiff = resourceDiff };
        options.Map.AddRange(map);
        return Comparison.Run(new[] { new AssemblyImage("Sample", "memory:base", baseImage) },
                              new[] { new AssemblyImage("Sample", "memory:new", newImage) }, options);
    }

    // ---- sample sources -------------------------------------------------------------------------------------------

    private static string[] Single(string ns, string[] members)
    {
        var lines = new List<string> { Usings, AssemblyAttribute, $"namespace {ns};", "public partial class Worker", "{",
            FieldCounter, FieldSecond, FieldTable, FieldOffset, FieldItems, FieldHook, FieldLevel, FieldPing, FieldPlain };
        lines.AddRange(members.Select(m => "    " + m));
        lines.Add("}");
        return new[] { string.Join("\n", lines) };
    }

    /// <summary>
    /// Two partial files: file 1 gets the odd members in reverse order, file 2 the even members in reverse order.
    /// With <paramref name="moveInitialisedFields"/> s_counter and _offset move to the start of file 2.
    /// <paramref name="assemblyValue"/> is the value of the assembly attribute (file 1).
    /// </summary>
    private static string[] Split(string ns, string[] members, bool moveInitialisedFields, string assemblyValue = "one")
    {
        var file1 = new List<string> { Usings, AssemblyAttribute.Replace("\"one\"", "\"" + assemblyValue + "\""),
            $"namespace {ns};", "public partial class Worker", "{" };
        file1.AddRange(moveInitialisedFields
            ? new[] { FieldSecond, FieldTable, FieldItems, FieldHook, FieldLevel, FieldPing, FieldPlain }
            : new[] { FieldCounter, FieldSecond, FieldTable, FieldOffset, FieldItems, FieldHook, FieldLevel, FieldPing, FieldPlain });
        file1.AddRange(members.Where((_, i) => i % 2 == 1).Reverse().Select(m => "    " + m));
        file1.Add("}");

        var file2 = new List<string> { Usings, $"namespace {ns};", "public partial class Worker", "{" };
        if (moveInitialisedFields)
            file2.AddRange(new[] { FieldCounter, FieldOffset });
        file2.AddRange(members.Where((_, i) => i % 2 == 0).Reverse().Select(m => "    " + m));
        file2.Add("}");
        return new[] { string.Join("\n", file1), string.Join("\n", file2) };
    }

    // ---- Roslyn ---------------------------------------------------------------------------------------------------

    private static List<MetadataReference>? _references;

    /// <summary>
    /// Compiles the sources (Release, deterministic) into an in-memory assembly named "Sample", with the text resource
    /// <see cref="ResourceName"/> embedded (pass null to leave it out).
    /// </summary>
    private static byte[] Build(string label, string[] sources, string? resourceText = ResourceText)
    {
        _references ??= ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(p => Path.GetFileName(p).StartsWith("System.", StringComparison.OrdinalIgnoreCase)
                        || Path.GetFileName(p).Equals("netstandard.dll", StringComparison.OrdinalIgnoreCase)
                        || Path.GetFileName(p).Equals("mscorlib.dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList();

        var trees = sources.Select((s, i) => CSharpSyntaxTree.ParseText(s, new CSharpParseOptions(LanguageVersion.Latest), path: $"{label}{i}.cs"));
        var compilation = CSharpCompilation.Create("Sample", trees, _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release,
                deterministic: true, nullableContextOptions: NullableContextOptions.Disable));
        using var stream = new MemoryStream();
        var resources = resourceText == null ? null : new[]
        {
            new ResourceDescription(ResourceName, () => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(resourceText)), isPublic: true),
        };
        var emit = compilation.Emit(stream, manifestResources: resources);
        if (!emit.Success)
        {
            var errors = string.Join("\n", emit.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
            throw new InvalidOperationException($"self-test sample '{label}' does not compile:\n{errors}");
        }
        byte[] image = stream.ToArray();
        if (KeepDir != null)
        {
            string dir = Path.Combine(KeepDir, label);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "Sample.dll"), image);
        }
        return image;
    }

    /// <summary>The raw method ordinal in the state machine name of Worker.Many ("&lt;Many&gt;d__N") of an image.</summary>
    private static string ManyOrdinal(byte[] image)
    {
        string name = GeneratedNames(image).Single(n => n.StartsWith("<Many>d__", StringComparison.Ordinal));
        return name["<Many>d__".Length..];
    }

    /// <summary>Every raw compiler-generated type / method / field name of an image (before normalisation).</summary>
    private static HashSet<string> GeneratedNames(byte[] image)
    {
        using var pe = new PEReader(ImmutableArray.Create(image));
        var md = pe.GetMetadataReader();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var th in md.TypeDefinitions)
        {
            var td = md.GetTypeDefinition(th);
            names.Add(md.GetString(td.Name));
            foreach (var mh in td.GetMethods()) names.Add(md.GetString(md.GetMethodDefinition(mh).Name));
            foreach (var fh in td.GetFields()) names.Add(md.GetString(md.GetFieldDefinition(fh).Name));
        }
        names.RemoveWhere(n => !n.StartsWith('<'));
        return names;
    }
}
