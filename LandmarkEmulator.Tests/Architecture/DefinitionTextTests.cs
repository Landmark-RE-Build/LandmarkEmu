// DefinitionTextTests.cs: the no-client-text lint of the definition files (rewrite step S11; docs/refactor-plan.md,
// "Static data" and "The ratchets"; docs/definitions/README.md, "No client text").
namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// The definitions under <c>data/definitions</c> are shipped in the repository and in the public export, so they hold
    /// text ids (<c>nameId</c>, <c>descriptionId</c>), not text: no entry or envelope property named <c>name</c> or
    /// <c>description</c>, or ending in <c>Name</c> / <c>Description</c> (<c>itemName</c>, <c>internalName</c>), with a
    /// non-empty string value, except the ones on <see cref="AllowListFile"/> with exactly the count they have there (one
    /// block per lane, decision B13; the list may only shrink). A text id (a number) and an empty string are no text;
    /// <c>meta</c> (the file's own provenance and notes, written by the project) is not read.
    /// <para>
    /// The item and goal files are stricter still: <c>Definitions/CapturedDefinitionsTests.NoItemOrGoalFile_HasANameOrDescriptionKey</c>
    /// refuses a <c>name</c> or <c>description</c> key there at any depth, string or not.
    /// </para>
    /// </summary>
    public class DefinitionTextTests
    {
        /// <summary>The text keys that may stay, by lane, with their counts and reasons.</summary>
        public const string AllowListFile = "LandmarkEmulator.Tests/Architecture/definition-text-allowlist.txt";

        /// <summary>
        /// Why a text key may stay:
        /// <c>client-text</c> a copy of the client's own text that the server compares with or logs (the text id is in the
        /// item record; Part 2 can switch these to the text id);
        /// <c>capture</c> the live server's own text in a captured packet the server replays;
        /// <c>server</c> text the server itself writes, shows or sends (a label, a name over a head, an admin menu entry);
        /// <c>key</c> the entry's key, naming a client table row or model name.
        /// </summary>
        public static readonly string[] Reasons = ["client-text", "capture", "server", "key"];

        private static readonly Regex TextKey = new(@"^(?:name|description|[a-z][A-Za-z0-9]*(?:Name|Description))$");

        /// <summary>The definitions root, repository-relative.</summary>
        private const string Root = "data/definitions";

        /// <summary>The text keys of one definition file's JSON: key → how many non-empty string values it has.</summary>
        internal static SortedDictionary<string, int> TextKeysOf(string json)
        {
            var found = new SortedDictionary<string, int>(StringComparer.Ordinal);
            JsonObject root = JsonNode.Parse(json)!.AsObject();
            Walk(root["entries"]);
            Walk(root["envelope"]);
            return found;

            void Walk(JsonNode node)
            {
                if (node is JsonObject obj)
                    foreach ((string key, JsonNode value) in obj)
                    {
                        if (TextKey.IsMatch(key) && value is JsonValue v && v.TryGetValue(out string text) && text.Length > 0)
                            found[key] = found.GetValueOrDefault(key) + 1;
                        Walk(value);
                    }
                else if (node is JsonArray array)
                    foreach (JsonNode item in array)
                        Walk(item);
            }
        }

        /// <summary>Every (file, key) with text in the definitions: "path key" → count.</summary>
        private static SortedDictionary<string, int> Found()
        {
            var found = new SortedDictionary<string, int>(StringComparer.Ordinal);
            string root = Repo.PathOf(Root.Split('/'));
            foreach (string file in Directory.EnumerateFiles(root, "*.json", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file) == DefinitionManifest.FileName)
                    continue;
                string path = Repo.RelativePath(file);
                foreach ((string key, int count) in TextKeysOf(File.ReadAllText(file)))
                    found[$"{path} {key}"] = count;
            }
            return found;
        }

        /// <summary>One allow-list line.</summary>
        internal sealed record Allowed(string Lane, string Path, string Key, int Count, string Reason, string Text, int Line);

        /// <summary>The allow-list's lines in file order: <c>&lt;lane&gt; &lt;path&gt; &lt;key&gt; &lt;count&gt; &lt;reason&gt;: &lt;text&gt;</c>.</summary>
        internal static List<Allowed> AllowList()
        {
            var entries = new List<Allowed>();
            string[] lines = File.ReadAllLines(Repo.PathOf(AllowListFile.Split('/')));
            var shape = new Regex(@"^(\S+) (\S+) (\S+) (\d+) ([a-z-]+): (.+)$");
            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n].Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                Match m = shape.Match(line);
                Assert.True(m.Success, $"{AllowListFile} line {n + 1}: expected \"<lane> <path> <key> <count> <reason>: <text>\", got \"{line}\"");
                entries.Add(new Allowed(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, int.Parse(m.Groups[4].Value),
                    m.Groups[5].Value, m.Groups[6].Value.Trim(), n + 1));
            }
            return entries;
        }

        [Fact]
        public void EveryTextKey_IsOnTheAllowList()
        {
            SortedDictionary<string, int> found = Found();
            Dictionary<string, int> allowed = AllowList().ToDictionary(e => $"{e.Path} {e.Key}", e => e.Count, StringComparer.Ordinal);
            var problems = new List<string>();
            foreach ((string where, int count) in found)
            {
                if (!allowed.TryGetValue(where, out int expected))
                    problems.Add($"{where}: {count} text value(s); a definition holds text ids (nameId / descriptionId), not text "
                        + $"(server-authored text that must stay goes on {AllowListFile} with its reason)");
                else if (count != expected)
                    problems.Add($"{where}: {count} text value(s), {AllowListFile} says {expected}: "
                        + (count < expected ? "lower its line in this commit (the list only shrinks)" : "use text ids for the new ones"));
            }
            foreach (string where in allowed.Keys.Where(w => !found.ContainsKey(w)))
                problems.Add($"{where}: on {AllowListFile} but the file has no such text any more: take the line off in this commit");
            Assert.Empty(problems, string.Join("\n", problems));
        }

        [Fact]
        public void TheAllowList_IsWellFormed()
        {
            List<Allowed> entries = AllowList();
            Assert.NotEmpty(entries);
            var seen = new List<string>();
            foreach (Allowed e in entries)
            {
                string at = $"{AllowListFile} line {e.Line}";
                Assert.True(e.Path.StartsWith(Root + "/", StringComparison.Ordinal) && e.Path.EndsWith(".json", StringComparison.Ordinal),
                    $"{at}: {e.Path} is no definition file");
                Assert.True(File.Exists(Repo.PathOf(e.Path.Split('/'))), $"{at}: {e.Path} does not exist");
                Assert.Equal(Lanes.Of(e.Path), e.Lane, $"{at}: {e.Path} belongs to lane {Lanes.Of(e.Path) ?? "(none)"}");
                Assert.True(TextKey.IsMatch(e.Key), $"{at}: {e.Key} is no text key");
                Assert.True(e.Count > 0, $"{at}: a count of 0 is no entry");
                Assert.True(Reasons.Contains(e.Reason), $"{at}: reason {e.Reason} is none of {string.Join(", ", Reasons)}");
                Assert.False(string.IsNullOrWhiteSpace(e.Text), $"{at}: no reason text");
                if (seen.Count == 0 || seen[^1] != e.Lane)
                {
                    Assert.False(seen.Contains(e.Lane), $"{at}: lane {e.Lane} has a second block");
                    seen.Add(e.Lane);
                }
            }
            Assert.Equal(entries.Count, entries.Select(e => $"{e.Path} {e.Key}").Distinct().Count());
        }

        [Fact]
        public void TheScan_CountsTextValuesOfEntriesAndTheEnvelope()
        {
            const string sample = """
                {
                  "kind": "sample",
                  "meta": { "name": "the file's own note: not read" },
                  "envelope": { "internalName": "captured" },
                  "entries": [
                    { "id": 1, "name": "Bunny", "nameId": 5, "description": "", "names": "plural: no text key",
                      "parts": [ { "itemName": "Gold Fireworks", "subName": 7 } ] },
                    { "id": 2, "name": "Beetle", "Name": "upper case: no camelCase key", "descriptionId": 9 }
                  ]
                }
                """;
            SortedDictionary<string, int> keys = TextKeysOf(sample);
            Assert.Equal("internalName=1, itemName=1, name=2", string.Join(", ", keys.Select(k => $"{k.Key}={k.Value}")));
            // The scan sees the committed files (the prop list keeps the live server's own text).
            Assert.True(Found().ContainsKey("data/definitions/props/prop-base.json internalName"), "the scan reads data/definitions");
        }
    }
}
