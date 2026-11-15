// IlCompare: compares two builds of the server method by method, as normalised IL.
//
// Purpose: the rewrite (Part 1) moves code between files, partial classes, namespaces and projects without changing
// behaviour. This tool proves such a step: it compares every method of every type of the "base" build with the same
// method of the "new" build and reports what differs. A pure move must give zero differences.
//
// Usage:
//   IlCompare <baseDirOrDll> <newDirOrDll> [--assembly Name ...] [--map OldPrefix=NewPrefix ...] [--map-file path]
//             [--ignore-order] [--keep-order TypePrefix ...] [--bodies-only] [--pool] [--resource-diff] [--report out.md]
//   IlCompare --dump <dirOrDll> [--assembly Name ...] [--map Old=New ...] [--map-file path] [--ignore-order] [--report out.txt]
//   IlCompare --self-test [--keep-samples DIR]
//
//   <baseDirOrDll> / <newDirOrDll>
//       A build output folder (every managed *.dll / *.exe directly inside it) or one assembly file. Folders are paired
//       by assembly name; two files are always paired with each other. Byte-identical pairs are skipped (deterministic
//       builds of unchanged code). Build both sides with the same configuration, ideally
//       `-c Release -p:Deterministic=true`.
//   --assembly Name     only compare these assemblies (file name without extension; repeatable, or comma separated).
//   --map Old=New       map a namespace / type prefix of the base build to its new name (repeatable). Applied to every
//                       type name of the base side, inside IL tokens and signatures too, inside typeof() arguments of
//                       attributes and inside the names of explicit interface implementations.
//   --map-file path     read more --map entries from a file: one "Old=New" per line; blank lines and lines starting
//                       with '#' are skipped (for long lists that do not fit on a command line).
//   --ignore-order      member declaration order does not count (needed when members move between partial files).
//                       Struct field order (memory layout) still counts.
//   --keep-order Prefix with --ignore-order: member order still counts for the types with this (new) name prefix
//                       (repeatable). For types read by reflection in declaration order (see the README).
//   --bodies-only       do not compare method flags (access, virtual, static …), parameter names / defaults, generic
//                       constraints and attributes, only signatures + bodies (+ type shapes and resources).
//   --resource-diff     the report shows a line diff of every changed text resource.
//   --pool              key types without their assembly, so types that moved between assemblies still pair up.
//   --report out.md     write the full Markdown report there (stdout then only gets the summary line).
//   --dump              print every entry of ONE input exactly as it is compared (keys + normalised lines), to the
//                       --report file or stdout. Two dumps can be diffed with any text diff tool.
//   --self-test         compile small C# samples in memory (Roslyn) and check the tool against them.
//                       "--keep-samples DIR" also writes the compiled samples to DIR/<label>/Sample.dll.
//
// What is compared (see MethodRenderer / Comparison / Naming for the details):
//   every method (".ctor" / ".cctor", nested and compiler-generated types included) by type full name + method name +
//   signature; the body as decoded IL with branch targets as relative instruction indexes, metadata tokens resolved to
//   names, string literals, RVA data by content hash, the local variable signature, exception regions and max stack;
//   plus per type its flags, base type, interfaces, layout, fields, properties and events; parameter metadata, generic
//   constraints and custom attributes everywhere (decoded to text); the assembly definition and attributes; every
//   manifest resource by name + SHA-256 (MetadataRenderer). Compiler-generated names that carry a method
//   ordinal (lambdas, closures, state machines, local functions, delegate caches) are renamed by their owning method,
//   so moving members between partial files gives no diffs.
//
// Exit code: 0 = identical (self-test: passed), 1 = differences (self-test: failed), 2 = error.
//
// Example (repo root, two build outputs of the same project):
//   dotnet run --project tools/refactor/IlCompare -c Release -- out/step-a/WorldServer out/step-b/WorldServer \
//       --assembly LandmarkEmulator.WorldServer --ignore-order --report out/ilcompare.md

using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace IlCompare;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--self-test"))
            {
                int keep = Array.IndexOf(args, "--keep-samples");
                if (keep >= 0)
                    SelfTest.KeepDir = keep + 1 < args.Length ? args[keep + 1] : throw new UsageException("--keep-samples needs a folder");
                return SelfTest.Run();
            }
            if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
            {
                PrintUsage();
                return args.Length == 0 ? 2 : 0;
            }
            return Compare(args);
        }
        catch (UsageException e)
        {
            Console.Error.WriteLine("IlCompare: " + e.Message);
            PrintUsage();
            return 2;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("IlCompare: error: " + e);
            return 2;
        }
    }

    private static int Compare(string[] args)
    {
        var options = new CompareOptions();
        var positional = new List<string>();
        var assemblies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? reportPath = null;
        bool dump = false;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            string Next() => i + 1 < args.Length ? args[++i] : throw new UsageException($"{a} needs a value");
            switch (a)
            {
                case "--assembly":
                    foreach (var name in Next().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        assemblies.Add(name);
                    break;
                case "--map":
                    options.Map.Add(MapFile.ParseEntry(Next(), "--map"));
                    break;
                case "--map-file":
                {
                    string path = Next();
                    if (!File.Exists(path))
                        throw new UsageException($"--map-file: not found: {path}");
                    options.Map.AddRange(MapFile.Parse(File.ReadAllLines(path), path));
                    break;
                }
                case "--keep-order":
                    foreach (var prefix in Next().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        options.KeepOrder.Add(prefix);
                    break;
                case "--resource-diff": options.ResourceDiff = true; break;
                case "--ignore-order": options.IgnoreOrder = true; break;
                case "--bodies-only": options.BodiesOnly = true; break;
                case "--pool": options.Pool = true; break;
                case "--dump": dump = true; break;
                case "--report": reportPath = Next(); break;
                default:
                    if (a.StartsWith("--", StringComparison.Ordinal))
                        throw new UsageException($"unknown option {a}");
                    positional.Add(a);
                    break;
            }
        }
        if (dump)
        {
            // --dump <dirOrDll>: print what would be compared (the --map prefixes apply to this input).
            if (positional.Count != 1)
                throw new UsageException("--dump expects exactly one input");
            if (!File.Exists(positional[0]) && !Directory.Exists(positional[0]))
                throw new UsageException($"not found: {positional[0]}");
            var images = Read(positional[0], assemblies);
            if (reportPath != null)
            {
                using var writer = new StreamWriter(reportPath);
                Comparison.Dump(images, options, writer);
            }
            else
                Comparison.Dump(images, options, Console.Out);
            return 0;
        }
        if (positional.Count != 2)
            throw new UsageException("expected exactly two inputs: <baseDirOrDll> <newDirOrDll>");

        var (baseImages, newImages) = Load(positional[0], positional[1], assemblies);
        var result = Comparison.Run(baseImages, newImages, options);
        string markdown = Report.Markdown(result, positional[0], positional[1], options);
        if (reportPath != null)
        {
            string? dir = Path.GetDirectoryName(Path.GetFullPath(reportPath));
            if (dir != null) Directory.CreateDirectory(dir);
            File.WriteAllText(reportPath, markdown);
            Console.WriteLine(Report.Summary(result));
            Console.WriteLine("report: " + reportPath);
        }
        else
        {
            Console.WriteLine(markdown);
            Console.WriteLine(Report.Summary(result));
        }
        return result.HasDifferences ? 1 : 0;
    }

    /// <summary>Reads both inputs. Two single files are paired with each other whatever their names.</summary>
    private static (List<AssemblyImage> Base, List<AssemblyImage> New) Load(string baseInput, string newInput, HashSet<string> filter)
    {
        bool baseIsFile = File.Exists(baseInput), newIsFile = File.Exists(newInput);
        if (!baseIsFile && !Directory.Exists(baseInput)) throw new UsageException($"not found: {baseInput}");
        if (!newIsFile && !Directory.Exists(newInput)) throw new UsageException($"not found: {newInput}");

        var baseImages = Read(baseInput, filter);
        var newImages = Read(newInput, filter);
        if (baseIsFile && newIsFile && baseImages.Count == 1 && newImages.Count == 1)
            baseImages[0] = baseImages[0] with { Name = newImages[0].Name };

        foreach (var name in filter)
            if (!baseImages.Any(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                && !newImages.Any(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                throw new UsageException($"--assembly {name}: not found in either input");
        if (baseImages.Count == 0 && newImages.Count == 0)
            throw new UsageException("no managed assemblies found in the inputs");
        return (baseImages, newImages);
    }

    /// <summary>Managed assemblies of one input (a folder: top level only; native files such as apphosts are skipped).</summary>
    private static List<AssemblyImage> Read(string input, HashSet<string> filter)
    {
        IEnumerable<string> files = File.Exists(input)
            ? new[] { input }
            : Directory.EnumerateFiles(input, "*.dll").Concat(Directory.EnumerateFiles(input, "*.exe")).OrderBy(f => f, StringComparer.OrdinalIgnoreCase);
        var list = new List<AssemblyImage>();
        foreach (var file in files)
        {
            byte[] bytes = File.ReadAllBytes(file);
            string? name = AssemblyName(bytes);
            if (name == null)
                continue; // native file (apphost, native library) or not an assembly
            if (filter.Count > 0 && !filter.Contains(name) && !filter.Contains(Path.GetFileNameWithoutExtension(file)))
                continue;
            if (list.Any(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                continue; // "X.dll" and "X.exe" side by side: the first one (the .dll) wins
            list.Add(new AssemblyImage(name, file, bytes));
        }
        return list;
    }

    /// <summary>The assembly's own (metadata) name, or null when the file is not a managed assembly.</summary>
    private static string? AssemblyName(byte[] bytes)
    {
        try
        {
            using var pe = new PEReader(new MemoryStream(bytes));
            if (!pe.HasMetadata)
                return null;
            var md = pe.GetMetadataReader();
            return md.IsAssembly ? md.GetString(md.GetAssemblyDefinition().Name) : null;
        }
        catch (BadImageFormatException)
        {
            return null;
        }
    }

    private static void PrintUsage()
    {
        Console.Error.WriteLine("usage: IlCompare <baseDirOrDll> <newDirOrDll> [--assembly Name ...] [--map OldPrefix=NewPrefix ...]");
        Console.Error.WriteLine("                 [--map-file path] [--ignore-order] [--keep-order TypePrefix ...] [--bodies-only] [--pool]");
        Console.Error.WriteLine("                 [--resource-diff] [--report out.md]");
        Console.Error.WriteLine("       IlCompare --dump <dirOrDll> [--assembly Name ...] [--map Old=New ...] [--map-file path] [--ignore-order] [--report out.txt]");
        Console.Error.WriteLine("       IlCompare --self-test [--keep-samples DIR]");
        Console.Error.WriteLine("exit code: 0 identical, 1 differences, 2 error. See tools/refactor/README.md.");
    }
}

internal sealed class UsageException(string message) : Exception(message);

/// <summary>
/// The "Old=New" map entries of --map and --map-file. A map file holds one entry per line; surrounding whitespace is
/// ignored, and blank lines and lines whose first non-blank character is '#' are skipped. Example:
/// <code>
/// # M1: the module folders
/// LandmarkEmulator.WorldServer.Game.Claims=LandmarkEmulator.WorldServer.Game.Sites.Claims
/// LandmarkEmulator.WorldServer.Game.Terrain.Cells=LandmarkEmulator.EnvServer.Terrain.Cells
/// </code>
/// </summary>
internal static class MapFile
{
    public static (string Old, string New) ParseEntry(string value, string where)
    {
        int eq = value.IndexOf('=');
        if (eq <= 0 || eq == value.Length - 1 || value[..eq].Trim().Length == 0 || value[(eq + 1)..].Trim().Length == 0)
            throw new UsageException($"{where}: expected Old=New, got '{value}'");
        return (value[..eq].Trim(), value[(eq + 1)..].Trim());
    }

    public static List<(string Old, string New)> Parse(IEnumerable<string> lines, string path)
    {
        var list = new List<(string, string)>();
        int number = 0;
        foreach (var raw in lines)
        {
            number++;
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;
            list.Add(ParseEntry(line, $"{path} line {number}"));
        }
        return list;
    }
}
