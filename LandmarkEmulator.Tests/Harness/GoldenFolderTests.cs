// GoldenFolderTests.cs: the packet goldens' family folders describe themselves (Golden/Packets/README.md; Phase 4
// core-unblock): each folder holds a README that its lane writes with its files, so no lane edits the shared index.
namespace LandmarkEmulator.Tests.Harness
{
    public sealed class GoldenFolderTests
    {
        /// <summary>
        /// Every family folder under <c>Golden/Packets/</c> has its <c>README.md</c>, or, in a folder several lanes share,
        /// one <c>README.&lt;lane&gt;.md</c> per lane whose <c>&lt;lane&gt;-*</c> files are there; each README names the
        /// test that records its files.
        /// </summary>
        [Fact]
        public void EveryPacketGoldenFolder_HasItsReadme()
        {
            string root = Path.Combine(Golden.Folder, "Packets");
            var missing = new List<string>();
            int folders = 0;
            foreach (string folder in Directory.EnumerateDirectories(root).OrderBy(p => p, StringComparer.Ordinal))
            {
                folders++;
                string name = Path.GetFileName(folder);
                List<string> readmes = Directory.EnumerateFiles(folder, "README*.md").Select(Path.GetFileName).ToList();
                if (readmes.Count == 0)
                    missing.Add($"{name}/: no README.md");
                // The lane slices of a shared folder: a <lane>-* golden needs README.<lane>.md (or the folder's README.md).
                IEnumerable<string> slices = Directory.EnumerateFiles(folder).Select(Path.GetFileName)
                    .Select(f => f.Split('-')[0]).Where(Architecture.Lanes.Order.Contains).Distinct();
                foreach (string lane in slices)
                    if (!readmes.Contains($"README.{lane}.md") && !readmes.Contains("README.md"))
                        missing.Add($"{name}/: no README.{lane}.md for its {lane}-* files");
                foreach (string readme in readmes)
                    if (!File.ReadAllText(Path.Combine(folder, readme)).Contains("GoldenTests", StringComparison.Ordinal))
                        missing.Add($"{name}/{readme}: names no golden test");
            }
            Assert.True(folders >= 20, $"{folders} family folders");
            Assert.Empty(missing);
        }

        /// <summary>
        /// The index of <c>Golden/Packets/</c> (Phase 4 core step 2): one part per lane, <c>Golden/Packets/README.&lt;lane&gt;.md</c>,
        /// so a lane indexes its new folders without editing a core file. Every folder README has exactly one row, in the
        /// part of the lane that owns that README (a family folder's <c>README.md</c>: its lane in tools/refactor/lanes.tsv;
        /// a shared folder's <c>README.&lt;lane&gt;.md</c>: that lane), and every row links a README that exists. Row:
        /// <c>| [`Family/`](Family/README.md) | what it holds |</c>.
        /// </summary>
        [Fact]
        public void ThePacketIndex_ListsEveryFolderReadmeInItsLanesPart()
        {
            string root = Path.Combine(Golden.Folder, "Packets");
            var expected = new List<(string Lane, string Link)>();
            foreach (string folder in Directory.EnumerateDirectories(root).OrderBy(p => p, StringComparer.Ordinal))
                foreach (string readme in Directory.EnumerateFiles(folder, "README*.md").Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal))
                {
                    string link = $"{Path.GetFileName(folder)}/{readme}";
                    string lane = readme == "README.md" ? Architecture.Lanes.Of($"LandmarkEmulator.Tests/Golden/Packets/{link}")
                        : readme["README.".Length..^".md".Length];
                    expected.Add((lane, link));
                }
            var row = new System.Text.RegularExpressions.Regex(@"^\| \[`(?<folder>[A-Za-z0-9]+)/`\]\((?<link>[A-Za-z0-9]+/README(\.[A-Za-z0-9]+)?\.md)\) \| .+ \|$");
            var listed = new List<(string Lane, string Link)>();
            var problems = new List<string>();
            foreach (string part in Directory.EnumerateFiles(root, "README.*.md").OrderBy(p => p, StringComparer.Ordinal))
            {
                string lane = Path.GetFileName(part)["README.".Length..^".md".Length];
                if (!Architecture.Lanes.Order.Contains(lane))
                    problems.Add($"{Path.GetFileName(part)}: {lane} is no lane");
                foreach (string line in File.ReadAllLines(part).Where(l => l.StartsWith("| [", StringComparison.Ordinal)))
                {
                    System.Text.RegularExpressions.Match m = row.Match(line);
                    if (!m.Success || !m.Groups["link"].Value.StartsWith(m.Groups["folder"].Value + "/", StringComparison.Ordinal))
                        problems.Add($"{Path.GetFileName(part)}: not an index row: {line}");
                    else
                        listed.Add((lane, m.Groups["link"].Value));
                }
            }
            foreach ((string lane, string link) in expected.Except(listed))
                problems.Add($"README.{lane}.md: no row for {link}");
            foreach ((string lane, string link) in listed.Except(expected))
                problems.Add($"README.{lane}.md: {link} is no README of {lane} (it does not exist, or another lane owns it)");
            foreach (var twice in listed.GroupBy(l => l).Where(g => g.Count() > 1))
                problems.Add($"README.{twice.Key.Lane}.md: {twice.Key.Link} listed twice");
            Assert.True(expected.Count >= 40, $"{expected.Count} folder READMEs");
            Assert.Empty(problems);
        }
    }
}
