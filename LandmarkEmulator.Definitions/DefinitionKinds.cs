// DefinitionKinds.cs: the registry of definition kinds, found by their [DefinitionKind] attribute (no central list),
// and DefinitionKindInfo, what the library knows about one kind.

using System.Text.RegularExpressions;

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// One kind of definition, read from its <see cref="DefinitionKindAttribute"/>: the id, the entry type, how an
    /// entry's key is found, the schema version and the JSON rules that apply to it.
    /// </summary>
    public sealed class DefinitionKindInfo
    {
        private readonly PropertyInfo keyProperty;

        internal DefinitionKindInfo(DefinitionKindAttribute attribute, Type declaringType)
        {
            Kind = attribute.Kind;
            DeclaringType = declaringType;
            EntryType = attribute.Entry ?? declaringType;
            EnvelopeType = attribute.Envelope;
            Schema = attribute.Schema;
            Order = attribute.Order;
            AllowNonFinite = attribute.AllowNonFinite;
            KeyPropertyName = attribute.Key;

            string where = $"[DefinitionKind(\"{Kind}\")] on {declaringType.FullName}";
            if (Kind == null || !DefinitionKinds.KindIdPattern.IsMatch(Kind))
                throw new DefinitionException($"{where}: the kind id must be kebab-case (lower-case letters and digits, words joined by '-').");
            if (Schema < 1)
                throw new DefinitionException($"{where}: Schema must be 1 or more.");
            if (!EntryType.IsClass || EntryType.IsAbstract)
                throw new DefinitionException($"{where}: the entry type {EntryType.FullName} must be a concrete class.");
            if (EntryType.GetConstructor(Type.EmptyTypes) == null)
                throw new DefinitionException($"{where}: the entry type {EntryType.FullName} needs a public parameterless constructor.");
            if (EnvelopeType != null && (!EnvelopeType.IsClass || EnvelopeType.IsAbstract || EnvelopeType.GetConstructor(Type.EmptyTypes) == null))
                throw new DefinitionException($"{where}: the envelope type {EnvelopeType.FullName} must be a concrete class with a public parameterless constructor.");
            if (KeyPropertyName != null)
            {
                keyProperty = EntryType.GetProperty(KeyPropertyName, BindingFlags.Public | BindingFlags.Instance);
                if (keyProperty == null || keyProperty.GetMethod == null)
                    throw new DefinitionException($"{where}: Key names '{KeyPropertyName}', which is not a public readable property of {EntryType.FullName}.");
            }
            else if (!typeof(IDefinition).IsAssignableFrom(EntryType))
                throw new DefinitionException($"{where}: no key. Name the key property (Key = nameof(Id)) or implement IDefinition on {EntryType.FullName}.");
        }

        /// <summary>The kind id (<c>items</c>).</summary>
        public string Kind { get; }

        /// <summary>The type carrying the attribute (the entry type itself, or the declaring class of a wire record).</summary>
        public Type DeclaringType { get; }

        /// <summary>The type of one entry.</summary>
        public Type EntryType { get; }

        /// <summary>The envelope's type, or null when the kind has no envelope.</summary>
        public Type EnvelopeType { get; }

        /// <summary>The schema version the code reads.</summary>
        public int Schema { get; }

        /// <summary>How the entry order is used.</summary>
        public OrderMode Order { get; }

        /// <summary>Whether NaN / infinite floats are allowed in this kind.</summary>
        public bool AllowNonFinite { get; }

        /// <summary>The key property's name, or null when the entry type implements <see cref="IDefinition"/>.</summary>
        public string KeyPropertyName { get; }

        /// <summary>The serializer options for this kind's entries (<see cref="DefinitionJson.OptionsFor"/>).</summary>
        public JsonSerializerOptions JsonOptions => DefinitionJson.OptionsFor(AllowNonFinite);

        /// <summary>
        /// The key of an entry: the key property's value (numbers and enums in invariant form) or
        /// <see cref="IDefinition.Key"/>. Throws for a null / empty key.
        /// </summary>
        public string KeyOf(object entry)
        {
            if (entry == null)
                throw new DefinitionException($"Kind '{Kind}': a null entry has no key.");
            object value = keyProperty != null ? keyProperty.GetValue(entry) : ((IDefinition)entry).Key;
            string key = value switch
            {
                null => null,
                string s => s,
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString(),
            };
            if (string.IsNullOrEmpty(key))
                throw new DefinitionException($"Kind '{Kind}': an entry of type {entry.GetType().Name} has an empty key.");
            return key;
        }

        public override string ToString() => $"{Kind} ({EntryType.Name}, schema {Schema})";
    }

    /// <summary>
    /// A set of definition kinds, found by scanning types for <see cref="DefinitionKindAttribute"/>.
    /// <see cref="Default"/> is every kind declared in this project (its <c>Kinds/</c> folder); tests build their own
    /// with <see cref="Of"/>. Kind ids and entry types are unique within a set (<c>Current&lt;T&gt;()</c>-style
    /// lookups go by entry type).
    /// </summary>
    public sealed class DefinitionKinds : IEnumerable<DefinitionKindInfo>
    {
        /// <summary>A kind id: kebab-case words of lower-case letters and digits.</summary>
        internal static readonly Regex KindIdPattern = new("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant);

        private static readonly Lazy<DefinitionKinds> defaultKinds = new(() => Scan(DefinitionsAssembly.Assembly));

        private readonly Dictionary<string, DefinitionKindInfo> byKind;
        private readonly Dictionary<Type, DefinitionKindInfo> byEntryType;
        private readonly List<DefinitionKindInfo> ordered;

        private DefinitionKinds(IEnumerable<DefinitionKindInfo> kinds)
        {
            byKind = new Dictionary<string, DefinitionKindInfo>(StringComparer.Ordinal);
            byEntryType = new Dictionary<Type, DefinitionKindInfo>();
            foreach (DefinitionKindInfo kind in kinds)
            {
                if (byKind.TryGetValue(kind.Kind, out DefinitionKindInfo other))
                    throw new DefinitionException($"Kind '{kind.Kind}' is declared twice: on {other.DeclaringType.FullName} and on {kind.DeclaringType.FullName}.");
                if (byEntryType.TryGetValue(kind.EntryType, out other))
                    throw new DefinitionException($"{kind.EntryType.FullName} is the entry type of two kinds: '{other.Kind}' and '{kind.Kind}'.");
                byKind.Add(kind.Kind, kind);
                byEntryType.Add(kind.EntryType, kind);
            }
            ordered = byKind.Values.OrderBy(k => k.Kind, StringComparer.Ordinal).ToList();
        }

        /// <summary>Every kind declared in <c>LandmarkEmulator.Definitions</c> (scanned once).</summary>
        public static DefinitionKinds Default => defaultKinds.Value;

        /// <summary>The kinds declared by any type of these assemblies.</summary>
        public static DefinitionKinds Scan(params Assembly[] assemblies)
            => Of(assemblies.SelectMany(LoadableTypes).ToArray());

        /// <summary>The kinds declared on these types (types without the attribute are skipped).</summary>
        public static DefinitionKinds Of(params Type[] types)
        {
            var kinds = new List<DefinitionKindInfo>();
            foreach (Type type in types)
                if (type.GetCustomAttribute<DefinitionKindAttribute>(inherit: false) is DefinitionKindAttribute attribute)
                    kinds.Add(new DefinitionKindInfo(attribute, type));
            return new DefinitionKinds(kinds);
        }

        private static IEnumerable<Type> LoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null);
            }
        }

        /// <summary>The number of kinds.</summary>
        public int Count => ordered.Count;

        /// <summary>The kind with this id, or null.</summary>
        public DefinitionKindInfo Find(string kind) => kind != null && byKind.TryGetValue(kind, out DefinitionKindInfo k) ? k : null;

        /// <summary>The kind with this id; throws when there is none.</summary>
        public DefinitionKindInfo Get(string kind)
            => Find(kind) ?? throw new DefinitionException($"No definition kind '{kind}' is declared.");

        /// <summary>The kind whose entries are of type <paramref name="entryType"/>; throws when there is none.</summary>
        public DefinitionKindInfo Get(Type entryType)
            => byEntryType.TryGetValue(entryType, out DefinitionKindInfo k) ? k
                : throw new DefinitionException($"{entryType.FullName} is not the entry type of any declared definition kind.");

        /// <summary>The kind whose entries are of type <typeparamref name="T"/>.</summary>
        public DefinitionKindInfo Get<T>() => Get(typeof(T));

        /// <summary>The kinds, ordered by id.</summary>
        public IEnumerator<DefinitionKindInfo> GetEnumerator() => ordered.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
