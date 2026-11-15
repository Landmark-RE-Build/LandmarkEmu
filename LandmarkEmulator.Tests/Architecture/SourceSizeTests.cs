namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// Size guard of the server rework (docs/refactor-plan.md, "Partial files and the size guard", step M2): no
    /// <c>.cs</c> file under <c>LandmarkEmulator.WorldServer/Game</c>, <c>LandmarkEmulator.WorldServer/Network</c>,
    /// <c>LandmarkEmulator.EnvServer.Core</c> or <c>LandmarkEmulator.Protocol/Zone</c> (the packet models, moved out of
    /// <c>WorldServer/Network</c> in step W0.3) may be longer than <see cref="Limit"/> lines. A file that big holds several
    /// concerns; split it into partial files by concern (<c>Foo.cs</c> + <c>Foo.Concern.cs</c>, docs/refactor-plan.md)
    /// instead of growing it.
    ///
    /// The files that were already longer when the guard was added are on <see cref="AllowList"/>, each with its line
    /// count at that time as a ceiling. The list may only shrink:
    /// <list type="bullet">
    ///   <item>a listed file may not grow past its ceiling (lower the ceiling when you shorten a file, never raise it;
    ///     since rewrite step H7b the ceiling is the file's length, <see cref="AllowListedCeilings_AreTheFilesLengths"/>);</item>
    ///   <item>a listed file that is split down to <see cref="Limit"/> lines or fewer must leave the list (the test says so);</item>
    ///   <item>a listed file that was deleted or renamed must leave the list too (a renamed file is a new file and must
    ///     meet the limit); the one exception is a rework step that moves the file whole into another guarded folder
    ///     (W0.3: SendSelfToClient.cs into the protocol project), whose entry follows it with the same ceiling;</item>
    ///   <item>nothing is ever added to the list: a new long file is split instead.</item>
    /// </list>
    /// Lines are counted as <see cref="File.ReadAllLines(string)"/> counts them (a final line break does not start a new
    /// line), so the numbers match what an editor shows on the last line.
    /// </summary>
    public class SourceSizeTests
    {
        /// <summary>The most lines a guarded source file may have.</summary>
        public const int Limit = 1500;

        /// <summary>The guarded folders: (project folder, folder inside it; empty = the whole project).</summary>
        private static readonly (string Project, string Folder)[] Guarded =
        {
            ("LandmarkEmulator.WorldServer", "Game"),
            ("LandmarkEmulator.WorldServer", "Network"),
            ("LandmarkEmulator.EnvServer.Core", ""),
            ("LandmarkEmulator.Protocol", "Zone"),
        };

        /// <summary>
        /// Files over the limit when the guard was added (rewrite branch, 2026-11-12), repository-relative, with their
        /// line count then as the ceiling. Shrink only (see the class comment).
        /// </summary>
        private static readonly Dictionary<string, int> AllowList = new()
        {
            ["LandmarkEmulator.Protocol/Zone/Messages/SendSelfToClient/SendSelfToClient.cs"] = 3166,
        };

        /// <summary>Every guarded file (repository-relative path) with its line count.</summary>
        private static Dictionary<string, int> GuardedFiles()
            => Guarded.SelectMany(g => Repo.SourcesUnder(g.Project, g.Folder))
                .Distinct()
                .ToDictionary(p => p, p => File.ReadAllLines(Repo.PathOf(p.Split('/'))).Length);

        [Fact]
        public void GuardedFolders_AreFound()
        {
            // A wrong root (folder renamed, wrong working directory) would make every other test here pass vacuously.
            Dictionary<string, int> files = GuardedFiles();
            foreach ((string project, string folder) in Guarded)
                Assert.True(files.Keys.Any(p => p.StartsWith(project + "/" + (folder.Length == 0 ? "" : folder + "/"), StringComparison.Ordinal)),
                    $"no .cs file found under {project}/{folder}");
            Assert.True(files.Count > 300, $"{files.Count} guarded files found");
        }

        [Fact]
        public void NoGuardedFile_IsLongerThanTheLimit_UnlessAllowListed()
        {
            List<string> over = GuardedFiles()
                .Where(f => f.Value > Limit && !AllowList.ContainsKey(f.Key))
                .Select(f => $"{f.Key}: {f.Value} lines (limit {Limit}; split it into partial files by concern)")
                .ToList();
            Assert.Empty(over, "files over the size limit");
        }

        [Fact]
        public void AllowListedFiles_DoNotGrowPastTheirCeiling()
        {
            Dictionary<string, int> files = GuardedFiles();
            List<string> grown = AllowList
                .Where(a => files.TryGetValue(a.Key, out int lines) && lines > a.Value)
                .Select(a => $"{a.Key}: {files[a.Key]} lines, ceiling {a.Value} (the allow-list only shrinks; move code out instead)")
                .ToList();
            Assert.Empty(grown, "allow-listed files over their ceiling");
        }

        [Fact]
        public void AllowList_HoldsOnlyFilesThatStillNeedIt()
        {
            Dictionary<string, int> files = GuardedFiles();
            List<string> stale = AllowList
                .Where(a => !files.TryGetValue(a.Key, out int lines) || lines <= Limit)
                .Select(a => files.TryGetValue(a.Key, out int lines)
                    ? $"{a.Key}: now {lines} lines, within the limit: remove it from the allow-list"
                    : $"{a.Key}: no longer exists: remove it from the allow-list")
                .ToList();
            Assert.Empty(stale, "allow-list entries to remove");
            Assert.Empty(AllowList.Where(a => a.Value <= Limit).Select(a => a.Key), "allow-list ceilings at or under the limit");
        }

        /// <summary>
        /// Every ceiling is its file's line count today (rewrite step H7b, the ratchets tightened to their counts): a file
        /// that got shorter fails until its ceiling is lowered in the same commit, so the list always says what the code has.
        /// </summary>
        [Fact]
        public void AllowListedCeilings_AreTheFilesLengths()
        {
            Dictionary<string, int> files = GuardedFiles();
            Assert.Empty(AllowList
                    .Where(a => files.TryGetValue(a.Key, out int lines) && lines < a.Value)
                    .Select(a => $"{a.Key}: {files[a.Key]} lines, ceiling {a.Value}: lower the ceiling to {files[a.Key]}"),
                "allow-list ceilings above their file's length");
        }
    }
}
