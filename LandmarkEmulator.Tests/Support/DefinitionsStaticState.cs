namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Saves every static field of some server classes and puts them back on <see cref="Dispose"/>: what a definition
    /// golden test (Definitions/DefinitionGoldenTests.cs) needs around the real loaders.
    ///
    /// <para><b>Why a test needs it.</b> The loaders that build the login data (<c>ItemDefinitionManager.Load</c>,
    /// <c>Achievements.Load</c>) fill process-wide tables. On a server they run once at start-up. The tests never run
    /// them otherwise: rule tests define the few items and goals they use themselves and expect nothing else to be
    /// there. A golden test that left 2,900 item definitions or 960 goals behind would change what every later test
    /// sees, and with it the result of a test depending on which one ran first. <see cref="FakeWorld.Reset"/> keeps
    /// such tables on purpose (they are not run-time state), so the golden tests put them back themselves.</para>
    ///
    /// <para><b>How.</b> At construction each static field (not constants) of the given types is read. A field that can
    /// be assigned gets its old reference back. A <c>static readonly</c> field cannot be assigned after start-up, so for
    /// one holding a collection (Dictionary, HashSet, List, ConcurrentDictionary ...) its <i>contents</i> are copied
    /// and restored with Clear and Add. Other read-only fields (a logger, a lock object, a Lazy) are left alone: the
    /// loaders do not change them. Only static fields of the listed classes themselves are covered, so a test lists
    /// every class its loader writes to.</para>
    /// </summary>
    public sealed class DefinitionsStaticState : IDisposable
    {
        private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private readonly List<Action> restore = new();

        public DefinitionsStaticState(params Type[] types)
        {
            foreach (Type type in types)
                foreach (FieldInfo field in type.GetFields(Statics))
                {
                    if (field.IsLiteral)
                        continue;
                    object value = field.GetValue(null);
                    if (!field.IsInitOnly)
                    {
                        restore.Add(() => field.SetValue(null, value));
                        continue;
                    }
                    if (value is IDictionary dictionary)
                    {
                        List<DictionaryEntry> saved = DefinitionsDump.Entries(dictionary);
                        restore.Add(() =>
                        {
                            dictionary.Clear();
                            foreach (DictionaryEntry e in saved)
                                dictionary.Add(e.Key, e.Value);
                        });
                        continue;
                    }
                    if (value is IEnumerable items and not string and not Array
                        && value.GetType().GetMethod("Clear", Type.EmptyTypes) is MethodInfo clear
                        && value.GetType().GetMethods().FirstOrDefault(m => m.Name == "Add" && m.GetParameters().Length == 1) is MethodInfo add)
                    {
                        List<object> saved = items.Cast<object>().ToList();
                        restore.Add(() =>
                        {
                            clear.Invoke(value, null);
                            foreach (object item in saved)
                                add.Invoke(value, new[] { item });
                        });
                    }
                }
        }

        /// <summary>Static fields set by reflection (for a private cache a loader leaves, e.g. a lazily made value).</summary>
        public static void Set(Type type, string field, object value)
            => (type.GetField(field, Statics) ?? throw new MissingFieldException(type.Name, field)).SetValue(null, value);

        /// <summary>
        /// Points the shared configuration (<see cref="SharedConfiguration.Configuration"/>, which game code reads its
        /// settings from) at these values until the returned object is disposed, as the rule tests do (e.g.
        /// WeaponInputRuleTests); an empty set means every setting at its default.
        /// </summary>
        public static IDisposable Settings(Dictionary<string, string> values)
        {
            PropertyInfo shared = typeof(SharedConfiguration).GetProperty(nameof(SharedConfiguration.Configuration))!;
            object previous = shared.GetValue(null);
            shared.GetSetMethod(true)!.Invoke(null, new object[] { new ConfigurationBuilder().AddInMemoryCollection(values).Build() });
            return new Undo(() => shared.GetSetMethod(true)!.Invoke(null, new[] { previous }));
        }

        public void Dispose()
        {
            foreach (Action action in restore)
                action();
        }

        private sealed class Undo : IDisposable
        {
            private Action action;
            public Undo(Action action) => this.action = action;
            public void Dispose()
            {
                action?.Invoke();
                action = null;
            }
        }
    }
}
