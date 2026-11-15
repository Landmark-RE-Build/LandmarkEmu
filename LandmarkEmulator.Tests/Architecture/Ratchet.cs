namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// The baseline files of the count ratchets (docs/refactor-plan.md, "Phase 2", the ratchets): how many sites of each
    /// kind every module group has, committed next to the test that counts them. A count may only fall: a rise fails
    /// (new raw code), and a fall fails too until the baseline is lowered in the same commit, so the file always says
    /// what the code has. Sites may move freely inside a group (another file or class of the same module).
    /// <para>
    /// File format: <c>#</c> lines are comments; every other non-empty line is <c>&lt;group&gt; &lt;kind&gt;
    /// &lt;count&gt;</c> separated by spaces, one block per group (a blank line between blocks), so lanes that work
    /// on different modules edit different blocks. A count of 0 is not written: the line goes.
    /// </para>
    /// <para>
    /// <c>RATCHET_LOWER=1</c> rewrites the file with every count that fell lowered to what the code has (and writes a
    /// missing file from the code). It never raises a count: a rise still fails.
    /// </para>
    /// </summary>
    internal sealed class Ratchet
    {
        /// <summary>The environment variable that lowers the baselines to the counted values (never raises them).</summary>
        public const string LowerVariable = "RATCHET_LOWER";

        private readonly string file;
        private readonly string header;
        private readonly IReadOnlyList<string> kinds;
        private readonly Func<Dictionary<(string Group, string Kind), List<string>>> count;
        private readonly object gate = new();
        private Dictionary<(string Group, string Kind), List<string>> sites;
        private Dictionary<(string Group, string Kind), int> baseline;

        /// <param name="file">The baseline file, repository-relative with <c>/</c> separators.</param>
        /// <param name="header">The comment block at the top of the file (without <c>#</c>), written back on a lower.</param>
        /// <param name="kinds">The kinds a line may name, in the order they are written.</param>
        /// <param name="count">Every site found: (group, kind) → one description per site (a file path, a member).</param>
        public Ratchet(string file, string header, IReadOnlyList<string> kinds,
            Func<Dictionary<(string Group, string Kind), List<string>>> count)
        {
            this.file = file;
            this.header = header;
            this.kinds = kinds;
            this.count = count;
        }

        /// <summary>The sites found in the code, (group, kind) → one description per site.</summary>
        public Dictionary<(string Group, string Kind), List<string>> Sites
        {
            get
            {
                Load();
                return sites;
            }
        }

        /// <summary>The committed counts (after <see cref="LowerVariable"/> lowered them, when it is set).</summary>
        public Dictionary<(string Group, string Kind), int> Baseline
        {
            get
            {
                Load();
                return baseline;
            }
        }

        /// <summary>Every (group, kind) whose count is higher than its baseline, with where its sites are.</summary>
        public List<string> Rises()
        {
            var rises = new List<string>();
            foreach (((string group, string kind), List<string> found) in Sites.OrderBy(s => s.Key))
            {
                int allowed = Baseline.GetValueOrDefault((group, kind));
                if (found.Count > allowed)
                    rises.Add($"{group} {kind}: {found.Count}, baseline {allowed}. Sites in the group:\n" + Describe(found));
            }
            return rises;
        }

        /// <summary>Every baseline line that is higher than the code's count: the line to write instead.</summary>
        public List<string> Falls()
            => Baseline.OrderBy(b => b.Key)
                .Where(b => Sites.GetValueOrDefault(b.Key)?.Count is not { } n || n < b.Value)
                .Select(b =>
                {
                    int now = Sites.GetValueOrDefault(b.Key)?.Count ?? 0;
                    return now == 0
                        ? $"{b.Key.Group} {b.Key.Kind}: none left (baseline {b.Value}): remove the line"
                        : $"{b.Key.Group} {b.Key.Kind}: {now} (baseline {b.Value}): write \"{Line(b.Key.Group, b.Key.Kind, now)}\"";
                })
                .ToList();

        /// <summary>The total per kind in the code.</summary>
        public Dictionary<string, int> Totals()
            => kinds.ToDictionary(k => k, k => Sites.Where(s => s.Key.Kind == k).Sum(s => s.Value.Count));

        private void Load()
        {
            lock (gate)
            {
                if (sites != null)
                    return;
                var found = count();
                string path = Repo.PathOf(file.Split('/'));
                Dictionary<(string, string), int> committed = File.Exists(path) ? Parse(File.ReadAllLines(path)) : null;
                if (Environment.GetEnvironmentVariable(LowerVariable) == "1")
                {
                    committed = committed == null
                        ? found.ToDictionary(f => f.Key, f => f.Value.Count)
                        : committed.ToDictionary(c => c.Key, c => Math.Min(c.Value, found.GetValueOrDefault(c.Key)?.Count ?? 0));
                    File.WriteAllText(path, Render(committed));
                    committed = Parse(File.ReadAllLines(path));
                }
                sites = found;
                baseline = committed ?? throw new FileNotFoundException(
                    $"{file} is missing; run the tests with {LowerVariable}=1 to write it from the code");
            }
        }

        private Dictionary<(string, string), int> Parse(string[] lines)
        {
            var result = new Dictionary<(string, string), int>();
            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n].Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 3 || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                    throw new FormatException($"{file} line {n + 1}: expected \"<group> <kind> <count>\", got \"{line}\"");
                if (!kinds.Contains(parts[1]))
                    throw new FormatException($"{file} line {n + 1}: unknown kind {parts[1]} (kinds: {string.Join(", ", kinds)})");
                if (value == 0)
                    throw new FormatException($"{file} line {n + 1}: a count of 0 is not written; remove the line");
                if (!result.TryAdd((parts[0], parts[1]), value))
                    throw new FormatException($"{file} line {n + 1}: {parts[0]} {parts[1]} is listed twice");
            }
            return result;
        }

        private string Render(Dictionary<(string Group, string Kind), int> counts)
        {
            var text = new StringBuilder();
            foreach (string line in header.Split('\n'))
                text.Append(line.Length == 0 ? "#" : "# " + line).Append('\n');
            foreach (IGrouping<string, KeyValuePair<(string Group, string Kind), int>> group in counts
                .Where(c => c.Value > 0)
                .GroupBy(c => c.Key.Group)
                .OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                text.Append('\n');
                foreach (KeyValuePair<(string Group, string Kind), int> c in group.OrderBy(c => kinds.ToList().IndexOf(c.Key.Kind)))
                    text.Append(Line(c.Key.Group, c.Key.Kind, c.Value)).Append('\n');
            }
            return text.ToString();
        }

        private static string Line(string group, string kind, int value) => $"{group,-28} {kind,-20} {value}";

        /// <summary>The sites of one (group, kind), one line per place with how many it holds.</summary>
        private static string Describe(List<string> found)
            => string.Join("\n", found.GroupBy(f => f).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => g.Count() == 1 ? "  " + g.Key : $"  {g.Key} x{g.Count()}"));
    }
}
