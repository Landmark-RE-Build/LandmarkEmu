// PacketOwners.cs: the packet-owner rows of the rework as the tests read them (rewrite step W0.8; docs/refactor-plan.md
// "The lanes"): tools/refactor/packet-owners.tsv plus the rows each lane added itself in
// tools/refactor/packet-owners.d/<lane>.tsv (Phase 4 core-unblock). tools/refactor/lane_check.py reads the same files
// and checks their rules; this only parses them, for LanesTests and the handler-table golden.
namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>The rows of <c>tools/refactor/packet-owners.tsv</c> and of every <c>packet-owners.d/&lt;lane&gt;.tsv</c>.</summary>
    public static class PacketOwners
    {
        /// <summary>The main table, repository-relative.</summary>
        public const string MainFile = "tools/refactor/packet-owners.tsv";

        /// <summary>The folder of the lanes' own rows, repository-relative.</summary>
        public const string LaneFolder = "tools/refactor/packet-owners.d";

        /// <summary>One row: its eight columns and the file it came from (repository-relative).</summary>
        public sealed record Row(string[] Columns, string File)
        {
            public string Base => Columns[0];
            public string Family => Columns[1];
            public string Sub => Columns[2];
            public string Direction => Columns[4];
            public string Owner => Columns[5];
        }

        private static readonly Lazy<IReadOnlyList<Row>> rows = new(Load);

        /// <summary>Every row: the main table's first, then each lane file's (files in name order).</summary>
        public static IReadOnlyList<Row> All => rows.Value;

        /// <summary>
        /// The lane that owns a packet (rewrite step H7b, for the client coverage list): the row of its (base, sub) in any
        /// direction, else its family row (sub <c>*</c>), else <c>core</c>; <paramref name="sub"/> null: the family row's.
        /// The same rule as the handler-table golden's slices.
        /// </summary>
        public static string LaneOf(ushort family, long? sub)
        {
            string own = null, exact = null;   // a later row wins, as in the handler-table golden's reading
            foreach (Row row in All)
            {
                if (Convert.ToUInt32(row.Base, 16) != family)
                    continue;
                if (sub != null && row.Sub != "*" && row.Sub != "-" && Convert.ToInt64(row.Sub, 16) == sub)
                    exact = row.Owner;
                if (row.Sub == "*")
                    own = row.Owner;
            }
            return exact ?? own ?? "core";
        }

        /// <summary>The files read: the main table, then the lane files.</summary>
        public static IEnumerable<string> Files()
        {
            yield return MainFile;
            string folder = Repo.PathOf(LaneFolder.Split('/'));
            if (Directory.Exists(folder))
                foreach (string path in Directory.EnumerateFiles(folder, "*.tsv").OrderBy(p => p, StringComparer.Ordinal))
                    yield return LaneFolder + "/" + Path.GetFileName(path);
        }

        private static IReadOnlyList<Row> Load()
        {
            var result = new List<Row>();
            foreach (string file in Files())
                foreach (string line in File.ReadAllText(Repo.PathOf(file.Split('/'))).Replace("\r\n", "\n").Split('\n'))
                {
                    if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("base\t", StringComparison.Ordinal))
                        continue;
                    result.Add(new Row(line.Split('\t'), file));
                }
            return result;
        }
    }
}
