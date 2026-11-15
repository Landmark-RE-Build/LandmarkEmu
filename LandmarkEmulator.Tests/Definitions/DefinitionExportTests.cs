// DefinitionExportTests.cs: the repository's side of the public export rules for the static data (rewrite step S11;
// docs/definitions/README.md, "The public export").
namespace LandmarkEmulator.Tests.Definitions
{
    /// <summary>
    /// The public export ships the repository's tracked files, so <c>data/definitions</c> and <c>data/schemas</c> hold
    /// only what may be published: the definition files (JSON with a <c>kind</c> and a <c>$schema</c>), the manifest, the
    /// folder's README, a lane's pending kind list, the captured item blocks (<see cref="ItemBlockCacheFile.FileName"/>,
    /// the live server's own packet bytes) and one generated schema per kind. Never a client file, a client table or a
    /// client text dump (the text inside the files is <c>Architecture/DefinitionTextTests</c>'s).
    /// </summary>
    public class DefinitionExportTests
    {
        private const string DefinitionsFolder = "data/definitions";
        private const string SchemasFolder = "data/schemas";
        private const string PendingFolder = "pending";

        /// <summary>The file types the export refuses as client files (the game's own formats).</summary>
        internal static readonly string[] ClientFileTypes =
            [".exe", ".dll", ".pack", ".swf", ".adr", ".dme", ".dma", ".otd", ".cpa", ".cav", ".gfx", ".dat", ".txt"];

        private static IEnumerable<string> FilesUnder(string folder)
            => Directory.EnumerateFiles(Repo.PathOf(folder.Split('/')), "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(Repo.PathOf(folder.Split('/')), f).Replace('\\', '/'))
                .OrderBy(f => f, StringComparer.Ordinal);

        /// <summary>The kinds of the manifest and of the lanes' pending lists (a kind added before the manifest has it).</summary>
        private static HashSet<string> Kinds()
        {
            var kinds = DefinitionManifest.Read(File.ReadAllBytes(Repo.PathOf(DefinitionsFolder, DefinitionManifest.FileName))).Kinds.Keys.ToHashSet(StringComparer.Ordinal);
            string pending = Repo.PathOf(DefinitionsFolder, PendingFolder);
            if (Directory.Exists(pending))
                foreach (string list in Directory.EnumerateFiles(pending, "*.txt"))
                    foreach (string line in File.ReadAllLines(list))
                        if (line.Trim() is { Length: > 0 } kind && !kind.StartsWith('#'))
                            kinds.Add(kind);
            return kinds;
        }

        [Fact]
        public void TheDefinitionsFolder_HoldsOnlyFilesThePublicExportMayShip()
        {
            var problems = new List<string>();
            foreach (string rel in FilesUnder(DefinitionsFolder))
            {
                string where = $"{DefinitionsFolder}/{rel}";
                if (rel is "README.md" or DefinitionManifest.FileName or ItemBlockCacheFile.FileName)
                    continue;
                if (rel.StartsWith(PendingFolder + "/", StringComparison.Ordinal) && rel.EndsWith(".txt", StringComparison.Ordinal)
                    && !rel[(PendingFolder.Length + 1)..].Contains('/'))
                    continue;
                if (!rel.EndsWith(".json", StringComparison.Ordinal))
                {
                    problems.Add($"{where}: no definition file" + (IsClientFileType(rel) ? " (a client file type: never in the repository)" : ""));
                    continue;
                }
                JsonObject root = JsonNode.Parse(File.ReadAllText(Repo.PathOf(where.Split('/'))))?.AsObject();
                if (root?["kind"] is not JsonValue kind || !kind.TryGetValue(out string _) || root["$schema"] is null)
                    problems.Add($"{where}: a JSON file without a kind and a $schema is no definition file");
            }
            Assert.Empty(problems, string.Join("\n", problems));
        }

        [Fact]
        public void TheSchemasFolder_HoldsOneGeneratedSchemaPerKind()
        {
            HashSet<string> kinds = Kinds();
            var problems = new List<string>();
            var schemas = new HashSet<string>(StringComparer.Ordinal);
            foreach (string rel in FilesUnder(SchemasFolder))
            {
                if (!rel.EndsWith(".schema.json", StringComparison.Ordinal) || rel.Contains('/'))
                {
                    problems.Add($"{SchemasFolder}/{rel}: no kind schema (<kind>.schema.json)");
                    continue;
                }
                string kind = rel[..^".schema.json".Length];
                schemas.Add(kind);
                if (!kinds.Contains(kind))
                    problems.Add($"{SchemasFolder}/{rel}: no kind {kind} in the manifest or a pending list");
            }
            foreach (string kind in kinds.Where(k => !schemas.Contains(k)).OrderBy(k => k, StringComparer.Ordinal))
                problems.Add($"{SchemasFolder}/{kind}.schema.json is missing (run the parser's defs schema)");
            Assert.Empty(problems, string.Join("\n", problems));
        }

        [Fact]
        public void TheClientFileTypes_AreRefused()
        {
            Assert.True(IsClientFileType("items/Wield_Bow_A.adr"));
            Assert.True(IsClientFileType("Resources/PropDefs.TXT"));
            Assert.False(IsClientFileType(ItemBlockCacheFile.FileName));
            Assert.False(IsClientFileType("items/captured.json"));
        }

        private static bool IsClientFileType(string path)
            => ClientFileTypes.Contains(Path.GetExtension(path).ToLowerInvariant());
    }
}
