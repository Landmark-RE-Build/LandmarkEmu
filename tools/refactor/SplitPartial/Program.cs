// SplitPartial: moves members of one C# class into new partial files <Dir>/<Class>.<Part>.cs, driven by a JSON map,
// without changing what the class compiles to (no initialised fields, static constructors or instance constructors
// move, so .cctor / .ctor initialisation order stays the same).
//
// Run (from the repository root; set TEMP/TMP to a disk with room if C: is full):
//
//   dotnet run --project tools/refactor/SplitPartial -- <map.json> [--dry-run]
//   dotnet run --project tools/refactor/SplitPartial -- --self-test
//
//   <map.json>   the split map (format: SplitMap.cs and tools/refactor/README.md, "## SplitPartial")
//   --dry-run    print the plan (member → part, line counts), refusals and warnings; write nothing
//   --self-test  run the built-in samples (block and file-scoped namespaces, CRLF/LF, BOM, overloads, nested types,
//                section selectors, every refusal) and check the results re-parse, compile and keep every member
//
// Exit codes: 0 done / plan ok / self-test passed, 1 refused (nothing written) / self-test failed,
//             2 usage error or unreadable map / source.

namespace SplitPartial;

internal static class Program
{
    private const string Usage = "usage: SplitPartial <map.json> [--dry-run] | SplitPartial --self-test";

    private static int Main(string[] args)
    {
        bool dryRun = false, selfTest = false;
        var positional = new List<string>();
        foreach (string a in args)
        {
            switch (a)
            {
                case "--dry-run": dryRun = true; break;
                case "--self-test": selfTest = true; break;
                case "-h" or "--help" or "/?":
                    Console.WriteLine(Usage);
                    return 0;
                default:
                    if (a.StartsWith("--", StringComparison.Ordinal))
                    {
                        Console.Error.WriteLine($"unknown option {a}");
                        Console.Error.WriteLine(Usage);
                        return 2;
                    }
                    positional.Add(a);
                    break;
            }
        }

        if (selfTest)
        {
            if (positional.Count > 0)
            {
                Console.Error.WriteLine(Usage);
                return 2;
            }
            return SelfTest.Run(Console.Out);
        }
        if (positional.Count != 1)
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }
        return Runner.Run(positional[0], dryRun, Console.Out, Console.Error);
    }
}
