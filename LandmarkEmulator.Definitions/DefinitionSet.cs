// DefinitionSet.cs: an immutable snapshot of one kind's entries: the ordered list, the key index and the hash
// (docs/refactor-plan.md, "Static data"). A reload builds a new set and swaps it in; a set never changes.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// One kind's entries as loaded: in file order (never re-sorted), indexed by key, with the kind's envelope and the
    /// content hash. The untyped base is what a source returns for a kind found at run time;
    /// <see cref="DefinitionSet{T}"/> is what systems read.
    /// </summary>
    public abstract class DefinitionSet
    {
        private readonly Lazy<string> hash;

        private protected DefinitionSet(DefinitionKindInfo kind, int schemaVersion, JsonElement envelope, int version)
        {
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
            SchemaVersion = schemaVersion;
            if (envelope.ValueKind == JsonValueKind.Undefined)
                envelope = DefinitionJson.EmptyObject;
            if (envelope.ValueKind != JsonValueKind.Object)
                throw new DefinitionException($"Kind '{kind.Kind}': the envelope is a JSON object.");
            Envelope = envelope;
            Version = version;
            hash = new Lazy<string>(() => DefinitionJson.KindHash(Kind, SchemaVersion, Envelope, UntypedEntries));
        }

        /// <summary>The kind.</summary>
        public DefinitionKindInfo Kind { get; }

        /// <summary>The schema version of the entries.</summary>
        public int SchemaVersion { get; }

        /// <summary>The envelope (an empty object when the kind has none).</summary>
        public JsonElement Envelope { get; }

        /// <summary>
        /// The snapshot number: the store gives each load of a kind the next one, so a cache built from a set can tell
        /// it is stale. 1 for a set built directly.
        /// </summary>
        public int Version { get; }

        /// <summary>The content hash (<see cref="DefinitionJson.KindHash"/>), worked out on first use.</summary>
        public string Hash => hash.Value;

        /// <summary>The number of entries.</summary>
        public abstract int Count { get; }

        /// <summary>The keys, in entry order.</summary>
        public abstract IReadOnlyList<string> Keys { get; }

        /// <summary>The entries, in order, untyped.</summary>
        public abstract IEnumerable<object> UntypedEntries { get; }

        /// <summary>The entry with this key, untyped, or null.</summary>
        public abstract object Find(string key);

        /// <summary>The envelope as a typed value.</summary>
        public TEnvelope GetEnvelope<TEnvelope>() => DefinitionJson.Envelope<TEnvelope>(Envelope, Kind.JsonOptions);

        /// <summary>
        /// A set of the kind's entry type from untyped entries (what a source does after reading a kind's files).
        /// </summary>
        public static DefinitionSet Create(DefinitionKindInfo kind, IEnumerable<object> entries, JsonElement envelope = default,
            int version = 1, int? schemaVersion = null)
        {
            Type type = typeof(DefinitionSet<>).MakeGenericType(kind.EntryType);
            try
            {
                return (DefinitionSet)Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null,
                    new object[] { kind, entries.ToList(), envelope, version, schemaVersion ?? kind.Schema }, CultureInfo.InvariantCulture);
            }
            catch (TargetInvocationException e) when (e.InnerException is DefinitionException inner)
            {
                throw inner;
            }
        }

        public override string ToString() => $"{Kind.Kind}: {Count} entries, v{Version}";
    }

    /// <summary>
    /// The typed snapshot of a kind: <see cref="InOrder"/> (also the set itself, as a list), lookups by key, the hash.
    /// Built from entries in order; refuses a null entry, an entry of another type, an empty key and a key that is
    /// already taken (every duplicate is listed). The entry objects are shared, not copied: code that reads a set never
    /// changes an entry.
    /// </summary>
    public sealed class DefinitionSet<T> : DefinitionSet, IReadOnlyList<T> where T : class
    {
        private readonly List<T> entries;
        private readonly List<string> keys;
        private readonly IReadOnlyList<string> readOnlyKeys;
        private readonly Dictionary<string, int> index;

        /// <summary>A set of these entries, in this order.</summary>
        public DefinitionSet(DefinitionKindInfo kind, IEnumerable<T> entries, JsonElement envelope = default, int version = 1)
            : this(kind, entries?.Cast<object>().ToList(), envelope, version, kind?.Schema ?? 0)
        {
        }

        internal DefinitionSet(DefinitionKindInfo kind, List<object> entries, JsonElement envelope, int version, int schemaVersion)
            : base(kind, schemaVersion, envelope, version)
        {
            if (!typeof(T).IsAssignableFrom(kind.EntryType))
                throw new DefinitionException($"Kind '{kind.Kind}' holds {kind.EntryType.Name}, not {typeof(T).Name}.");
            if (entries == null)
                throw new ArgumentNullException(nameof(entries));
            this.entries = new List<T>(entries.Count);
            keys = new List<string>(entries.Count);
            index = new Dictionary<string, int>(entries.Count, StringComparer.Ordinal);
            var duplicates = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] is not T entry || !kind.EntryType.IsInstanceOfType(entries[i]))
                    throw new DefinitionException($"Kind '{kind.Kind}': entry {i} is {(entries[i] == null ? "null" : "a " + entries[i].GetType().Name)}, not a {kind.EntryType.Name}.");
                string key = kind.KeyOf(entry);
                if (!index.TryAdd(key, i))
                    duplicates.Add($"'{key}' (entries {index[key]} and {i})");
                this.entries.Add(entry);
                keys.Add(key);
            }
            if (duplicates.Count > 0)
                throw new DefinitionException($"Kind '{kind.Kind}': duplicate keys: {string.Join(", ", duplicates.Take(20))}{(duplicates.Count > 20 ? ", ..." : "")}.");
            InOrder = this.entries.AsReadOnly();
            readOnlyKeys = keys.AsReadOnly();
        }

        /// <summary>The entries, in file order.</summary>
        public IReadOnlyList<T> InOrder { get; }

        public override int Count => entries.Count;

        public override IReadOnlyList<string> Keys => readOnlyKeys;

        public override IEnumerable<object> UntypedEntries => entries;

        /// <summary>The entry at a position in the order.</summary>
        public T this[int position] => entries[position];

        /// <summary>The entry with this key; throws <see cref="KeyNotFoundException"/> naming the kind when there is none.</summary>
        public T Get(string key)
            => TryGet(key, out T entry) ? entry : throw new KeyNotFoundException($"No '{Kind.Kind}' entry with key '{key}'.");

        /// <summary>The entry with this numeric key ("3040").</summary>
        public T Get(uint key) => Get(key.ToString(CultureInfo.InvariantCulture));

        /// <summary>The entry with this key, if any.</summary>
        public bool TryGet(string key, out T entry)
        {
            if (key != null && index.TryGetValue(key, out int position))
            {
                entry = entries[position];
                return true;
            }
            entry = null;
            return false;
        }

        /// <summary>The entry with this numeric key, if any.</summary>
        public bool TryGet(uint key, out T entry) => TryGet(key.ToString(CultureInfo.InvariantCulture), out entry);

        /// <summary>Whether an entry has this key.</summary>
        public bool Contains(string key) => key != null && index.ContainsKey(key);

        /// <summary>The position of the entry with this key in the order, or -1.</summary>
        public int IndexOf(string key) => key != null && index.TryGetValue(key, out int position) ? position : -1;

        public override object Find(string key) => TryGet(key, out T entry) ? entry : null;

        public IEnumerator<T> GetEnumerator() => entries.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
