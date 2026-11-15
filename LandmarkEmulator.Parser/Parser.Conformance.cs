// Parser.Conformance.cs: the `conformance` verb (rewrite step W3.7; docs/refactor-plan.md "Packet models"): every zone
// packet of the dumps or captures given is decoded by its model and written again, and what does not come back byte
// for byte is listed (ZoneConformance.cs). The list is for leads: the verb changes nothing.

namespace LandmarkEmulator.Parser
{
    public partial class Parser
    {
        private const string ConformanceUsage = "  conformance  <file-or-dir>  [--out <dir>] [--quiet]";

        /// <summary>How many packets of each summary line the verb's report lists (the rest are counted).</summary>
        public const int ConformanceListedPerGroup = 20;

        /// <summary>The report's file name in <c>--out</c>.</summary>
        public const string ConformanceReportFile = "conformance.txt";

        /// <summary>
        /// <c>conformance &lt;file-or-dir&gt; [--out &lt;dir&gt;] [--quiet]</c>: the dumps (whole zone packets, see
        /// <see cref="ZoneConformance.DumpFiles"/>) and the captures (<c>.pcap</c> / <c>.pcapng</c>, decrypted by the
        /// session parser, both directions) at the path. With <c>--out</c> the report goes to
        /// <c>&lt;out&gt;/conformance.txt</c> and each capture's parse output to <c>&lt;out&gt;/&lt;capture&gt;</c>; without it
        /// the report is printed and a capture's parse output goes to <c>_parsed/&lt;capture&gt;_conformance</c> next to
        /// it. Exit code: 0 when every packet a model read was written back exactly, 1 when one was not (or there was
        /// nothing to read).
        /// </summary>
        private static int RunConformance(ParseCliOptions options)
        {
            string input = Path.GetFullPath(options.InputPath);
            List<string> captures = ResolveCaptureFiles(input);
            List<string> dumps = ZoneConformance.DumpFiles(input);
            if (captures.Count == 0 && dumps.Count == 0)
            {
                Console.Error.WriteLine($"No packet dumps or .pcap/.pcapng found at: {options.InputPath}");
                return 1;
            }

            var results = new List<ConformanceResult>();
            foreach (string dump in dumps)
                results.Add(ZoneConformance.Check(Path.GetFileName(dump), File.ReadAllBytes(dump), ZoneConformance.IsClientDump(Path.GetFileName(dump))));
            foreach (string capture in captures)
            {
                string stem = Path.GetFileNameWithoutExtension(capture);
                if (stem.EndsWith(".pcap", StringComparison.OrdinalIgnoreCase))
                    stem = Path.GetFileNameWithoutExtension(stem);
                string outDir = options.OutDir != null
                    ? Path.Combine(options.OutDir, SanitizeDirName(stem))
                    : Path.Combine(Path.GetDirectoryName(capture)!, "_parsed", SanitizeDirName(stem) + "_conformance");
                var parser = new CaptureSessionParser(capture, outDir, new SessionParseOptions
                {
                    QuietProgress = options.QuietProgress,
                    SummaryOnly = true,
                    DumpAllEc = false,
                    DumpLargeMinBytes = null,
                    DumpAnchors = false,
                    Conformance = results,
                });
                if (!parser.Parse(CancellationToken.None).GotEncryptionKey)
                    Console.WriteLine($"[conformance] WARN {Path.GetFileName(capture)}: no CharacterLoginReply key — zone decrypt likely empty");
            }

            string report = ZoneConformance.Report(results, ConformanceListedPerGroup);
            if (options.OutDir != null)
            {
                Directory.CreateDirectory(options.OutDir);
                string path = Path.Combine(options.OutDir, ConformanceReportFile);
                File.WriteAllText(path, report);
                Console.WriteLine($"[conformance] Report: {path}");
            }
            else
                Console.Write(report);

            int failed = results.Count(r => r.Outcome is ConformanceOutcome.Mismatch or ConformanceOutcome.ReadFailed or ConformanceOutcome.WriteFailed);
            Console.WriteLine($"[conformance] {results.Count} zone packets: {results.Count(r => r.Outcome == ConformanceOutcome.Match)} written back exactly, "
                + $"{failed} not (mismatch, read or write failed), {results.Count(r => r.Outcome is ConformanceOutcome.NoModel or ConformanceOutcome.UnknownOpcode)} without a model");
            return failed == 0 ? 0 : 1;
        }
    }
}
