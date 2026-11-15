// ClientTable.cs: the typed reader of the client's own '^'-separated tables (tier B of docs/refactor-plan.md, "Static
// data"): rows of a row type, columns matched by header name, numbers in invariant culture. It is to replace the two
// readers there are today, the typed table loader (columns by position) and the untyped row reader (columns by index).

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// A client table read as rows of <typeparamref name="T"/>, in file order.
    /// <list type="bullet">
    ///   <item>Line 1 is the header (<see cref="ClientTableHeader"/>). After it, empty lines and lines starting with
    ///     <c>#</c> are skipped; every other line is one row, cells separated by <c>^</c>.</item>
    ///   <item>Every public settable property of <typeparamref name="T"/> reads the column of its name in upper snake
    ///     case, or the one its <see cref="ClientColumnAttribute"/> names; <see cref="ClientColumnIgnoreAttribute"/>
    ///     skips one. A column missing from the header is an error unless the attribute says <c>Optional</c>, so a
    ///     renamed column never reads as zeros.</item>
    ///   <item>Types: string (as is), bool (an integer, non-zero = true), the integer types, float / double (invariant
    ///     culture: "2.8" is 2.8 on every machine), enums (their integer value) and nullable forms of these (an empty
    ///     cell is null).</item>
    ///   <item>Strict by default: a cell that does not parse, or a row too short for a mapped column, is an error naming
    ///     the file, line and column. <see cref="ClientTableAttribute.Lenient"/> gives the default instead.</item>
    /// </list>
    /// </summary>
    public sealed class ClientTable<T> where T : class, new()
    {
        /// <summary>One mapped property: its column name, whether it may be missing, and its parser.</summary>
        private sealed record Column(PropertyInfo Property, string Name, bool Optional, Func<string, (bool Ok, object Value)> Parse);

        private static readonly ClientTableAttribute TableAttribute = typeof(T).GetCustomAttribute<ClientTableAttribute>(inherit: false);
        private static readonly Lazy<List<Column>> Mapped = new(MapColumns);

        private readonly List<T> rows;
        private readonly Lazy<Dictionary<ulong, T>> byKey;

        private ClientTable(string fileName, ClientTableHeader header, List<T> rows)
        {
            FileName = fileName;
            Header = header;
            this.rows = rows;
            Rows = rows.AsReadOnly();
            byKey = new Lazy<Dictionary<ulong, T>>(BuildKeyIndex);
        }

        /// <summary>The file the rows came from (null for text parsed directly).</summary>
        public string FileName { get; }

        /// <summary>The header.</summary>
        public ClientTableHeader Header { get; }

        /// <summary>The rows, in file order.</summary>
        public IReadOnlyList<T> Rows { get; }

        /// <summary>The number of rows.</summary>
        public int Count => rows.Count;

        /// <summary>The file name of <typeparamref name="T"/>'s <see cref="ClientTableAttribute"/>.</summary>
        public static string DeclaredFileName => TableAttribute?.FileName
            ?? throw new ClientTableException($"{typeof(T).Name} has no [ClientTable(\"File.txt\")] attribute.");

        /// <summary>The row with this key (the <see cref="ClientTableAttribute.Key"/> property; the first such row), or null.</summary>
        public T Get(ulong key) => byKey.Value.TryGetValue(key, out T row) ? row : null;

        /// <summary>The row with this key, if any.</summary>
        public bool TryGet(ulong key, out T row) => byKey.Value.TryGetValue(key, out row);

        /// <summary>Reads <see cref="DeclaredFileName"/> from a game data folder.</summary>
        public static ClientTable<T> Load(string folder) => Load(folder, DeclaredFileName);

        /// <summary>Reads a table file from a folder.</summary>
        public static ClientTable<T> Load(string folder, string fileName)
        {
            string path = Path.Combine(folder, fileName);
            if (!File.Exists(path))
                throw new ClientTableException($"Client table {fileName} not found at {path}.");
            using StreamReader reader = File.OpenText(path);
            return Parse(reader, fileName);
        }

        /// <summary>Parses table text.</summary>
        public static ClientTable<T> Parse(string text, string fileName = null) => Parse(new StringReader(text), fileName);

        /// <summary>Parses a table from a reader.</summary>
        public static ClientTable<T> Parse(TextReader reader, string fileName = null)
        {
            string name = fileName ?? TableAttribute?.FileName ?? typeof(T).Name;
            ClientTableHeader header = ClientTableHeader.Parse(reader.ReadLine(), name);
            bool lenient = TableAttribute?.Lenient ?? false;

            var columns = new List<(Column Column, int Index)>();
            var missing = new List<string>();
            foreach (Column column in Mapped.Value)
            {
                int index;
                try
                {
                    index = header.IndexOf(column.Name);
                }
                catch (ClientTableException e)
                {
                    throw new ClientTableException($"{name}: {typeof(T).Name}.{column.Property.Name}: {e.Message}", e);
                }
                if (index >= 0)
                    columns.Add((column, index));
                else if (!column.Optional)
                    missing.Add($"{column.Name} ({typeof(T).Name}.{column.Property.Name})");
            }
            if (missing.Count > 0)
                throw new ClientTableException($"{name}: the header has no column {string.Join(", ", missing)}.");

            var rows = new List<T>();
            int lineNumber = 1;
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;
                if (line.Length == 0 || line[0] == '#')
                    continue;
                string[] cells = line.Split('^');
                var row = new T();
                foreach ((Column column, int index) in columns)
                {
                    if (index >= cells.Length)
                    {
                        if (lenient)
                            continue;
                        throw new ClientTableException($"{name} line {lineNumber}: no cell for column {column.Name} (the row has {cells.Length}).");
                    }
                    (bool ok, object value) = column.Parse(cells[index]);
                    if (ok)
                        column.Property.SetValue(row, value);
                    else if (!lenient)
                        throw new ClientTableException($"{name} line {lineNumber}, column {column.Name}: '{cells[index]}' is not a {Describe(column.Property.PropertyType)}.");
                }
                rows.Add(row);
            }
            return new ClientTable<T>(fileName, header, rows);
        }

        private Dictionary<ulong, T> BuildKeyIndex()
        {
            string keyName = TableAttribute?.Key
                ?? throw new ClientTableException($"{typeof(T).Name}: no Key in its [ClientTable] attribute, so rows cannot be looked up by key.");
            PropertyInfo key = typeof(T).GetProperty(keyName, BindingFlags.Public | BindingFlags.Instance)
                ?? throw new ClientTableException($"{typeof(T).Name}: Key names '{keyName}', which is not a public property.");
            var index = new Dictionary<ulong, T>();
            foreach (T row in rows)
                index.TryAdd(Convert.ToUInt64(key.GetValue(row), CultureInfo.InvariantCulture), row);
            return index;
        }

        private static List<Column> MapColumns()
        {
            var columns = new List<Column>();
            foreach (PropertyInfo property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.SetMethod == null || !property.SetMethod.IsPublic || property.GetIndexParameters().Length > 0
                    || property.IsDefined(typeof(ClientColumnIgnoreAttribute), inherit: true))
                    continue;
                ClientColumnAttribute attribute = property.GetCustomAttribute<ClientColumnAttribute>(inherit: true);
                columns.Add(new Column(property, attribute?.Name ?? ClientTableNames.ToColumnName(property.Name), attribute?.Optional ?? false,
                    ParserFor(property.PropertyType, $"{typeof(T).Name}.{property.Name}")));
            }
            return columns;
        }

        private static Func<string, (bool, object)> ParserFor(Type type, string where)
        {
            Type underlying = Nullable.GetUnderlyingType(type);
            if (underlying != null)
            {
                Func<string, (bool, object)> inner = ParserFor(underlying, where);
                return s => s.Length == 0 ? (true, null) : inner(s);
            }
            if (type == typeof(string))
                return s => (true, s);
            if (type.IsEnum)
            {
                Func<string, (bool, object)> number = ParserFor(Enum.GetUnderlyingType(type), where);
                return s => number(s) is (true, object v) ? (true, Enum.ToObject(type, v)) : (false, null);
            }
            CultureInfo invariant = CultureInfo.InvariantCulture;
            const NumberStyles integer = NumberStyles.Integer;
            const NumberStyles real = NumberStyles.Float;
            return Type.GetTypeCode(type) switch
            {
                TypeCode.Boolean => s => byte.TryParse(s, integer, invariant, out byte v) ? (true, v != 0) : (false, null),
                TypeCode.Byte => s => byte.TryParse(s, integer, invariant, out byte v) ? (true, v) : (false, null),
                TypeCode.SByte => s => sbyte.TryParse(s, integer, invariant, out sbyte v) ? (true, v) : (false, null),
                TypeCode.Int16 => s => short.TryParse(s, integer, invariant, out short v) ? (true, v) : (false, null),
                TypeCode.UInt16 => s => ushort.TryParse(s, integer, invariant, out ushort v) ? (true, v) : (false, null),
                TypeCode.Int32 => s => int.TryParse(s, integer, invariant, out int v) ? (true, v) : (false, null),
                TypeCode.UInt32 => s => uint.TryParse(s, integer, invariant, out uint v) ? (true, v) : (false, null),
                TypeCode.Int64 => s => long.TryParse(s, integer, invariant, out long v) ? (true, v) : (false, null),
                TypeCode.UInt64 => s => ulong.TryParse(s, integer, invariant, out ulong v) ? (true, v) : (false, null),
                TypeCode.Single => s => float.TryParse(s, real, invariant, out float v) ? (true, v) : (false, null),
                TypeCode.Double => s => double.TryParse(s, real, invariant, out double v) ? (true, v) : (false, null),
                _ => throw new ClientTableException($"{where}: a client table column cannot be read as {type.Name}."),
            };
        }

        private static string Describe(Type type)
        {
            Type underlying = Nullable.GetUnderlyingType(type);
            return underlying != null ? Describe(underlying) + " (or empty)" : type == typeof(bool) ? "0/1 flag" : type.Name;
        }
    }

    /// <summary>The column naming rule of <see cref="ClientTable{T}"/> (a property name → its header column).</summary>
    public static class ClientTableNames
    {
        /// <summary>
        /// Upper snake case: '_' before an upper-case letter that follows a lower-case letter or a digit, and before
        /// the last capital of a run that a lower-case letter follows (<c>NPCId</c> → <c>NPC_ID</c>); never before a
        /// digit (<c>Param1</c> → <c>PARAM1</c>).
        /// </summary>
        public static string ToColumnName(string property)
        {
            var name = new StringBuilder(property.Length + 8);
            for (int i = 0; i < property.Length; i++)
            {
                char c = property[i];
                if (i > 0 && char.IsUpper(c))
                {
                    char previous = property[i - 1];
                    bool nextIsLower = i + 1 < property.Length && char.IsLower(property[i + 1]);
                    if (char.IsLower(previous) || char.IsDigit(previous) || (char.IsUpper(previous) && nextIsLower))
                        name.Append('_');
                }
                name.Append(char.ToUpperInvariant(c));
            }
            return name.ToString();
        }
    }
}
