// Parser.Catalog.cs: the `catalog` verb (docs/refactor-plan.md "Packet models"): writes docs/packets from the zone
// message registry and the models' XML docs (ZoneCatalog.cs), or with --check says whether the committed pages are what
// the generator writes. Tests/Packets/PacketCatalogTests runs the same check on every test run.

namespace LandmarkEmulator.Parser
{
    public partial class Parser
    {
        private const string CatalogUsage = "  catalog      [--src <repo-root>] [--out <dir>] [--check]";

        /// <summary>
        /// <c>catalog [--src &lt;repo-root&gt;] [--out &lt;dir&gt;] [--check]</c>: the packet catalog of the protocol's models,
        /// their docs read from <c>--src</c> (default: the working directory, the repository root), written into
        /// <c>--out</c> (default <c>&lt;src&gt;/docs/packets</c>; stale generated pages there are deleted, other files kept).
        /// With <c>--check</c> nothing is written: the differences are listed. Exit code: 0 written / up to date, 1 the
        /// check found a difference, 2 usage error.
        /// </summary>
        public static int RunCatalog(string[] args)
        {
            string src = Directory.GetCurrentDirectory(), outDir = null;
            bool check = false;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--src" when i + 1 < args.Length:
                        src = args[++i];
                        break;
                    case "--out" when i + 1 < args.Length:
                        outDir = args[++i];
                        break;
                    case "--check":
                        check = true;
                        break;
                    default:
                        if (!IsHelp(args[i]))
                            Console.Error.WriteLine($"catalog: unknown argument '{args[i]}'");
                        Console.WriteLine("Usage:" + Environment.NewLine + CatalogUsage);
                        return IsHelp(args[i]) ? 0 : 2;
                }
            }
            if (!Directory.Exists(Path.Combine(src, ZoneCatalog.ProtocolProject)))
            {
                Console.Error.WriteLine($"catalog: {ZoneCatalog.ProtocolProject} not found in {Path.GetFullPath(src)} (give the repository root with --src)");
                return 2;
            }
            outDir = Path.GetFullPath(outDir ?? Path.Combine(src, ZoneCatalog.DefaultFolder));

            List<CatalogFile> files = ZoneCatalog.Generate(src);
            if (check)
            {
                List<string> problems = ZoneCatalog.Differences(files, outDir);
                foreach (string problem in problems)
                    Console.WriteLine("  " + problem);
                Console.WriteLine(problems.Count == 0
                    ? $"catalog: {outDir} is up to date ({files.Count} files)."
                    : $"catalog: {problems.Count} file(s) out of date in {outDir}; run `dotnet run --project LandmarkEmulator.Parser -- catalog`.");
                return problems.Count == 0 ? 0 : 1;
            }
            (int written, int deleted) = ZoneCatalog.Write(files, outDir);
            Console.WriteLine($"catalog: {written} files written into {outDir}" + (deleted > 0 ? $", {deleted} stale page(s) deleted." : "."));
            return 0;
        }
    }
}
