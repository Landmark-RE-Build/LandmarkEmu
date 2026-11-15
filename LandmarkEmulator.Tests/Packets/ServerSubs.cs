// ServerSubs.cs: the lanes' allow-lists of real zone subs that neither of the client's tables names
// (LandmarkEmulator.Tests/Data/server-subs/<lane>.tsv; Phase 4 core step 2, docs/packets/recipe.md "Before you start").
// ZoneRegistryTests accepts a new-form model at a sub of a listed family only when the client's id table
// (packet_ids_695.tsv), the 0.695 sub table (client-subs-695.tsv) or one of these rows knows the place;
// tools/refactor/lane_check.py checks that a lane edits only its own file and lists only bases it owns a row of.
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>The rows of every <c>Data/server-subs/&lt;lane&gt;.tsv</c>.</summary>
    public static class ServerSubs
    {
        /// <summary>The folder, repository-relative.</summary>
        public const string Folder = "LandmarkEmulator.Tests/Data/server-subs";

        /// <summary>The header line of every file (the columns).</summary>
        public const string Header = "base\tsub\tdir\tevidence";

        /// <summary>One row: the place (base, sub, direction), the evidence, and where it was read.</summary>
        public sealed record Row(string Lane, ushort Base, uint Sub, Direction Direction, string Evidence, string File, int Line);

        /// <summary>Every row of every file (files in name order), or the first format error.</summary>
        public static IReadOnlyList<Row> All => rows.Value;

        private static readonly Lazy<IReadOnlyList<Row>> rows = new(() => Read(Files()));

        /// <summary>The files of the folder (repository-relative), in name order.</summary>
        public static IEnumerable<string> Files()
        {
            string folder = Repo.PathOf(Folder.Split('/'));
            if (!Directory.Exists(folder))
                return Array.Empty<string>();
            return Directory.EnumerateFiles(folder, "*.tsv").Select(p => Folder + "/" + Path.GetFileName(p))
                .OrderBy(p => p, StringComparer.Ordinal).ToList();
        }

        /// <summary>Reads files; a malformed line throws <see cref="FormatException"/> naming the file and line.</summary>
        public static IReadOnlyList<Row> Read(IEnumerable<string> files)
        {
            var result = new List<Row>();
            foreach (string file in files)
                result.AddRange(Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllText(Repo.PathOf(file.Split('/'))), file));
            return result;
        }

        /// <summary>
        /// One file's rows: <c>base\tsub\tdir\tevidence</c>, base and sub in hex (<c>0xF9</c>, <c>0x10</c>), dir
        /// <c>C&gt;S</c> or <c>S&gt;C</c>, the evidence the server's site that sends or reads it (file and method). Lines
        /// that are empty, start with <c>#</c> or are the header are skipped.
        /// </summary>
        public static IReadOnlyList<Row> Parse(string lane, string text, string file)
        {
            var result = new List<Row>();
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int n = 1; n <= lines.Length; n++)
            {
                string line = lines[n - 1];
                if (line.Length == 0 || line.StartsWith('#') || line == Header)
                    continue;
                string[] c = line.Split('\t');
                if (c.Length != 4 || !Hex(c[0], out uint family) || family > ushort.MaxValue || !Hex(c[1], out uint sub)
                    || c[2] is not ("C>S" or "S>C") || string.IsNullOrWhiteSpace(c[3]))
                    throw new FormatException($"{file} line {n}: expected \"0x<base>\\t0x<sub>\\tC>S|S>C\\t<evidence>\", got \"{line}\"");
                result.Add(new Row(lane, (ushort)family, sub, c[2] == "C>S" ? Direction.ToServer : Direction.ToClient, c[3], file, n));
            }
            return result;
        }

        private static bool Hex(string text, out uint value)
        {
            value = 0;
            return text.StartsWith("0x", StringComparison.Ordinal) && text.Length > 2 && !text[2..].Any(char.IsLower)
                && uint.TryParse(text[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }
    }
}
