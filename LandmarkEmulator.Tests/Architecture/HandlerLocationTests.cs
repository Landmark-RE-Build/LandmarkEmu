// HandlerLocationTests.cs: where the world server's packet handlers live (rewrite step H7a; docs/refactor-plan.md
// "Handlers" and "The ratchets").
namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// The handler-location rules (decision B14): every zone handler of the world server (a <c>[ZoneMessageHandler]</c>,
    /// <c>[ZonePreDispatch]</c>, <c>[ZoneSubMap]</c> or <c>[ZoneSubFallback]</c> method, a <c>[ZoneFamily]</c> class) is
    /// in the one handler namespace, never in game code; the handlers the dispatchers bind are public static methods;
    /// every file under <c>Network/Handlers/</c> declares that namespace; and a handler's file is
    /// <c>Network/Handlers/&lt;Module&gt;/&lt;Class&gt;.cs</c> (or a partial <c>&lt;Class&gt;.&lt;Concern&gt;.cs</c>) with the
    /// module a <c>Game/</c> module folder or <c>Core</c>. The flat handler files that are older than the module folders
    /// are on <see cref="AllowListFile"/>, one block per lane (decision B13), which may only shrink: an entry whose file
    /// moved into its module folder (or went) fails until it is taken off the list in the same commit.
    /// </summary>
    public class HandlerLocationTests
    {
        /// <summary>The flat handler files still allowed outside a module folder, by lane.</summary>
        public const string AllowListFile = "LandmarkEmulator.Tests/Architecture/handler-locations.txt";

        private const string HandlersNamespace = "LandmarkEmulator.WorldServer.Network.Handlers";
        private const string HandlersFolder = "LandmarkEmulator.WorldServer/Network/Handlers/";

        private static readonly Type[] MethodAttributes =
        {
            typeof(ZoneMessageHandlerAttribute), typeof(ZonePreDispatchAttribute), typeof(ZoneSubMapAttribute), typeof(ZoneSubFallbackAttribute),
        };

        private static Type Outermost(Type type)
        {
            while (type.DeclaringType != null)
                type = type.DeclaringType;
            return type;
        }

        /// <summary>Every handler method of the world server with the attribute that makes it one.</summary>
        internal static List<(MethodInfo Method, Type Attribute)> HandlerMethods()
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance
                | BindingFlags.DeclaredOnly;
            var found = new List<(MethodInfo, Type)>();
            foreach (Type type in typeof(WorldSession).Assembly.GetTypes())
                foreach (MethodInfo method in type.GetMethods(all))
                    foreach (Type attribute in MethodAttributes)
                        if (method.IsDefined(attribute, false))
                            found.Add((method, attribute));
            return found;
        }

        private static string Describe(MethodInfo method) => $"{method.DeclaringType.FullName}.{method.Name}";

        [Fact]
        public void TheScan_FindsTheHandlers()
        {
            List<(MethodInfo Method, Type Attribute)> handlers = HandlerMethods();
            Assert.True(handlers.Count(h => h.Attribute == typeof(ZoneMessageHandlerAttribute)) >= 90, $"{handlers.Count} handlers found");
            Assert.Equal(4, handlers.Count(h => h.Attribute == typeof(ZonePreDispatchAttribute)));
        }

        [Fact]
        public void EveryHandler_IsInTheHandlerNamespace()
        {
            var wrong = HandlerMethods().Where(h => Outermost(h.Method.DeclaringType).Namespace != HandlersNamespace)
                .Select(h => $"{Describe(h.Method)} [{h.Attribute.Name}]").ToList();
            wrong.AddRange(typeof(WorldSession).Assembly.GetTypes()
                .Where(t => t.IsDefined(typeof(ZoneFamilyAttribute), false) && Outermost(t).Namespace != HandlersNamespace)
                .Select(t => $"{t.FullName} [ZoneFamilyAttribute]"));
            Assert.Empty(wrong, $"zone handlers outside {HandlersNamespace} (game code takes typed values from a handler; it never "
                + "carries a handler attribute)");
        }

        /// <summary>The dispatchers bind public static handlers only: anything else would be skipped without a word.</summary>
        [Fact]
        public void EveryMessageAndPreDispatchHandler_IsPublicStatic()
            => Assert.Empty(HandlerMethods()
                .Where(h => h.Attribute == typeof(ZoneMessageHandlerAttribute) || h.Attribute == typeof(ZonePreDispatchAttribute))
                .Where(h => !h.Method.IsStatic || !h.Method.IsPublic || !Outermost(h.Method.DeclaringType).IsPublic)
                .Select(h => Describe(h.Method)));

        [Fact]
        public void EveryFileUnderNetworkHandlers_DeclaresTheOneHandlerNamespace()
        {
            var wrong = new List<string>();
            foreach (string path in Repo.SourcesUnder("LandmarkEmulator.WorldServer", "Network/Handlers"))
            {
                string code = SourceText.Code(File.ReadAllText(Repo.PathOf(path.Split('/'))));
                List<string> namespaces = Regex.Matches(code, @"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline)
                    .Select(m => m.Groups[1].Value).Distinct().ToList();
                if (namespaces.Count != 1 || namespaces[0] != HandlersNamespace)
                    wrong.Add($"{path}: {string.Join(", ", namespaces)}");
            }
            Assert.Empty(wrong, $"every handler file is in {HandlersNamespace} (decision B14: moving a file between folders changes "
                + "no compiled code)");
        }

        /// <summary>The module folders a handler file may be in: the Game/ modules and Core.</summary>
        private static HashSet<string> ModuleFolders()
            => Directory.EnumerateDirectories(Repo.PathOf("LandmarkEmulator.WorldServer", "Game")).Select(Path.GetFileName)
                .Append("Core").ToHashSet(StringComparer.Ordinal);

        /// <summary>The allow-list: (lane, path) in file order.</summary>
        private static List<(string Lane, string Path, int Line)> AllowList()
        {
            var entries = new List<(string, string, int)>();
            string[] lines = File.ReadAllLines(Repo.PathOf(AllowListFile.Split('/')));
            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n].Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                Assert.True(parts.Length == 2, $"{AllowListFile} line {n + 1}: expected \"<lane> <path>\", got \"{line}\"");
                entries.Add((parts[0], parts[1], n + 1));
            }
            return entries;
        }

        [Fact]
        public void EveryHandlerFile_IsInItsModuleFolder_OrOnTheAllowList()
        {
            HashSet<string> modules = ModuleFolders();
            var allowed = AllowList().Select(e => e.Path).ToHashSet(StringComparer.Ordinal);
            var misplaced = new SortedSet<string>(StringComparer.Ordinal);
            var flat = new SortedSet<string>(StringComparer.Ordinal);
            foreach ((MethodInfo method, _) in HandlerMethods())
            {
                string file = MethodSources.FileOf(method);
                string type = Outermost(method.DeclaringType).Name;
                if (file == null || !file.StartsWith(HandlersFolder, StringComparison.Ordinal))
                {
                    misplaced.Add($"{Describe(method)}: {file ?? "no source file"}");
                    continue;
                }
                string[] parts = file[HandlersFolder.Length..].Split('/');
                string stem = parts[^1].Split('.')[0];
                if (stem != type)
                    misplaced.Add($"{Describe(method)}: {file} is not named after its class {type}");
                else if (parts.Length == 1)
                    flat.Add(file);
                else if (parts.Length != 2 || !modules.Contains(parts[0]))
                    misplaced.Add($"{Describe(method)}: {file} is not in a module folder (Network/Handlers/<Game module or Core>/)");
            }
            Assert.Empty(misplaced);
            Assert.Empty(flat.Where(f => !allowed.Contains(f)).Select(f => $"{f}: a flat handler file not on {AllowListFile} (new "
                + "handlers go into Network/Handlers/<Module>/)"));
            Assert.Empty(allowed.Where(a => !flat.Contains(a)).Select(a => $"{a}: on {AllowListFile} but no longer a flat handler "
                + "file: take it off the list in this commit"));
        }

        [Fact]
        public void TheAllowList_HasOneBlockPerLane_EachEntryInItsLane()
        {
            // The list may be empty (no lane block left): once the last flat handler file moves into its module folder
            // (CharacterSelectHandler.cs, step W3.8) the file keeps only its header (Phase 5 core step 5). AllowList()
            // still reads the file, so a missing file fails here.
            List<(string Lane, string Path, int Line)> entries = AllowList();
            var seen = new List<string>();
            foreach ((string lane, string path, int line) in entries)
            {
                Assert.Equal(Lanes.Of(path), lane, $"{AllowListFile} line {line}: {path} belongs to lane {Lanes.Of(path) ?? "(none)"}");
                if (seen.Count == 0 || seen[^1] != lane)
                {
                    Assert.DoesNotContain(lane, seen, $"{AllowListFile} line {line}: lane {lane} has a second block");
                    seen.Add(lane);
                }
            }
            Assert.Equal(entries.Count, entries.Select(e => e.Path).Distinct().Count());
        }

        /// <summary>
        /// The list is closed (rewrite step H7b: tightened to its count, 0, since W3.8 moved the last flat file): no flat
        /// handler file may come back, a new handler goes into <c>Network/Handlers/&lt;Module&gt;/</c>.
        /// </summary>
        [Fact]
        public void TheAllowList_IsEmpty()
            => Assert.Empty(AllowList().Select(e => $"line {e.Line}: {e.Lane} {e.Path}"),
                $"{AllowListFile} lines (the list is closed: move the file into its module folder)");
    }
}
