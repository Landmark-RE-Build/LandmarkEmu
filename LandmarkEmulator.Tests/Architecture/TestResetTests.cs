namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// Keeps the per-module world resets honest (docs/refactor-plan.md, step 1a-det). A module that keeps run-time
    /// state in static fields puts it back to its start-up values in an internal <c>ResetForTests()</c>, declared in a
    /// <c>&lt;Class&gt;.TestReset.cs</c> partial file beside its statics; <see cref="WorldReset.ResetAll"/> calls them
    /// all, so a test that resets the world starts from the same state whatever ran before it. These checks read the
    /// source:
    /// <list type="bullet">
    ///   <item>a reset file holds one <c>ResetForTests()</c> made only of <c>field.Clear();</c> and
    ///     <c>field = value;</c> statements (no conditions, loops or calls into game logic: a reset that decides
    ///     things could hide state instead of clearing it);</item>
    ///   <item>every reset file is called from <see cref="WorldReset"/>, and nothing else is;</item>
    /// </list>
    /// and the id counters really restart.
    /// </summary>
    public class TestResetTests
    {
        private static readonly string[] Projects = { "LandmarkEmulator.WorldServer", "LandmarkEmulator.EnvServer.Core", "LandmarkEmulator.Shared" };

        private static List<string> ResetFiles()
            => Projects.SelectMany(p => Repo.SourcesUnder(p)).Where(p => p.EndsWith(".TestReset.cs", StringComparison.Ordinal)).ToList();

        [Fact]
        public void EveryResetFile_HoldsOneResetMadeOnlyOfClearsAndAssignments()
        {
            List<string> files = ResetFiles();
            Assert.NotEmpty(files);
            var statement = new Regex(@"^(\w+\.Clear\(\)|\w+ = [^;]+);$");
            foreach (string path in files)
            {
                string[] lines = File.ReadAllLines(Repo.PathOf(path.Split('/')));
                Assert.Equal(1, lines.Count(l => l.Trim() == "internal static void ResetForTests()"), $"{path}: one internal static void ResetForTests()");
                bool inBody = false;
                foreach (string line in lines)
                {
                    string code = line.Trim();
                    if (code == "internal static void ResetForTests()")
                    {
                        inBody = true;
                        continue;
                    }
                    if (!inBody || code == "{" || code.Length == 0 || code.StartsWith("//"))
                        continue;
                    if (code == "}")
                        break;
                    Assert.True(statement.IsMatch(code), $"{path}: a reset holds only 'field.Clear();' / 'field = value;': {code}");
                    Match logic = Regex.Match(code, @"\b(if|else|for|foreach|while|switch|lock|return)\b|\?|=>|&&|\|\|");
                    Assert.False(logic.Success, $"{path}: no logic in a reset ('{logic.Value}'): {code}");
                }
                Assert.True(inBody, $"{path}: ResetForTests not found");
            }
        }

        [Fact]
        public void EveryResetFile_IsCalledByWorldReset_AndNothingElseIs()
        {
            var expected = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string path in ResetFiles())
            {
                string text = File.ReadAllText(Repo.PathOf(path.Split('/')));
                string ns = Regex.Match(text, @"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline).Groups[1].Value;
                string cls = Regex.Match(text, @"\bclass\s+(\w+)").Groups[1].Value;
                expected.Add($"global::{ns}.{cls}.ResetForTests();");
            }
            string reset = File.ReadAllText(Repo.PathOf("LandmarkEmulator.Tests", "Support", "WorldReset.cs"));
            var called = new SortedSet<string>(Regex.Matches(reset, @"global::[\w.]+\.ResetForTests\(\);").Select(m => m.Value), StringComparer.Ordinal);
            Assert.Equal(string.Join("\n", expected), string.Join("\n", called), "Support/WorldReset.cs calls exactly the *.TestReset.cs resets");
        }

        [Fact]
        public void AfterAReset_TheIdCounters_StartAgain()
        {
            static (uint Transient, uint Projectile, ulong Transaction) Next()
                => (TransientIds.Next(), Projectiles.NewId(), LandmarkEmulator.EnvServer.Terrain.TerrainStore.NewTransaction());
            WorldReset.ResetAll();
            var first = Next();
            Next();
            WorldReset.ResetAll();
            Assert.Equal(first, Next(), "transient ids, projectile ids and terrain transactions restart from the same value");
            Assert.Equal((1u, 1u, 1ul), first);
        }
    }
}
