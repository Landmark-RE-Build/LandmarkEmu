// Lanes.cs: which work lane of the server rework owns a repository file (rewrite steps H7a and W0.8; docs/refactor-plan.md
// "The lanes"). The ratchet allow-lists keep one block per lane, so lanes working in parallel never edit the same lines.
namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// The lane that owns a file, read from the committed file list <c>tools/refactor/lanes.tsv</c> (step W0.8; until then
    /// this class had folder rules, which <c>tools/refactor/lane_owners.py</c> still uses to write the first list). A file
    /// the list does not name yet (one a lane branch added; the orchestrator records it after the merge with
    /// <c>lane_check.py --record</c>) gets the lane <c>tools/refactor/lane_check.py</c> gives it too:
    /// <list type="number">
    /// <item>the lane of the listed files in its folder with the same stem (the file name up to its first dot, so a
    /// class's partial files <c>Foo.cs</c> / <c>Foo.Concern.cs</c> stay together);</item>
    /// <item>else the lane that owns the most listed files in its folder (a tie goes to the lane first in
    /// <see cref="Order"/>);</item>
    /// <item>else, for a folder without listed files (a brand-new one), the lane of a folder row (<c>&lt;folder&gt;/</c>)
    /// for exactly that folder naming one lane (Phase 4 core step 3: a new family folder's README.md went to the parent
    /// folder's majority lane before, though the orchestrator's folder row named the family's lane);</item>
    /// <item>else the same for the parent folder, up to the repository root; else <c>core</c>.</item>
    /// </list>
    /// </summary>
    internal static class Lanes
    {
        /// <summary>The list, repository-relative with <c>/</c> separators.</summary>
        public const string ListFile = "tools/refactor/lanes.tsv";

        /// <summary>Every lane, in the order ties are broken; <c>core</c> is the files no lane edits.</summary>
        public static readonly string[] Order =
            { "L1a", "L1b", "L2", "L3", "L4", "L5", "L6", "L7", "L8", "L9", "L10", "L11", "L12", "L13", "TrackD", "core" };

        private static readonly object Gate = new();
        private static Dictionary<string, string> files;
        private static Dictionary<string, List<string>> byFolder;
        private static Dictionary<string, string> folderRules;

        /// <summary>Every file row of the list: path → lane.</summary>
        public static IReadOnlyDictionary<string, string> Files
        {
            get
            {
                Load();
                return files;
            }
        }

        /// <summary>
        /// The lane of a file (a repository-relative path, <c>/</c> separators), by the rules in the class comment; null
        /// only for an empty path.
        /// </summary>
        public static string Of(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            Load();
            if (files.TryGetValue(path, out string lane))
                return lane;
            int slash = path.LastIndexOf('/');
            string folder = slash < 0 ? "" : path[..slash];
            string stem = path[(slash + 1)..].Split('.')[0];
            if (byFolder.TryGetValue(folder, out List<string> siblings))
            {
                string same = siblings.Where(p => p[(p.LastIndexOf('/') + 1)..].Split('.')[0] == stem)
                    .OrderBy(p => p, StringComparer.Ordinal).FirstOrDefault();
                if (same != null)
                    return files[same];
            }
            for (string dir = folder; ; dir = dir.Contains('/') ? dir[..dir.LastIndexOf('/')] : "")
            {
                if (byFolder.TryGetValue(dir, out List<string> inDir))
                {
                    var counts = inDir.GroupBy(p => files[p]).ToDictionary(g => g.Key, g => g.Count());
                    int most = counts.Values.Max();
                    return Order.First(l => counts.GetValueOrDefault(l) == most);
                }
                if (folderRules.TryGetValue(dir, out string ruleLane))
                    return ruleLane;
                if (dir.Length == 0)
                    return "core";
            }
        }

        /// <summary>Every lane, in <see cref="Order"/>.</summary>
        public static IEnumerable<string> All => Order;

        private static void Load()
        {
            lock (Gate)
                LoadLocked();
        }

        private static void LoadLocked()
        {
            if (files != null)
                return;
            var rows = new Dictionary<string, string>(StringComparer.Ordinal);
            var rules = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string raw in File.ReadAllLines(Repo.PathOf(ListFile.Split('/'))))
            {
                if (raw.Length == 0 || raw.StartsWith('#') || raw == "path\tlane")
                    continue;
                string[] parts = raw.Split('\t');
                if (parts.Length != 2)
                    throw new FormatException($"{ListFile}: expected \"<path>\\t<lane>\", got \"{raw}\"");
                // Folder rows (a trailing /) say where lanes may add files; they own nothing, but one naming a single lane
                // gives a brand-new folder its lane (see the class comment).
                if (!parts[0].EndsWith('/'))
                    rows.Add(parts[0], parts[1]);
                else if (!parts[1].Contains(',') && parts[1] != "*")
                    rules[parts[0][..^1]] = parts[1];
            }
            byFolder = rows.Keys.GroupBy(p => p.Contains('/') ? p[..p.LastIndexOf('/')] : "")
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
            folderRules = rules;
            files = rows;
        }
    }
}
