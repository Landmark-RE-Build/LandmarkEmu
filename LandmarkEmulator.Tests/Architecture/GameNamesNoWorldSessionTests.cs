// GameNamesNoWorldSessionTests.cs: game code takes a Player, never the WorldSession (rewrite step P6; docs/refactor-plan.md
// "The Player entity" and "The ratchets").
namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// The end of the Player migration (steps P2-P6): no file under <c>LandmarkEmulator.WorldServer/Game/</c> names
    /// <see cref="WorldSession"/> in its code (comments and strings are not code), except the files on
    /// <see cref="AllowListFile"/> with exactly the count they have there (one block per lane, decision B13; the list may
    /// only shrink). The handlers and <c>Network/</c> keep the session (the transport) and hand the game
    /// <see cref="WorldSession.Player"/>.
    /// </summary>
    public class GameNamesNoWorldSessionTests
    {
        /// <summary>The game files that may name the session, by lane, with their counts.</summary>
        public const string AllowListFile = "LandmarkEmulator.Tests/Architecture/game-worldsession-allowlist.txt";

        private const string GameFolder = "Game";

        private static readonly Regex Name = new(@"\bWorldSession\b");

        /// <summary>How often the code of <paramref name="source"/> names WorldSession (comments and literals blanked).</summary>
        internal static int Count(string source) => Name.Matches(SourceText.Code(source)).Count;

        /// <summary>Every game file whose code names WorldSession: path → count.</summary>
        private static SortedDictionary<string, int> Found()
        {
            var found = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (string path in Repo.SourcesUnder("LandmarkEmulator.WorldServer", GameFolder))
            {
                int count = Count(File.ReadAllText(Repo.PathOf(path.Split('/'))));
                if (count > 0)
                    found[path] = count;
            }
            return found;
        }

        /// <summary>The allow-list: (lane, path, count, reason, line) in file order.</summary>
        private static List<(string Lane, string Path, int Count, string Reason, int Line)> AllowList()
        {
            var entries = new List<(string, string, int, string, int)>();
            string[] lines = File.ReadAllLines(Repo.PathOf(AllowListFile.Split('/')));
            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n].Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                string[] parts = line.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
                Assert.True(parts.Length == 4 && int.TryParse(parts[2], out _),
                    $"{AllowListFile} line {n + 1}: expected \"<lane> <path> <count> <reason>\", got \"{line}\"");
                entries.Add((parts[0], parts[1], int.Parse(parts[2]), parts[3], n + 1));
            }
            return entries;
        }

        [Fact]
        public void GameNamesNoWorldSession()
        {
            SortedDictionary<string, int> found = Found();
            Dictionary<string, int> allowed = AllowList().ToDictionary(e => e.Path, e => e.Count, StringComparer.Ordinal);
            var problems = new List<string>();
            foreach ((string path, int count) in found)
            {
                if (!allowed.TryGetValue(path, out int expected))
                    problems.Add($"{path}: names WorldSession {count} time(s) in code; game code takes a Player (a handler hands it "
                        + "session.Player; a Player reaches its connection through Player.Session)");
                else if (count != expected)
                    problems.Add($"{path}: names WorldSession {count} time(s), {AllowListFile} says {expected}: "
                        + (count < expected ? "lower its line in this commit (the list only shrinks)" : "take a Player instead"));
            }
            foreach (string path in allowed.Keys.Where(p => !found.ContainsKey(p)))
                problems.Add($"{path}: on {AllowListFile} but its code no longer names WorldSession: take it off the list in this commit");
            Assert.Empty(problems, string.Join("\n", problems));
        }

        [Fact]
        public void TheAllowList_HasOneBlockPerLane_EachEntryInItsLane()
        {
            var entries = AllowList();
            Assert.NotEmpty(entries);   // the Player itself names its session
            var seen = new List<string>();
            foreach ((string lane, string path, int count, string reason, int line) in entries)
            {
                Assert.Equal(Lanes.Of(path), lane, $"{AllowListFile} line {line}: {path} belongs to lane {Lanes.Of(path) ?? "(none)"}");
                Assert.True(path.StartsWith($"LandmarkEmulator.WorldServer/{GameFolder}/", StringComparison.Ordinal), $"{AllowListFile} line {line}: {path} is no game file");
                Assert.True(count > 0, $"{AllowListFile} line {line}: a count of 0 is no entry");
                Assert.False(string.IsNullOrWhiteSpace(reason), $"{AllowListFile} line {line}: no reason");
                if (seen.Count == 0 || seen[^1] != lane)
                {
                    Assert.DoesNotContain(lane, seen, $"{AllowListFile} line {line}: lane {lane} has a second block");
                    seen.Add(lane);
                }
            }
            Assert.Equal(entries.Count, entries.Select(e => e.Path).Distinct().Count());
        }

        [Fact]
        public void TheScan_CountsCodeOnly()
        {
            const string sample = "// WorldSession in a comment\n/// <see cref=\"WorldSession\"/>\nstring s = \"WorldSession\";\n"
                + "var t = $\"{x} WorldSession\";\nWorldSession session = player.Session; // and WorldSession here\nWorldSessions other;\n";
            Assert.Equal(1, Count(sample));
            // The scan sees the game folder (and the Player in it).
            Assert.Contains("LandmarkEmulator.WorldServer/Game/Entities/Player.cs", Found().Keys);
        }
    }
}
