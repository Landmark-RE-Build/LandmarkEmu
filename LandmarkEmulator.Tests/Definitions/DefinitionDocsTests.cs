// DefinitionDocsTests.cs: every definition kind has its page in docs/definitions (rewrite step S11;
// docs/definitions/README.md).
namespace LandmarkEmulator.Tests.Definitions
{
    /// <summary>
    /// <c>docs/definitions/&lt;kind&gt;.md</c> and the index of <c>docs/definitions/README.md</c> are written by
    /// <c>tools/definitions_docs.py</c> from the manifest, the files' <c>meta</c>, the schemas and the C# kinds' doc
    /// comments. This test checks only that the pages exist and match the manifest's kinds (a kind added or removed
    /// without running the tool fails here); <c>python tools/definitions_docs.py --check</c> compares every page's text.
    /// </summary>
    public class DefinitionDocsTests
    {
        private const string DocsFolder = "docs/definitions";
        private const string Begin = "<!-- kinds:begin";
        private const string End = "<!-- kinds:end -->";

        private static SortedDictionary<string, DefinitionManifest.KindEntry> ManifestKinds()
            => DefinitionManifest.Read(File.ReadAllBytes(Repo.PathOf("data", "definitions", DefinitionManifest.FileName))).Kinds;

        [Fact]
        public void EveryKind_HasItsPage_AndEveryPage_ItsKind()
        {
            var kinds = ManifestKinds();
            string folder = Repo.PathOf(DocsFolder.Split('/'));
            var pages = Directory.EnumerateFiles(folder, "*.md").Select(Path.GetFileNameWithoutExtension)
                .Where(n => n != "README").ToHashSet(StringComparer.Ordinal);
            var problems = new List<string>();
            foreach (string kind in kinds.Keys.Where(k => !pages.Contains(k)))
                problems.Add($"{DocsFolder}/{kind}.md is missing: run python tools/definitions_docs.py");
            foreach (string page in pages.Where(p => !kinds.ContainsKey(p)).OrderBy(p => p, StringComparer.Ordinal))
                problems.Add($"{DocsFolder}/{page}.md: no kind {page} in the manifest (run python tools/definitions_docs.py)");
            foreach ((string kind, DefinitionManifest.KindEntry entry) in kinds.Where(k => pages.Contains(k.Key)))
            {
                string page = File.ReadAllText(Path.Combine(folder, kind + ".md")).Replace("\r\n", "\n");
                if (!page.StartsWith($"# Definition kind `{kind}`\n", StringComparison.Ordinal))
                    problems.Add($"{DocsFolder}/{kind}.md: not the generated page of {kind}");
                foreach (string file in entry.Files.Where(f => !page.Contains($"### [`{f}`]", StringComparison.Ordinal)))
                    problems.Add($"{DocsFolder}/{kind}.md: no section for {file} (run python tools/definitions_docs.py)");
            }
            Assert.Empty(problems, string.Join("\n", problems));
        }

        [Fact]
        public void TheIndex_HasOneRowPerKind_InOrder()
        {
            string readme = Repo.Read("docs", "definitions", "README.md").Replace("\r\n", "\n");
            int begin = readme.IndexOf(Begin, StringComparison.Ordinal);
            int end = readme.IndexOf(End, StringComparison.Ordinal);
            Assert.True(begin >= 0 && end > begin, $"{DocsFolder}/README.md: the generated index markers are missing");
            List<string> rows = readme[begin..end].Split('\n')
                .Select(l => Regex.Match(l, @"^\| \[`([^`]+)`\]\(\1\.md\) \|"))
                .Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
            Assert.Equal(string.Join(", ", ManifestKinds().Keys), string.Join(", ", rows),
                "the index rows are the manifest's kinds in order (run python tools/definitions_docs.py)");
        }
    }
}
