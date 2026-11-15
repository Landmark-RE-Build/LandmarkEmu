// DefinitionStore.cs: the definitions a server runs with, one snapshot per process (rewrite steps S5 and S7;
// docs/refactor-plan.md, "Static data"). The game systems read it (the world server through its Defs facade); the
// loaders take their sets from it at start-up.

using System.Collections.Concurrent;

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// The current definitions: one source (the files of <see cref="DefinitionsConfig"/>, or the world's definition
    /// tables with <see cref="DefinitionSourceKind.Database"/>), the sets read from it and what is made from them once (a packet body built from a set, see <see cref="Derived{TValue}"/>).
    /// <list type="bullet">
    ///   <item><see cref="Load(DefinitionsConfig)"/> (a server's start-up) reads every kind at once, so a broken file
    ///     stops the start with a message that names it.</item>
    ///   <item><see cref="Open(DefinitionsConfig)"/> only points the store at a source; each kind is read the first
    ///     time it is asked for (the auth server, which needs only the items).</item>
    ///   <item>Without either, the first read opens the default source (the files beside the program). That is what a
    ///     process gets that never runs a start-up, such as the test runner: the same files the server ships.</item>
    /// </list>
    /// A snapshot is never changed after a set is in it; loading or opening again swaps in a new one, so a reader
    /// holding sets of the old one keeps a consistent view. Thread-safe.
    /// </summary>
    public static class DefinitionStore
    {
        /// <summary>One source and what has been read from it.</summary>
        private sealed class Snapshot
        {
            public Snapshot(IDefinitionSource source, ItemDefinitionBlockCache itemBlocks)
            {
                Source = source;
                ItemBlocks = itemBlocks;
            }

            public IDefinitionSource Source { get; }

            public ItemDefinitionBlockCache ItemBlocks { get; }

            public ConcurrentDictionary<string, DefinitionSet> Sets { get; } = new(StringComparer.Ordinal);

            public ConcurrentDictionary<string, object> Derived { get; } = new(StringComparer.Ordinal);

            /// <summary>Guards the first read of a kind and the making of a derived value (each is made once).</summary>
            public object Gate { get; } = new();
        }

        private static readonly object gate = new();
        private static volatile Snapshot current;

        /// <summary>What the store reads ("files …/data/definitions"); opens the default source when none is set.</summary>
        public static string Description => Active.Source.Description;

        /// <summary>
        /// The captured LZ4 blocks of the item definitions that go with the source (<see cref="ItemBlockCacheFile"/>),
        /// or null when it has none (every item then goes out as a literal-only block).
        /// </summary>
        public static ItemDefinitionBlockCache ItemBlocks => Active.ItemBlocks;

        /// <summary>
        /// Reads every kind of the configured source now and makes it the current snapshot. With
        /// <see cref="DefinitionSourceKind.Database"/> the world's definition tables (<paramref name="database"/>) are
        /// first seeded from, or merged with, the definition files (<see cref="DefinitionSeeder"/>), then each of
        /// <paramref name="imports"/> runs (an owner's older edits brought in as patches); the files' source ignores both.
        /// </summary>
        public static void Load(DefinitionsConfig config, IDefinitionRepository database = null, params IDefinitionImport[] imports)
        {
            Snapshot snapshot = OpenSnapshot(config, database, imports);
            foreach (DefinitionSet set in snapshot.Source.LoadAll())
                snapshot.Sets[set.Kind.Kind] = set;
            current = snapshot;
        }

        /// <summary>Makes the configured source current; each kind is read when it is first asked for.</summary>
        public static void Open(DefinitionsConfig config) => current = OpenSnapshot(config);

        /// <summary>Makes <paramref name="source"/> current (kinds read on demand), with its item blocks (null = none).</summary>
        public static void Use(IDefinitionSource source, ItemDefinitionBlockCache itemBlocks)
            => current = new Snapshot(source ?? throw new ArgumentNullException(nameof(source)), itemBlocks);

        /// <summary>The set of the kind whose entries are <typeparamref name="T"/>; throws when the source has none.</summary>
        public static DefinitionSet<T> Current<T>() where T : class
        {
            Snapshot snapshot = Active;
            DefinitionKindInfo kind = snapshot.Source.Kinds.Get<T>();
            if (snapshot.Sets.TryGetValue(kind.Kind, out DefinitionSet set))
                return (DefinitionSet<T>)set;
            lock (snapshot.Gate)
            {
                if (!snapshot.Sets.TryGetValue(kind.Kind, out set))
                    snapshot.Sets[kind.Kind] = set = snapshot.Source.Load(kind);
            }
            return (DefinitionSet<T>)set;
        }

        /// <summary>
        /// A value made from the current sets (a packet body, an index), made once per snapshot under
        /// <paramref name="key"/> and shared: callers must not change it.
        /// </summary>
        public static TValue Derived<TValue>(string key, Func<TValue> make) where TValue : class
        {
            Snapshot snapshot = Active;
            if (snapshot.Derived.TryGetValue(key, out object value))
                return (TValue)value;
            lock (snapshot.Gate)
            {
                if (!snapshot.Derived.TryGetValue(key, out value))
                    snapshot.Derived[key] = value = make() ?? throw new DefinitionException($"Derived definition value '{key}' was made as null.");
            }
            return (TValue)value;
        }

        /// <summary>
        /// The source of a config. <see cref="DefinitionSourceKind.Files"/>: the definition files.
        /// <see cref="DefinitionSourceKind.Database"/>: the world's definition tables (<paramref name="database"/>, which
        /// it then needs), seeded from or merged with the files first (<see cref="DefinitionSeeder"/>); the item blocks
        /// come from the files either way (an edited item has no captured block and goes out as a literal-only block).
        /// </summary>
        public static IDefinitionSource SourceOf(DefinitionsConfig config, out ItemDefinitionBlockCache itemBlocks, IDefinitionRepository database = null,
            params IDefinitionImport[] imports)
        {
            config ??= new DefinitionsConfig();
            string root = config.ResolvedPath();
            var source = new FileDefinitionSource(root);
            itemBlocks = ItemBlockCacheFile.ReadFrom(root);
            switch (config.Source)
            {
                case DefinitionSourceKind.Files:
                    return source;
                case DefinitionSourceKind.Database:
                    if (database == null)
                        throw new DefinitionException("Definitions:Source Database reads the world database's definition tables, which this "
                            + "server has none of (the login server and a world without a world database read the files); set it to Files.");
                    DefinitionSeedReport report = new DefinitionSeeder(database).Run(source, source.ReadManifest()?.BaselineVersion);
                    var notes = new List<string> { $"from {source.Description}: {report}" };
                    foreach (IDefinitionImport import in imports ?? [])
                        if (import?.Import(database, report) is string line)
                            notes.Add(line);
                    return new DatabaseDefinitionSource(database, source.Kinds, string.Join("; ", notes));
                default:
                    throw new DefinitionException($"Definitions:Source {config.Source} is not a source (Files or Database).");
            }
        }

        /// <summary>Whether the current source is the world database's definition tables (else the files).</summary>
        public static bool ReadsDatabase => Active.Source is DatabaseDefinitionSource;

        private static Snapshot OpenSnapshot(DefinitionsConfig config, IDefinitionRepository database = null, IDefinitionImport[] imports = null)
        {
            IDefinitionSource source = SourceOf(config, out ItemDefinitionBlockCache itemBlocks, database, imports ?? []);
            return new Snapshot(source, itemBlocks);
        }

        private static Snapshot Active
        {
            get
            {
                Snapshot snapshot = current;
                if (snapshot != null)
                    return snapshot;
                lock (gate)
                    return current ??= OpenSnapshot(new DefinitionsConfig());
            }
        }
    }
}
