namespace LandmarkEmulator.Tests.Support
{
    /// <summary>The repository checkout the tests run from (found by walking up to LandmarkEmulator.sln).</summary>
    public static class Repo
    {
        private static string root;

        public static string Root => root ??= Find();

        public static string PathOf(params string[] parts) => Path.Combine(Root, Path.Combine(parts));

        public static string Read(params string[] parts) => File.ReadAllText(PathOf(parts));

        /// <summary>
        /// The text of every file in <c>project/folder</c> whose name matches <paramref name="pattern"/> (a file-system
        /// wildcard such as <c>"DevCommands*.cs"</c>, top folder only), in ordinal file-name order, joined with a newline.
        /// Source-reading tests use this instead of <see cref="Read"/> on one file, so they keep working when a class is
        /// split into partial files (<c>Foo.cs</c> + <c>Foo.Concern.cs</c>, docs/refactor-plan.md, "Partial files and
        /// the size guard"). The order is fixed so a test that looks for text positions (IndexOf) sees the same
        /// concatenation on every machine.
        /// </summary>
        /// <param name="project">The project folder at the repository root, e.g. <c>LandmarkEmulator.WorldServer</c>.</param>
        /// <param name="folder">The folder inside the project, with <c>/</c> between parts, e.g. <c>Game/Operations</c>.</param>
        /// <param name="pattern">The file-name wildcard.</param>
        public static string ReadAll(string project, string folder, string pattern)
        {
            List<string> files = FilesOf(project, folder, pattern);
            if (files.Count == 0)
                throw new FileNotFoundException($"no file matches {project}/{folder}/{pattern}");
            return string.Join("\n", files.Select(File.ReadAllText));
        }

        /// <summary>The full paths <see cref="ReadAll"/> reads, in the same (ordinal file-name) order.</summary>
        public static List<string> FilesOf(string project, string folder, string pattern)
            => Directory.EnumerateFiles(PathOf(project, Path.Combine(folder.Split('/'))), pattern, SearchOption.TopDirectoryOnly)
                .OrderBy(Path.GetFileName, StringComparer.Ordinal)
                .ToList();

        /// <summary>
        /// Every <c>*.cs</c> file under <c>project/folder</c> (all sub-folders; the build output folders <c>bin</c> and
        /// <c>obj</c> skipped), as repository-relative paths with <c>/</c> separators, sorted ordinally. Pass an empty
        /// <paramref name="folder"/> for the whole project.
        /// </summary>
        public static List<string> SourcesUnder(string project, string folder = "")
        {
            string start = folder.Length == 0 ? PathOf(project) : PathOf(project, Path.Combine(folder.Split('/')));
            var found = new List<string>();
            var pending = new Stack<string>();
            pending.Push(start);
            while (pending.Count > 0)
            {
                string dir = pending.Pop();
                found.AddRange(Directory.EnumerateFiles(dir, "*.cs"));
                foreach (string sub in Directory.EnumerateDirectories(dir))
                {
                    string name = Path.GetFileName(sub);
                    if (name != "bin" && name != "obj")
                        pending.Push(sub);
                }
            }
            return found.Select(RelativePath).OrderBy(p => p, StringComparer.Ordinal).ToList();
        }

        /// <summary>A full path as a repository-relative path with <c>/</c> separators (the form allow-lists use).</summary>
        public static string RelativePath(string fullPath) => Path.GetRelativePath(Root, fullPath).Replace('\\', '/');

        private static string Find()
        {
            for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
                if (File.Exists(Path.Combine(dir, "LandmarkEmulator.sln")))
                    return dir;
            throw new InvalidOperationException("LandmarkEmulator.sln not found above " + AppContext.BaseDirectory);
        }
    }
}
