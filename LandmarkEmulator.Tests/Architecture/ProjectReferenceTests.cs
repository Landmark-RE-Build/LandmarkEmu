using System.Xml.Linq;

namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// The project-reference rules of the server rework (docs/refactor-plan.md, "Project references"), read from the
    /// <c>.csproj</c> files themselves so a wrong reference fails here before it can form a cycle later:
    /// <list type="bullet">
    ///   <item><c>Protocol</c> references at most <c>Shared</c> (the packet models never see a database, game code,
    ///     <c>Gateway</c> or a server);</item>
    ///   <item><c>Database.World</c> references at most <c>Database</c>, and in particular never <c>Definitions</c>
    ///     (the definitions repository interface lives in <c>Database.World</c>, and <c>Definitions</c> uses it);</item>
    ///   <item><c>Definitions</c> references at most <c>Shared</c>, <c>Protocol</c> and <c>Database.World</c>;</item>
    ///   <item><c>Shared</c> reaches none of the three, directly or through another project (Shared →
    ///     Database.World → Definitions → Shared was a cycle in an early draft);</item>
    ///   <item>the whole project graph of the solution has no cycle.</item>
    /// </list>
    /// </summary>
    public class ProjectReferenceTests
    {
        private const string Protocol = "LandmarkEmulator.Protocol";
        private const string Definitions = "LandmarkEmulator.Definitions";
        private const string WorldDatabase = "LandmarkEmulator.Database.World";
        private const string Shared = "LandmarkEmulator.Shared";
        private const string Database = "LandmarkEmulator.Database";

        private static Dictionary<string, HashSet<string>> graph;

        /// <summary>
        /// Project name → the names of the projects it references, for every <c>.csproj</c> listed in
        /// LandmarkEmulator.sln (name = file name without <c>.csproj</c>).
        /// </summary>
        private static Dictionary<string, HashSet<string>> Graph => graph ??= ReadGraph();

        private static Dictionary<string, HashSet<string>> ReadGraph()
        {
            var result = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (Match m in Regex.Matches(Repo.Read("LandmarkEmulator.sln"), "\"([^\"]+\\.csproj)\""))
            {
                string path = Repo.PathOf(m.Groups[1].Value.Split('\\', '/'));
                XDocument project = XDocument.Load(path);
                result[Path.GetFileNameWithoutExtension(path)] = project.Descendants()
                    .Where(e => e.Name.LocalName == "ProjectReference")
                    .Select(e => Path.GetFileNameWithoutExtension(e.Attribute("Include")!.Value.Replace('\\', '/')))
                    .ToHashSet(StringComparer.Ordinal);
            }
            return result;
        }

        /// <summary>Every project <paramref name="start"/> reaches through references (not including itself).</summary>
        private static HashSet<string> Reachable(string start)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var pending = new Stack<string>(Graph[start]);
            while (pending.Count > 0)
            {
                string next = pending.Pop();
                if (seen.Add(next) && Graph.TryGetValue(next, out HashSet<string> refs))
                    foreach (string r in refs)
                        pending.Push(r);
            }
            return seen;
        }

        [Fact]
        public void TheSkeletonProjects_AreInTheSolution()
        {
            foreach (string name in new[] { Protocol, Definitions, WorldDatabase, Shared, Database })
                Assert.True(Graph.ContainsKey(name), $"{name} is not in LandmarkEmulator.sln");
        }

        [Theory]
        [InlineData(Protocol, new[] { Shared })]
        [InlineData(WorldDatabase, new[] { Database })]
        [InlineData(Definitions, new[] { Shared, Protocol, WorldDatabase })]
        public void SkeletonProject_ReferencesOnlyWhatThePlanAllows(string project, string[] allowed)
            => Assert.Empty(Graph[project].Where(r => !allowed.Contains(r)), $"references of {project} the plan does not allow");

        [Fact]
        public void WorldDatabase_NeverReachesDefinitions()
            => Assert.False(Reachable(WorldDatabase).Contains(Definitions), $"{WorldDatabase} reaches {Definitions}");

        [Fact]
        public void Shared_ReachesNoneOfTheNewProjects()
            => Assert.Empty(Reachable(Shared).Where(p => p == Protocol || p == Definitions || p == WorldDatabase),
                $"projects {Shared} reaches but must not");

        [Fact]
        public void TheProjectGraph_HasNoCycle()
            => Assert.Empty(Graph.Keys.Where(p => Reachable(p).Contains(p)), "projects that reach themselves");
    }
}
