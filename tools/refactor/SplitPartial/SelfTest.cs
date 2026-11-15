// SelfTest.cs: "SplitPartial --self-test". Writes built-in sample files into a scratch folder under the system temp
// folder (TEMP / TMP), runs real maps over them through the same code path as the command line, and checks:
//   * block and file-scoped namespaces, CRLF and LF files, with and without BOM, a file header comment, usings;
//   * name selectors (all overloads), signature selectors (one overload, generics, ref), nested types, a nested
//     target class (containing class made partial too), section selectors, an already-partial generic class;
//   * every refusal (initialised field / auto-property / event, static and instance constructors, struct fields,
//     fields / constants / properties without the "allowFieldMoves" opt-in, a wrong allowFieldMoves entry,
//     directives, members already in another part, unmatched selectors, members matched by two parts, missing
//     headers, existing part files, bad part names) exits 1 and leaves every file byte-identical;
//   * the "allowFieldMoves" opt-in lets exactly the listed fields / properties move (and not initialised ones);
//   * every result re-parses, compiles (against the runtime's own assemblies) exactly like the input, and the
//     multiset of members over all output files equals the input's.
// The scratch folder is deleted afterwards.

using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SplitPartial;

internal static class SelfTest
{
    // ---- samples -----------------------------------------------------------------------------------------------------
    // Written with LF here and converted to the line ending each case needs.

    /// <summary>Block namespace, header comment, usings, overloads, sections, a nested type and refusable members.</summary>
    private const string ShopSample = """
        // Sample header: licence line.
        // Second header line.
        using System;
        using System.Collections.Generic;

        namespace Demo.Block
        {
            /// <summary>The demo class.</summary>
            [System.Diagnostics.DebuggerDisplay("Shop")]
            public static class Shop
            {
                public const int Max = 3;

                private static readonly Dictionary<int, string> names = new();
                private static int counter;
                public static int Level { get; set; } = 2;
                public static event Action Changed = delegate { };

                static Shop() { counter = 1; }

                /// <summary>Adds one.</summary>
                public static int Add(int a) => a + 1;

                /// <summary>Adds text.</summary>
                public static string Add(string a) => a + "1";

                public static int Count => counter;

                private static void Helper<T>(List<T> list, ref int x) { x = list.Count + Max + Level; }

                // ---- Network --------------------------------------------------------------
                // research note: sub 0x12 (FUN_140001000)
                public static void SendFull() { counter++; Changed(); }

                /* block comment kept */
                public static void SendWeapon(int id)
                {
                    if (names.ContainsKey(id))
                        counter += id;
                }

                // ---- Weapons --------------------------------------------------------------
                public sealed class Weapon
                {
                    public int Id { get; set; } = 4;
                }

                public static Weapon Make() => new Weapon();

                // ---- Misc -----------------------------------------------------------------
                #region misc
                public static int Misc() => 1;
                #endregion
            }
        }
        """;

    /// <summary>File-scoped namespace; the class to split is a struct nested in a class.</summary>
    private const string OuterSample = """
        using System;

        namespace Demo.FileScoped;

        /// <summary>Outer.</summary>
        internal class Outer
        {
            private int x;

            internal struct Inner
            {
                public int A;

                public Inner(int a) { A = a; }

                public int Twice() => A * 2;

                public int Thrice() => A * 3;

                public override string ToString() => A.ToString();
            }

            public int Get() => x;

            public void Set(int v) => x = v;
        }
        """;

    /// <summary>Conditional compilation and a #nullable line in the middle of the class.</summary>
    private const string IfSample = """
        namespace Demo.Cond
        {
            public static class Cond
            {
                public static int Zero() => 0;

                public static int Three() => 3;

        #if !SPLITPARTIAL_NEVER_DEFINED
                public static int One() => 1;

                public static int Two() => 2;
        #endif

                public static int Six() => 6;

        #nullable enable
                public static string Four() => "4";

                public static string Five() => "5";
            }
        }
        """;

    /// <summary>A whole file wrapped in #if: only a human should split it.</summary>
    private const string WrappedSample = """
        // Wrapped file.
        #if !SPLITPARTIAL_NEVER_DEFINED
        namespace Demo.Wrapped
        {
            public static class Wrapped
            {
                public static int One() => 1;
            }
        }
        #endif
        """;

    /// <summary>No namespace, generic, already partial, with a second part in another file.</summary>
    private const string RepoSample = """
        using System.Collections.Generic;

        public partial class Repo<T> where T : class
        {
            private readonly List<T> items = new List<T>();

            public T Find(int i) => items[i];

            public int Total() => items.Count + Extra();
        }
        """;

    private const string RepoExtraSample = """
        public partial class Repo<T>
        {
            public int Extra() => 1;
        }
        """;

    // ---- runner ------------------------------------------------------------------------------------------------------

    private static int passed, failed;
    private static TextWriter log = Console.Out;
    private static string scratch = "";
    private static List<MetadataReference>? references;

    public static int Run(TextWriter output)
    {
        log = output;
        passed = failed = 0;
        scratch = Path.Combine(Path.GetTempPath(), "SplitPartial-selftest-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(scratch);
        try
        {
            Codec();
            BlockNamespaceCrlfBom();
            FileScopedLfNested();
            AlreadyPartialGeneric();
            Refusals();
        }
        catch (Exception e)
        {
            Fail($"unexpected exception: {e}");
        }
        finally
        {
            try { Directory.Delete(scratch, recursive: true); } catch (IOException) { }
        }
        log.WriteLine($"self-test: {passed} checks passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    private static void Check(bool ok, string what)
    {
        if (ok)
            passed++;
        else
            Fail(what);
    }

    private static void Fail(string what)
    {
        failed++;
        log.WriteLine("FAIL: " + what);
    }

    private static string NewDir(string name)
    {
        string d = Path.Combine(scratch, name);
        Directory.CreateDirectory(d);
        return d;
    }

    private static void Put(string dir, string file, string lfText, string eol, bool bom) =>
        FileCodec.Write(Path.Combine(dir, file), lfText.ReplaceLineEndings("\n").Replace("\n", eol) + eol, bom);

    private static string Get(string dir, string file) => FileCodec.Read(Path.Combine(dir, file)).Text;

    private static string MapJson(string file, string cls, Dictionary<string, string[]> parts, Dictionary<string, string>? headers = null,
        string[]? allowFieldMoves = null)
    {
        headers ??= parts.Keys.ToDictionary(p => p, p => $"Sample part {p}: what the part holds, written as one paragraph "
            + "that is long enough to be wrapped over more than one comment line by the header writer of SplitPartial.");
        var map = new Dictionary<string, object> { ["file"] = file, ["class"] = cls, ["parts"] = parts, ["headers"] = headers };
        if (allowFieldMoves != null)
            map["allowFieldMoves"] = allowFieldMoves;
        return JsonSerializer.Serialize(map);
    }

    private static (int Code, string Out, string Err) RunMap(string dir, string json, bool dryRun = false)
    {
        string mapPath = Path.Combine(dir, "map.json");
        File.WriteAllText(mapPath, json);
        var o = new StringWriter();
        var e = new StringWriter();
        int code = Runner.Run(mapPath, dryRun, o, e);
        File.Delete(mapPath);
        return (code, o.ToString(), e.ToString());
    }

    /// <summary>File name → bytes of every file in the folder: proves a refused run wrote nothing.</summary>
    private static Dictionary<string, string> Snapshot(string dir) =>
        Directory.EnumerateFiles(dir).ToDictionary(f => Path.GetFileName(f), f => Convert.ToBase64String(File.ReadAllBytes(f)));

    private static bool SameSnapshot(Dictionary<string, string> a, Dictionary<string, string> b) =>
        a.Count == b.Count && a.All(kv => b.TryGetValue(kv.Key, out string? v) && v == kv.Value);

    private static bool HasLoneLf(string s) => Regex.IsMatch(s, "(?<!\r)\n");

    /// <summary>Compile errors of a set of sources against the running runtime's assemblies.</summary>
    private static List<string> CompileErrors(IEnumerable<string> sources)
    {
        references ??= ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(p => Path.GetFileName(p) is var n && (n.StartsWith("System.", StringComparison.Ordinal) || n is "mscorlib.dll" or "netstandard.dll"))
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList();
        var parse = new CSharpParseOptions(LanguageVersion.Preview);
        CSharpCompilation c = CSharpCompilation.Create("SplitPartialSelfTest",
            sources.Select(s => CSharpSyntaxTree.ParseText(s, parse)), references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        return c.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
    }

    /// <summary>Sorted texts of the direct members of every declaration named <paramref name="type"/> in the sources.</summary>
    private static List<string> MembersOf(IEnumerable<string> sources, string type)
    {
        var list = sources.SelectMany(s => CSharpSyntaxTree.ParseText(s).GetCompilationUnitRoot().DescendantNodes()
                .OfType<TypeDeclarationSyntax>().Where(t => t.Identifier.Text == type)
                .SelectMany(t => t.Members)
                .Where(m => !(m is TypeDeclarationSyntax nested && nested.Identifier.Text == type))
                .Select(m => m.ToString()))
            .ToList();
        list.Sort(StringComparer.Ordinal);
        return list;
    }

    /// <summary>Member names of the first declaration named <paramref name="type"/>, in order.</summary>
    private static List<string> MemberOrder(string source, string type) =>
        CSharpSyntaxTree.ParseText(source).GetCompilationUnitRoot().DescendantNodes().OfType<TypeDeclarationSyntax>()
            .First(t => t.Identifier.Text == type).Members
            .Select(m => m switch
            {
                MethodDeclarationSyntax x => x.Identifier.Text,
                ConstructorDeclarationSyntax x => x.Identifier.Text,
                PropertyDeclarationSyntax x => x.Identifier.Text,
                BaseFieldDeclarationSyntax x => x.Declaration.Variables[0].Identifier.Text,
                BaseTypeDeclarationSyntax x => x.Identifier.Text,
                _ => m.Kind().ToString(),
            })
            .ToList();

    // ---- cases -------------------------------------------------------------------------------------------------------

    private static void Codec()
    {
        string s = "xé\r\n";
        Check(FileCodec.Decode(FileCodec.Encode(s, true)) == (s, true), "codec: BOM round trip");
        Check(FileCodec.Decode(FileCodec.Encode(s, false)) == (s, false), "codec: no-BOM round trip");
        bool threw = false;
        try { FileCodec.Decode([0xC3, 0x28]); } catch (System.Text.DecoderFallbackException) { threw = true; }
        Check(threw, "codec: invalid UTF-8 is an error");
        Check(Text.DetectEol("a\r\nb\r\n", out _) == "\r\n" && Text.DetectEol("a\nb\n", out _) == "\n", "eol detection");
        Check(Banners.Normalise("// ---- Packets ----------") == "Packets" && Banners.Normalise("Packets") == "Packets", "banner normalise");
    }

    private static void BlockNamespaceCrlfBom()
    {
        string dir = NewDir("block");
        Put(dir, "Shop.cs", ShopSample, "\r\n", bom: true);
        string input = Get(dir, "Shop.cs");
        Check(CompileErrors([input]).Count == 0, "block: the sample compiles: " + string.Join("; ", CompileErrors([input])));

        string json = MapJson("Shop.cs", "Shop", new()
        {
            ["Network"] = ["Max", "section:// ---- Network", "Add(int)"],
            ["Weapons"] = ["section:Weapons", "Helper(List<T>, ref int)"],
        }, allowFieldMoves: ["Max"]);

        // Dry run: plan printed, nothing written.
        var before = Snapshot(dir);
        var dry = RunMap(dir, json, dryRun: true);
        Check(dry.Code == 0, "block: dry run exit 0: " + dry.Err);
        Check(dry.Out.Contains("part Network -> Shop.Network.cs: 4 members") && dry.Out.Contains("part Weapons -> Shop.Weapons.cs: 3 members"),
            "block: dry run plan lists the parts: " + dry.Out);
        Check(dry.Out.Contains("dry run: nothing written."), "block: dry run says so");
        Check(SameSnapshot(before, Snapshot(dir)), "block: dry run wrote nothing");

        var run = RunMap(dir, json);
        Check(run.Code == 0, "block: run exit 0: " + run.Err);
        if (run.Code != 0)
            return;
        byte[] mainBytes = File.ReadAllBytes(Path.Combine(dir, "Shop.cs"));
        string main = Get(dir, "Shop.cs"), net = Get(dir, "Shop.Network.cs"), weap = Get(dir, "Shop.Weapons.cs");
        Check(mainBytes[0] == 0xEF && File.ReadAllBytes(Path.Combine(dir, "Shop.Network.cs"))[0] == 0xEF, "block: BOM kept on main and part");
        Check(!HasLoneLf(main) && !HasLoneLf(net) && !HasLoneLf(weap), "block: CRLF only");
        Check(main.Contains("    public static partial class Shop\r\n"), "block: partial added to the main class");
        Check(main.Contains("[System.Diagnostics.DebuggerDisplay(\"Shop\")]") && !net.Contains("DebuggerDisplay"), "block: attributes stay in main only");
        Check(main.Contains("    {\r\n        private static readonly Dictionary"), "block: no blank line after the brace once the first member moved");
        Check(MemberOrder(main, "Shop").SequenceEqual(["names", "counter", "Level", "Changed", "Shop", "Add", "Count", "Misc"]),
            "block: unmapped members stay in order: " + string.Join(",", MemberOrder(main, "Shop")));
        Check(main.Contains("Add(string a)") && !main.Contains("Add(int a)"), "block: signature selector moved one overload");
        Check(net.StartsWith("// Sample header: licence line.\r\n// Second header line.\r\n\r\n// Shop.Network.cs: part of the partial class Shop (main file: Shop.cs).\r\n//\r\n// Sample part Network:"),
            "block: file header + part header: " + net[..Math.Min(net.Length, 200)]);
        Check(net.Contains("\r\n\r\nusing System;\r\nusing System.Collections.Generic;\r\n\r\nnamespace Demo.Block\r\n{\r\n    public static partial class Shop\r\n    {\r\n        public const int Max = 3;\r\n\r\n        /// <summary>Adds one.</summary>"),
            "block: usings, namespace, class line, first member without leading blank");
        Check(net.Contains("        // ---- Network ----") && net.Contains("// research note: sub 0x12") && net.Contains("/* block comment kept */"),
            "block: banner and notes moved with the section");
        Check(!net.Contains("class Weapon") && net.Contains("SendWeapon"), "block: the section stops at the next banner");
        Check(net.EndsWith("        }\r\n    }\r\n}\r\n"), "block: closing braces and final line ending");
        Check(weap.IndexOf("Helper<T>", StringComparison.Ordinal) < weap.IndexOf("class Weapon", StringComparison.Ordinal)
            && weap.Contains("Make()") && weap.Contains("// ---- Weapons"), "block: weapons part in source order");
        Check(!weap.Contains("// ---- Misc") && main.Contains("// ---- Misc"), "block: Misc banner stays");
        Check(Text.WrapComment("x", "").Count() == 1 && net.Split("\r\n").All(l => l.Length <= 120), "block: header wrapped at 120 columns");

        string[] outputs = [main, net, weap];
        Check(MembersOf([input], "Shop").SequenceEqual(MembersOf(outputs, "Shop")), "block: member multiset unchanged");
        List<string> errs = CompileErrors(outputs);
        Check(errs.Count == 0, "block: the split compiles: " + string.Join("; ", errs));

        // The same map again: the members are now in other parts.
        var again = RunMap(dir, json);
        Check(again.Code == 1 && again.Err.Contains("\"Max\" is already in another partial file part (Shop.Network.cs)"),
            "block: rerun refuses members already in another part: " + again.Err);
    }

    private static void FileScopedLfNested()
    {
        string dir = NewDir("filescoped");
        Put(dir, "Outer.cs", OuterSample, "\n", bom: false);
        string input = Get(dir, "Outer.cs");
        var run = RunMap(dir, MapJson("Outer.cs", "Outer.Inner", new() { ["Math"] = ["Twice", "Thrice()"] }));
        Check(run.Code == 0, "file-scoped: run exit 0: " + run.Err);
        if (run.Code != 0)
            return;
        string main = Get(dir, "Outer.cs"), part = Get(dir, "Outer.Inner.Math.cs");
        Check(File.ReadAllBytes(Path.Combine(dir, "Outer.Inner.Math.cs"))[0] == (byte)'/', "file-scoped: no BOM added");
        Check(!main.Contains('\r') && !part.Contains('\r'), "file-scoped: LF only");
        Check(main.Contains("internal partial class Outer\n") && main.Contains("    internal partial struct Inner\n"),
            "file-scoped: partial added to the struct and its containing class");
        Check(part.Contains("using System;\n\nnamespace Demo.FileScoped;\n\ninternal partial class Outer\n{\n    internal partial struct Inner\n    {\n        public int Twice() => A * 2;\n\n        public int Thrice()"),
            "file-scoped: wrapper: " + part);
        Check(part.EndsWith("    }\n}\n") && !part.Contains("/// <summary>Outer."), "file-scoped: closers, no copied doc comment");
        Check(main.Contains("public Inner(int a)") && main.Contains("public override string ToString()") && !main.Contains("Twice"),
            "file-scoped: the rest stays");
        Check(MembersOf([input], "Inner").SequenceEqual(MembersOf([main, part], "Inner"))
            && MembersOf([input], "Outer").Count(m => !m.Contains("struct Inner")) == MembersOf([main, part], "Outer").Count(m => !m.Contains("struct Inner")),
            "file-scoped: member multiset unchanged");
        List<string> errs = CompileErrors([main, part]);
        Check(CompileErrors([input]).Count == 0 && errs.Count == 0, "file-scoped: compiles: " + string.Join("; ", errs));
    }

    private static void AlreadyPartialGeneric()
    {
        string dir = NewDir("partial");
        Put(dir, "Repo.cs", RepoSample, "\r\n", bom: false);
        Put(dir, "Repo.Extra.cs", RepoExtraSample, "\r\n", bom: false);
        string input = Get(dir, "Repo.cs"), extra = Get(dir, "Repo.Extra.cs");
        var run = RunMap(dir, MapJson("Repo.cs", "Repo", new() { ["Queries"] = ["Find"] }));
        Check(run.Code == 0, "partial: run exit 0: " + run.Err);
        if (run.Code != 0)
            return;
        string main = Get(dir, "Repo.cs"), part = Get(dir, "Repo.Queries.cs");
        Check(main.Contains("public partial class Repo<T> where T : class\r\n") && !main.Contains("partial partial"), "partial: main declaration unchanged");
        Check(part.StartsWith("// Repo.Queries.cs: part of the partial class Repo (main file: Repo.cs).\r\n"), "partial: no file header to copy");
        Check(part.Contains("using System.Collections.Generic;\r\n\r\npublic partial class Repo<T>\r\n{\r\n    public T Find(int i)"),
            "partial: global namespace, type parameters kept, constraints left out: " + part);
        List<string> errs = CompileErrors([main, part, extra]);
        Check(CompileErrors([input, extra]).Count == 0 && errs.Count == 0, "partial: compiles: " + string.Join("; ", errs));
        Check(MembersOf([input, extra], "Repo").SequenceEqual(MembersOf([main, part, extra], "Repo")), "partial: member multiset unchanged");
    }

    private static void Refusals()
    {
        var cases = new (string Name, string Sample, string File, string Class, Dictionary<string, string[]> Parts, Dictionary<string, string>? Headers, string Expect)[]
        {
            ("initialised field", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["names"] }, null, "is a field with an initialiser"),
            ("initialised auto-property", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["Level"] }, null, "is an auto-property with an initialiser"),
            ("initialised event", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["Changed"] }, null, "is an event with an initialiser"),
            ("static constructor", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["Shop"] }, null, "is an explicit static constructor"),
            ("region directive", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["Misc"] }, null, "preceded by the directive \"#region misc\""),
            ("unmatched name", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["Nope"] }, null, "\"Nope\" matched nothing"),
            ("unmatched signature", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["Add(long)"] }, null, "\"Add(long)\" matched nothing"),
            ("unmatched section", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["section:Nothing here"] }, null, "\"section:Nothing here\" matched nothing"),
            ("two parts", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["SendFull"], ["Ai"] = ["section:Network"] }, null, "is matched by two parts"),
            ("missing header", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["SendFull"] }, new Dictionary<string, string>(), "has no header summary"),
            ("bad part name", ShopSample, "Shop.cs", "Shop", new() { ["net-work"] = ["SendFull"] }, null, "must be a PascalCase identifier"),
            ("existing part file", ShopSample, "Shop.cs", "Shop", new() { ["Network"] = ["SendFull"] }, null, "Shop.Network.cs already exists"),
            ("unknown class", ShopSample, "Shop.cs", "Shopp", new() { ["Network"] = ["SendFull"] }, null, "class Shopp is not declared"),
            ("struct field", OuterSample, "Outer.cs", "Inner", new() { ["Math"] = ["A"] }, null, "is an instance field of a struct"),
            ("instance constructor", OuterSample, "Outer.cs", "Inner", new() { ["Math"] = ["Inner"] }, null, "is an instance constructor"),
            ("inside #if", IfSample, "Cond.cs", "Cond", new() { ["Debug"] = ["Two"] }, null, "is inside an #if block"),
            ("after #nullable", IfSample, "Cond.cs", "Cond", new() { ["Debug"] = ["Five"] }, null, "after the directive \"#nullable enable\""),
            ("file wrapped in #if", WrappedSample, "Wrapped.cs", "Wrapped", new() { ["Ones"] = ["One"] }, null, "the top of the file holds the directive \"#if !SPLITPARTIAL_NEVER_DEFINED\""),
            ("member in another part", RepoSample, "Repo.cs", "Repo", new() { ["Queries"] = ["Extra"] }, null, "\"Extra\" is already in another partial file part (Repo.Extra.cs)"),
        };

        int n = 0;
        foreach (var c in cases)
        {
            string dir = NewDir("refuse" + n++);
            Put(dir, c.File, c.Sample, "\r\n", bom: true);
            if (c.Sample == RepoSample)
                Put(dir, "Repo.Extra.cs", RepoExtraSample, "\r\n", bom: false);
            if (c.Name == "existing part file")
                File.WriteAllText(Path.Combine(dir, "Shop.Network.cs"), "// placeholder\n");
            var before = Snapshot(dir);
            var run = RunMap(dir, MapJson(c.File, c.Class, c.Parts, c.Headers));
            Check(run.Code == 1 && run.Err.Contains(c.Expect, StringComparison.Ordinal) && run.Err.Contains("nothing written."),
                $"refusal '{c.Name}': exit {run.Code}, expected \"{c.Expect}\" in: {run.Err}");
            Check(SameSnapshot(before, Snapshot(dir)), $"refusal '{c.Name}': files unchanged");
        }

        // Member order: fields, constants and properties move only with the map's "allowFieldMoves" opt-in.
        const string orderReason = "its declaration order is behaviour for types read by reflection";
        var orderCases = new (string Name, string[] Selectors, string[]? Allow, string Expect)[]
        {
            ("uninitialised field without opt-in", ["counter"], null, "refused: field counter (line"),
            ("constant without opt-in", ["Max"], null, "refused: const Max (line"),
            ("property without opt-in", ["Count"], null, "refused: property Count (line"),
            ("opt-in for another member only", ["counter", "Count"], ["counter"], "refused: property Count (line"),
            ("opt-in does not lift the initialiser rule", ["names"], ["names"], "is a field with an initialiser"),
            ("allowFieldMoves names no member", ["SendFull"], ["Nope"], "allowFieldMoves: \"Nope\" is not a member of class Shop"),
            ("allowFieldMoves names a method", ["SendFull"], ["SendFull"], "allowFieldMoves: \"SendFull\" is a method"),
        };
        foreach (var c in orderCases)
        {
            string dir = NewDir("order" + n++);
            Put(dir, "Shop.cs", ShopSample, "\r\n", bom: true);
            var before = Snapshot(dir);
            var run = RunMap(dir, MapJson("Shop.cs", "Shop", new() { ["Network"] = c.Selectors }, allowFieldMoves: c.Allow));
            bool reasonShown = !c.Expect.StartsWith("refused: ", StringComparison.Ordinal)
                || (run.Err.Contains(orderReason, StringComparison.Ordinal) && run.Err.Contains("\"allowFieldMoves\"", StringComparison.Ordinal));
            Check(run.Code == 1 && run.Err.Contains(c.Expect, StringComparison.Ordinal) && reasonShown && run.Err.Contains("nothing written."),
                $"refusal '{c.Name}': exit {run.Code}, expected \"{c.Expect}\" (and the reason) in: {run.Err}");
            Check(SameSnapshot(before, Snapshot(dir)), $"refusal '{c.Name}': files unchanged");
        }

        // The opt-in: the listed field and property move, and the result still compiles.
        string odir = NewDir("order-opt-in");
        Put(odir, "Shop.cs", ShopSample, "\r\n", bom: true);
        string oinput = Get(odir, "Shop.cs");
        var optIn = RunMap(odir, MapJson("Shop.cs", "Shop", new() { ["State"] = ["counter", "Count"] }, allowFieldMoves: ["counter", "Count"]));
        Check(optIn.Code == 0, "opt-in: allowFieldMoves lets counter and Count move: " + optIn.Err);
        if (optIn.Code == 0)
        {
            string omain = Get(odir, "Shop.cs"), opart = Get(odir, "Shop.State.cs");
            Check(opart.Contains("private static int counter;") && opart.Contains("public static int Count => counter;")
                && !omain.Contains("private static int counter;"), "opt-in: the field and the property are in the part file");
            List<string> oerrs = CompileErrors([omain, opart]);
            Check(oerrs.Count == 0 && MembersOf([oinput], "Shop").SequenceEqual(MembersOf([omain, opart], "Shop")),
                "opt-in: compiles, member multiset unchanged: " + string.Join("; ", oerrs));
        }
        // An opt-in that no part uses is only a warning.
        string wodir = NewDir("order-unused");
        Put(wodir, "Shop.cs", ShopSample, "\r\n", bom: true);
        var unused = RunMap(wodir, MapJson("Shop.cs", "Shop", new() { ["Network"] = ["SendFull"] }, allowFieldMoves: ["counter"]), dryRun: true);
        Check(unused.Code == 0 && unused.Out.Contains("allowFieldMoves: \"counter\" is listed but no part selects it"),
            "opt-in listed but unused: a warning only: " + unused.Out + unused.Err);

        // Before the #if block and the #nullable line, members of the same file still move.
        string cdir = NewDir("cond");
        Put(cdir, "Cond.cs", IfSample, "\r\n", bom: false);
        var cond = RunMap(cdir, MapJson("Cond.cs", "Cond", new() { ["Plain"] = ["Zero", "Three"] }));
        Check(cond.Code == 0 && Get(cdir, "Cond.cs").Contains("#if !SPLITPARTIAL_NEVER_DEFINED") && Get(cdir, "Cond.Plain.cs").Contains("Three() => 3"),
            "cond: members outside #if / before #nullable move: " + cond.Err);

        // A refused section prints the members that could move instead, as selectors.
        string hdir = NewDir("hint");
        Put(hdir, "Shop.cs", ShopSample, "\r\n", bom: true);
        var hint = RunMap(hdir, MapJson("Shop.cs", "Shop", new() { ["Extras"] = ["section:Misc"] }));
        Check(hint.Code == 1 && hint.Out.Contains("hint: the movable members of \"section:Misc\" (Extras): []"),
            "hint: refused section lists its movable members: " + hint.Out + hint.Err);

        // Not a refusal, but worth a warning: the banner leaves with the first member while the section stays.
        string wdir = NewDir("warning");
        Put(wdir, "Shop.cs", ShopSample, "\r\n", bom: true);
        var warn = RunMap(wdir, MapJson("Shop.cs", "Shop", new() { ["Network"] = ["SendFull"] }), dryRun: true);
        Check(warn.Code == 0 && warn.Out.Contains("warning: the banner \"Network\" moves with method SendFull() to Network"),
            "warning: orphaned section banner: " + warn.Out + warn.Err);
    }
}
