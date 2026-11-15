// Parser.Definitions.cs: the `defs` verb (rewrite step S3; docs/refactor-plan.md, "Static data"): the definition files
// of data/definitions and the replayed packet dumps they come from. export: dumps -> JSON; build: JSON -> the dumps'
// bytes; verify: the files against the manifest, the codecs, the dumps and the schemas; schema: data/schemas.
// The work is LandmarkEmulator.Definitions' (CapturedDumps, DefinitionSchemas); this file parses the command line,
// reads and writes the files and prints what it did.

using LandmarkEmulator.Definitions;

namespace LandmarkEmulator.Parser
{
    public partial class Parser
    {
        /// <summary>The definitions folder when no <c>--in</c> / <c>--out</c> names one (relative to the working directory: the repository root).</summary>
        public const string DefaultDefinitionsFolder = "data/definitions";

        /// <summary>The schema folder when no <c>--schemas</c> / <c>--out</c> names one.</summary>
        public const string DefaultSchemasFolder = "data/schemas";

        /// <summary>The dump folder when no <c>--dumps</c> names one: the replayed captures, kept with the tests since step S5
        /// (the servers send their definitions from data/definitions).</summary>
        public const string DefaultDumpsFolder = "LandmarkEmulator.Tests/Data/PacketDumps";

        private const string DefsUsage =
              "  defs         export [--dumps <packet-dumps-dir>] [--out <definitions-dir>]\n"
            + "               build  [--in <definitions-dir>] --out <dir>\n"
            + "               verify [--in <definitions-dir>] [--dumps <packet-dumps-dir>] [--schemas <schemas-dir>]\n"
            + "                      [--write-manifest [--baseline <yyyy-mm-dd.n>]]\n"
            + "               schema [--out <schemas-dir>]";

        /// <summary>
        /// <c>defs &lt;export|build|verify|schema&gt; [options]</c>. Returns the exit code: 0 done (verify: no problem
        /// found), 1 failed (verify: problems listed), 2 usage error.
        /// </summary>
        public static int RunDefs(string[] args)
        {
            if (args.Length < 2 || IsHelp(args[1]))
            {
                Console.WriteLine("Usage:" + Environment.NewLine + DefsUsage.ReplaceLineEndings());
                return args.Length < 2 ? 2 : 0;
            }
            Dictionary<string, string> options;
            try
            {
                options = DefsOptions(args, 2, args[1]);
            }
            catch (ArgumentException e)
            {
                Console.Error.WriteLine(e.Message);
                return 2;
            }
            try
            {
                return args[1] switch
                {
                    "export" => DefsExport(options.GetValueOrDefault("--dumps", DefaultDumpsFolder), options.GetValueOrDefault("--out", DefaultDefinitionsFolder)),
                    "build" => options.TryGetValue("--out", out string outDir)
                        ? DefsBuild(options.GetValueOrDefault("--in", DefaultDefinitionsFolder), outDir)
                        : Usage("defs build needs --out <dir>"),
                    "verify" => DefsVerify(options.GetValueOrDefault("--in", DefaultDefinitionsFolder), options.GetValueOrDefault("--dumps"),
                        options.GetValueOrDefault("--schemas"), options.ContainsKey("--write-manifest"), options.GetValueOrDefault("--baseline")),
                    "schema" => DefsSchema(options.GetValueOrDefault("--out", DefaultSchemasFolder)),
                    _ => Usage($"Unknown defs command '{args[1]}' (export, build, verify, schema)."),
                };
            }
            catch (DefinitionException e)
            {
                Console.Error.WriteLine("defs " + args[1] + ": " + e.Message);
                return 1;
            }
        }

        private static int Usage(string message)
        {
            Console.Error.WriteLine(message);
            Console.Error.WriteLine("Usage:" + Environment.NewLine + DefsUsage.ReplaceLineEndings());
            return 2;
        }

        /// <summary>The options of one defs command: <c>--name value</c> pairs and the <c>--write-manifest</c> switch.</summary>
        private static Dictionary<string, string> DefsOptions(string[] args, int start, string command)
        {
            string[] valued = command switch
            {
                "export" => new[] { "--dumps", "--out" },
                "build" => new[] { "--in", "--out" },
                "verify" => new[] { "--in", "--dumps", "--schemas", "--baseline" },
                "schema" => new[] { "--out" },
                _ => Array.Empty<string>(),
            };
            var options = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = start; i < args.Length; i++)
            {
                string arg = args[i];
                if (command == "verify" && arg == "--write-manifest")
                    options[arg] = "";
                else if (valued.Contains(arg))
                    options[arg] = i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{arg} requires a value");
                else
                    throw new ArgumentException($"defs {command}: unknown argument '{arg}'");
            }
            if (options.ContainsKey("--baseline") && !options.ContainsKey("--write-manifest"))
                throw new ArgumentException("defs verify: --baseline goes with --write-manifest");
            return options;
        }

        /// <summary>Writes the files of <see cref="CapturedDumps.Export"/> under <paramref name="outDir"/> (other files there are kept).</summary>
        private static int DefsExport(string dumpsDir, string outDir)
        {
            List<CapturedDumps.OutputFile> files = CapturedDumps.Export(dumpsDir);
            foreach (CapturedDumps.OutputFile file in files)
            {
                string path = Path.Combine(outDir, file.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, file.Bytes);
                Console.WriteLine($"  {file.Path,-45} {file.Bytes.Length,10:N0} bytes");
            }
            Console.WriteLine($"defs export: {files.Count} files from {dumpsDir} into {outDir}."
                + " Run `defs verify --write-manifest` when the content changed.");
            return 0;
        }

        /// <summary>Writes the dumps' bytes made from the definitions in <paramref name="inDir"/> into <paramref name="outDir"/>.</summary>
        private static int DefsBuild(string inDir, string outDir)
        {
            List<CapturedDumps.OutputFile> files = CapturedDumps.Build(new FileDefinitionSource(inDir));
            Directory.CreateDirectory(outDir);
            foreach (CapturedDumps.OutputFile file in files)
            {
                File.WriteAllBytes(Path.Combine(outDir, file.Path), file.Bytes);
                Console.WriteLine($"  {file.Path,-45} {file.Bytes.Length,10:N0} bytes");
            }
            Console.WriteLine($"defs build: {files.Count} files from {inDir} into {outDir}.");
            return 0;
        }

        /// <summary>Writes every kind's schema into <paramref name="outDir"/>.</summary>
        private static int DefsSchema(string outDir)
        {
            Directory.CreateDirectory(outDir);
            List<(string FileName, byte[] Bytes)> schemas = DefinitionSchemas.All();
            foreach ((string name, byte[] bytes) in schemas)
                File.WriteAllBytes(Path.Combine(outDir, name), bytes);
            Console.WriteLine($"defs schema: {schemas.Count} schemas into {outDir}.");
            return 0;
        }

        /// <summary>
        /// Checks a definitions folder (<see cref="DefinitionChecks.Verify"/>); with <paramref name="writeManifest"/> it
        /// first writes the manifest from the files.
        /// </summary>
        private static int DefsVerify(string inDir, string dumpsDir, string schemasDir, bool writeManifest, string baseline)
        {
            var source = new FileDefinitionSource(inDir);
            if (writeManifest)
            {
                DefinitionManifest manifest = DefinitionChecks.NextManifest(source, baseline, DateTime.UtcNow);
                File.WriteAllBytes(Path.Combine(source.Root, DefinitionManifest.FileName), manifest.Write());
                Console.WriteLine($"defs verify: wrote {DefinitionManifest.FileName} (baseline {manifest.BaselineVersion}, {manifest.Kinds.Count} kinds).");
            }
            List<string> problems = DefinitionChecks.Verify(source, dumpsDir, schemasDir);
            foreach (string problem in problems)
                Console.WriteLine("  " + problem);
            Console.WriteLine(problems.Count == 0
                ? $"defs verify: {inDir} is consistent" + (dumpsDir != null ? $" with the dumps in {dumpsDir}" : "")
                    + (schemasDir != null ? $" and the schemas in {schemasDir}" : "") + "."
                : $"defs verify: {problems.Count} problem(s).");
            return problems.Count == 0 ? 0 : 1;
        }
    }
}
