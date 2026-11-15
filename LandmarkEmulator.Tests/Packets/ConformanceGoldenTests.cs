// ConformanceGoldenTests.cs: the parser's `conformance` verb over the captured dumps (rewrite step W3.7;
// docs/refactor-plan.md "Packet models"), its report pinned as a golden: what passes today stays as it is, and a new
// mismatch fails. The mismatches it lists are leads; Part 1 of the rework does not fix them.

using ConformanceOutcome = LandmarkEmulator.Parser.ConformanceOutcome;
using ConformanceResult = LandmarkEmulator.Parser.ConformanceResult;
using ParseCliOptions = LandmarkEmulator.Parser.ParseCliOptions;
using ParserProgram = LandmarkEmulator.Parser.Parser;
using ZoneConformance = LandmarkEmulator.Parser.ZoneConformance;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Parser conformance LandmarkEmulator.Tests/Data/PacketDumps --out &lt;scratch&gt;</c>: every dump (a whole server
    /// packet) decoded by the registry's models, written again by its model and compared with the capture
    /// (<see cref="ZoneConformance"/>). The report (<c>conformance.txt</c>) is <c>Golden/Conformance/PacketDumps.txt</c>:
    /// per direction, opcode, model and outcome a packet count, then each dump that is not written back exactly with
    /// its first difference or error. A model that starts or stops reproducing a dump changes the golden; re-record it
    /// only in a commit that says which line changed and why (a layout fix traced in the client, or a new model).
    /// </summary>
    public sealed class ConformanceGoldenTests
    {
        private const string Description = "The parser's conformance report of LandmarkEmulator.Tests/Data/PacketDumps: every "
            + "dump decoded, written again by its model and compared (ConformanceGoldenTests).";

        [Fact]
        public void ThePacketDumps_ConformAsTheGolden()
        {
            string root = Path.Combine(Path.GetTempPath(), "lmemu-conformance-" + Guid.NewGuid().ToString("N"));
            try
            {
                int exit = ParserProgram.Verb("conformance").Run(new ParseCliOptions
                {
                    Mode = "conformance", InputPath = PacketDumps.Folder, OutDir = root, QuietProgress = true,
                });
                string report = File.ReadAllText(Path.Combine(root, ParserProgram.ConformanceReportFile));
                Golden.MatchText("Conformance/PacketDumps", report, Description);

                // The exit code says whether a model failed to write back what it read.
                List<ConformanceResult> results = ZoneConformance.CheckDumps(PacketDumps.Folder);
                bool failed = results.Any(r => r.Outcome is ConformanceOutcome.Mismatch or ConformanceOutcome.ReadFailed or ConformanceOutcome.WriteFailed);
                Assert.Equal(failed ? 1 : 0, exit);
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
            }
        }

        /// <summary>Not an empty proof: every dump is checked, as a server packet, and the report lists each one that
        /// does not conform by its file name.</summary>
        [Fact]
        public void EveryDump_IsChecked()
        {
            List<ConformanceResult> results = ZoneConformance.CheckDumps(PacketDumps.Folder);
            string[] files = Directory.GetFiles(PacketDumps.Folder).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.True(files.Length >= 8, $"{files.Length} dumps");
            Assert.Equal(files, results.Select(r => r.Source).ToArray());
            Assert.All(results, r => Assert.False(r.FromClient, r.Source));
            string report = ZoneConformance.Report(results);
            foreach (ConformanceResult r in results.Where(r => r.Outcome != ConformanceOutcome.Match))
                Assert.Contains($" | {r.Source} | ", report);
        }
    }
}
