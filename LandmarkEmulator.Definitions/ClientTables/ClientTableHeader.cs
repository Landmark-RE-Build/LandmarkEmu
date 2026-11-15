// ClientTableHeader.cs: the header row of a client table ("#*ID^SORT_ORDER^ITEM_DEFINITION_ID^...^"), the column
// names ClientTable<T> maps properties to.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// The column names of a client table, from its first line. The line starts with <c>#</c>; columns are separated
    /// by <c>^</c> (the line usually ends with one, which adds no column); a <c>*</c> in front of a name marks the key
    /// column (<c>#*ID^...</c>, <c>#TYPE_NAME^*ID^...</c>). Some tables qualify names with a table prefix
    /// (<c>ABILITY_EX.NAME_ID</c>); such a column is found by its full name, or by the part after the last '.' when
    /// that part names exactly one column.
    /// </summary>
    public sealed class ClientTableHeader
    {
        private readonly Dictionary<string, int> byName = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<int>> byShortName = new(StringComparer.Ordinal);

        private ClientTableHeader(List<string> columns, int keyColumn)
        {
            Columns = columns.AsReadOnly();
            KeyColumn = keyColumn;
            for (int i = 0; i < columns.Count; i++)
            {
                if (columns[i].Length == 0)
                    continue;
                byName.TryAdd(columns[i], i);
                string shortName = columns[i][(columns[i].LastIndexOf('.') + 1)..];
                if (!byShortName.TryGetValue(shortName, out List<int> list))
                    byShortName[shortName] = list = new List<int>();
                list.Add(i);
            }
        }

        /// <summary>The column names in order ("" for an unnamed column), without the '#' and '*' marks.</summary>
        public IReadOnlyList<string> Columns { get; }

        /// <summary>The index of the column marked '*', or -1.</summary>
        public int KeyColumn { get; }

        /// <summary>
        /// The index of a column: by full name, else by the part after the last '.' when only one column has it.
        /// -1 when there is no such column; throws when the short name is ambiguous.
        /// </summary>
        public int IndexOf(string name)
        {
            if (byName.TryGetValue(name, out int index))
                return index;
            if (!byShortName.TryGetValue(name, out List<int> matches))
                return -1;
            if (matches.Count > 1)
                throw new ClientTableException($"Column '{name}' is ambiguous: {string.Join(", ", matches.Select(i => Columns[i]))}; name it in full.");
            return matches[0];
        }

        /// <summary>Parses a header line. Throws when it does not start with '#'.</summary>
        public static ClientTableHeader Parse(string line, string fileName = null)
        {
            if (line == null || !line.StartsWith('#'))
                throw new ClientTableException($"{fileName ?? "client table"}: the first line is not a header ('#COLUMN^COLUMN^...').");
            string[] parts = line[1..].Split('^');
            int count = parts.Length;
            while (count > 0 && parts[count - 1].Trim().Length == 0)
                count--;
            var columns = new List<string>(count);
            int key = -1;
            for (int i = 0; i < count; i++)
            {
                string name = parts[i].Trim();
                if (name.StartsWith('*'))
                {
                    if (key < 0)
                        key = i;
                    name = name[1..].Trim();
                }
                columns.Add(name);
            }
            return new ClientTableHeader(columns, key);
        }
    }
}
