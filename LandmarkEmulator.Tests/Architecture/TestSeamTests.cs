namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// Keeps the test seams honest (docs/refactor-plan.md, step P0a). The server's private state that tests need is
    /// reached through internal <c>*ForTests</c> accessors declared in <c>*.TestSeams.cs</c> partial files, so a rework
    /// step that moves a field breaks the tests at compile time instead of at run time. These checks read the source:
    /// <list type="bullet">
    ///   <item>no test reaches into <see cref="WorldSession"/> by reflection again (the seams cover what they need);</item>
    ///   <item>no test reaches a session- or Player-typed private member of the server by plain reflection: the Player
    ///     sweep retypes them from one to the other, which such a test notices only when it runs (or never: a
    ///     non-generic dictionary probed with the other type just misses). <c>Private.Call</c>,
    ///     <see cref="Private.Keyed"/>, <see cref="Private.As"/> and the <c>*ForTests</c> seams work with both;</item>
    ///   <item>game code never calls a seam: they exist for tests only, and a game path through one would bypass the
    ///     member it wraps the next time that member changes;</item>
    ///   <item>every <c>*ForTests</c> member is declared in a <c>*.TestSeams.cs</c> file, where the rules for them are
    ///     written down.</item>
    /// </list>
    /// </summary>
    public class TestSeamTests
    {
        private static readonly Regex SeamName = new(@"\b\w+ForTests\b");

        [Fact]
        public void Tests_DoNotReflectOnWorldSessionPrivates()
        {
            var hits = new List<string>();
            var reflection = new Regex(@"typeof\((?:[\w.]+\.)?WorldSession\)\s*[\r\n\s]*\.\s*Get(Field|Property|Method|Fields|Properties|Methods|Member|NestedType)\s*\(");
            foreach (string path in Repo.SourcesUnder("LandmarkEmulator.Tests"))
            {
                if (path.EndsWith("/TestSeamTests.cs", StringComparison.Ordinal))
                    continue;
                string text = File.ReadAllText(Repo.PathOf(path.Split('/')));
                foreach (Match m in reflection.Matches(text))
                    hits.Add($"{path}: {m.Value.Trim()}");
            }
            Assert.True(hits.Count == 0, "use the WorldSession *ForTests seams (Network/WorldSession.TestSeams.cs) instead of "
                + "reflection:\n" + string.Join("\n", hits));
        }

        [Fact]
        public void Tests_ReachSessionOrPlayerTypedPrivates_OnlyThroughTheSweepProofHelpers()
        {
            // The check itself finds such a member, before the Player sweep (WorldSession) and after it (Player).
            Assert.True(SessionTyped(typeof(PlayerManager), "Field", "players"), "PlayerManager.players is session-typed");
            Assert.False(SessionTyped(typeof(PlayerManager), "Field", "sync"), "PlayerManager.sync is not");

            var field = new Regex(@"Private\.Field\(\s*typeof\(([\w.]+)\)\s*,\s*""(\w+)""");
            var member = new Regex(@"typeof\(([\w.]+)\)\s*\.\s*Get(Field|Property|Method)\(\s*""(\w+)""");
            var hits = new List<string>();
            foreach (string path in Repo.SourcesUnder("LandmarkEmulator.Tests"))
            {
                if (path.EndsWith("/TestSeamTests.cs", StringComparison.Ordinal))
                    continue;
                string text = File.ReadAllText(Repo.PathOf(path.Split('/')));
                foreach (Match m in field.Matches(text))
                    if (ServerTypes(m.Groups[1].Value).Any(t => SessionTyped(t, "Field", m.Groups[2].Value)))
                        hits.Add($"{path}: {m.Value}");
                foreach (Match m in member.Matches(text))
                    if (ServerTypes(m.Groups[1].Value).Any(t => SessionTyped(t, m.Groups[2].Value, m.Groups[3].Value)))
                        hits.Add($"{path}: {m.Value}");
            }
            Assert.True(hits.Count == 0, "a session- or Player-typed private member reached by plain reflection breaks when the "
                + "Player sweep retypes it: use PlayerManager.PlayersForTests, Private.Keyed (dictionaries and sets), Private.Call "
                + "(methods) or Private.As (setters):\n" + string.Join("\n", hits));
        }

        /// <summary>The server's types with this name (a dotted name: its last parts, nested types included).</summary>
        private static IEnumerable<Type> ServerTypes(string name)
            => typeof(WorldSession).Assembly.GetTypes().Where(t => t.Name == name.Split('.')[^1]
                && (t.FullName!.Replace('+', '.') == name || t.FullName!.Replace('+', '.').EndsWith("." + name, StringComparison.Ordinal)));

        /// <summary>Whether a field, property or any method of that name takes or holds a WorldSession or a Player.</summary>
        private static bool SessionTyped(Type type, string kind, string name)
        {
            const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            return kind switch
            {
                "Field" => type.GetField(name, all) is FieldInfo f && Mentions(f.FieldType),
                "Property" => type.GetProperty(name, all) is PropertyInfo p && Mentions(p.PropertyType),
                _ => type.GetMethods(all).Where(m => m.Name == name)
                    .Any(m => Mentions(m.ReturnType) || m.GetParameters().Any(p => Mentions(p.ParameterType))),
            };
        }

        private static bool Mentions(Type type)
            => type == typeof(WorldSession) || type == typeof(Player)
                || type.HasElementType && Mentions(type.GetElementType()!)
                || type.IsGenericType && type.GetGenericArguments().Any(Mentions);

        [Fact]
        public void GameCode_NeverUsesASeam_AndSeamsLiveInTestSeamFiles()
        {
            var misuse = new List<string>();
            foreach (string project in new[] { "LandmarkEmulator.WorldServer", "LandmarkEmulator.Shared", "LandmarkEmulator.EnvServer.Core" })
                foreach (string path in Repo.SourcesUnder(project))
                {
                    // Seams live in *.TestSeams.cs; the per-module world resets (ResetForTests) in *.TestReset.cs,
                    // whose own rules Architecture/TestResetTests checks.
                    if (path.EndsWith(".TestSeams.cs", StringComparison.Ordinal) || path.EndsWith(".TestReset.cs", StringComparison.Ordinal))
                        continue;
                    string[] lines = File.ReadAllLines(Repo.PathOf(path.Split('/')));
                    for (int i = 0; i < lines.Length; i++)
                        if (SeamName.IsMatch(lines[i]))
                            misuse.Add($"{path}:{i + 1}: {lines[i].Trim()}");
                }
            Assert.True(misuse.Count == 0, "a *ForTests member is used or declared outside a *.TestSeams.cs / *.TestReset.cs file:\n" + string.Join("\n", misuse));
        }

        [Fact]
        public void EverySeamFile_HoldsOnlyLogicFreeForTestsMembers()
        {
            List<string> files = new[] { "LandmarkEmulator.WorldServer", "LandmarkEmulator.Shared", "LandmarkEmulator.EnvServer.Core" }
                .SelectMany(project => Repo.SourcesUnder(project)).Where(p => p.EndsWith(".TestSeams.cs", StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(files);
            var member = new Regex(@"^\s*internal\s+(static\s+)?[^=;{]+?\b(\w+ForTests)\b");
            foreach (string path in files)
                foreach (string line in File.ReadAllLines(Repo.PathOf(path.Split('/'))))
                {
                    string code = line.Trim();
                    if (code.Length == 0 || code.StartsWith("//") || code.StartsWith("using ") || code.StartsWith("namespace ")
                        || code == "{" || code == "}" || code.StartsWith("public ") && code.Contains(" partial class "))
                        continue;
                    Assert.True(member.IsMatch(line), $"{path}: not an internal *ForTests member: {code}");
                    Assert.True(code.Contains("=>"), $"{path}: a seam is expression-bodied (no logic): {code}");
                    // Only a read or an assignment of the field: no fallback, no null check, no allocation, no condition.
                    foreach (string logic in new[] { "??", "?.", " if ", "new ", "&&", "||", " ? " })
                        Assert.False(code.Contains(logic), $"{path}: a seam has no logic ('{logic.Trim()}'): {code}");
                }
        }
    }
}
