// KeyedClientTable.cs: a client table read through ClientTable<T> and looked up by its key the way the old typed table
// loader (Shared/GameTable/GameTable<T>) does, so a caller of GameTableManager can move to ClientTable<T> without a
// change of behaviour (step S10 of docs/refactor-plan.md, "Static data"; Phase 4 core-unblock).
namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// The rows of a <see cref="ClientTable{T}"/> by their key (the <see cref="ClientTableAttribute.Key"/> property), with
    /// the members of the old <c>GameTable&lt;T&gt;</c>: <see cref="Entries"/> (the first row of each key, in file order: a
    /// repeated key keeps its first row and the later ones are not entries), <see cref="GetEntry"/>,
    /// <see cref="RecordCount"/> and <see cref="MaxId"/>. A row type whose attribute names no key is keyed by the row's
    /// place, 1 for the first row (the old loader's tables without an id column, <c>[GameData(file, false)]</c>:
    /// BlackListEntries.txt), so every row is an entry.
    /// </summary>
    public sealed class KeyedClientTable<T> where T : class, new()
    {
        private static readonly PropertyInfo Key = KeyProperty();
        private readonly Dictionary<ulong, T> entries = new();

        /// <summary>The table's rows by key.</summary>
        public KeyedClientTable(ClientTable<T> table) : this(table.Rows) => Table = table;

        /// <summary>Rows made in code (a test's stand-in table): keyed the same way.</summary>
        public KeyedClientTable(IEnumerable<T> rows)
        {
            ulong place = 0;
            foreach (T row in rows)
                entries.TryAdd(Key == null ? ++place : Convert.ToUInt64(Key.GetValue(row), CultureInfo.InvariantCulture), row);
        }

        /// <summary>The table as read, every row in file order (null for rows made in code).</summary>
        public ClientTable<T> Table { get; }

        /// <summary>The first row of each key, in file order (a new list on every call, as GameTable's).</summary>
        public IEnumerable<T> Entries => entries.Values.ToList();

        /// <summary>The number of keys.</summary>
        public int RecordCount => entries.Count;

        /// <summary>The highest key (the files are not sorted by id), 0 for an empty table.</summary>
        public ulong MaxId => entries.Count == 0 ? 0 : entries.Keys.Max();

        /// <summary>The row with this key, or null.</summary>
        public T GetEntry(ulong id) => entries.TryGetValue(id, out T row) ? row : null;

        /// <summary>Reads <typeparamref name="T"/>'s declared file from a game data folder (strict: a missing file, a missing
        /// column or a bad cell throws, as the old loader stopped the server's start).</summary>
        public static KeyedClientTable<T> Load(string folder) => new(ClientTable<T>.Load(folder));

        /// <summary>The key property, or null for a row type keyed by place (its attribute names no key).</summary>
        private static PropertyInfo KeyProperty()
        {
            ClientTableAttribute attribute = typeof(T).GetCustomAttribute<ClientTableAttribute>()
                ?? throw new ClientTableException($"{typeof(T).Name}: no [ClientTable] attribute.");
            string name = attribute.Key;
            if (name == null)
                return null;
            return typeof(T).GetProperty(name, BindingFlags.Public | BindingFlags.Instance)
                ?? throw new ClientTableException($"{typeof(T).Name}: Key names '{name}', which is not a public property.");
        }
    }
}
