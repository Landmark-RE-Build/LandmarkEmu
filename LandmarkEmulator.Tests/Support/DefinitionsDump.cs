using System.Text.Encodings.Web;

namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Turns a static definition table of the server (an array, list or dictionary of records written as C# literals,
    /// e.g. <c>Statuses.Defs</c> or <c>Fireworks.Kinds</c>) into a stable JSON text, for the definition goldens
    /// (Definitions/StaticTableGoldenTests.cs, docs/refactor-plan.md, step S0 of the static-data track).
    ///
    /// <para><b>Why.</b> The rework moves these tables out of the C# source into data files, one table at a time. The
    /// golden recorded from today's literals is what each such step is compared with: the table loaded from the data
    /// file must dump to the same text. A dump therefore has to depend only on the values, never on how the C# happens
    /// to be written, so it is made by reflection with these rules:</para>
    /// <list type="bullet">
    ///   <item>The first line names the table's type in short form (no namespaces, so moving a type to another
    ///     namespace does not change it) and, for a dictionary, its key comparer (case-insensitive lookups are part of a
    ///     table's behaviour).</item>
    ///   <item>Then one row per line, in the collection's own enumeration order (the order is behaviour too: code takes
    ///     the first match): <c>[</c> rows <c>]</c> for a list, <c>{</c> <c>"key": row</c> <c>}</c> for a dictionary. One
    ///     row per line keeps a diff readable: a changed value shows as one changed row.</item>
    ///   <item>An object is written as its instance fields (public and private, base classes included; the hidden field
    ///     behind an auto-property or a record parameter under the property's name), sorted by name with ordinal
    ///     comparison, so reordering a declaration does not change the dump. Computed properties are not called (they
    ///     derive from the fields, and some read game tables). Tuples keep their element order (Item1, Item2, ...).</item>
    ///   <item>Numbers in invariant form: integers as JSON integers, <c>float</c> / <c>double</c> in their shortest
    ///     round-trip form (NaN and infinities as strings), enums by name (a flags value as its comma list), byte arrays
    ///     as upper-case hex, delegates as their delegate type only (the compiler's method names change with unrelated
    ///     edits).</item>
    ///   <item>Text keeps non-ASCII characters as they are (relaxed escaping), so the golden reads like the source.</item>
    /// </list>
    /// </summary>
    public static class DefinitionsDump
    {
        /// <summary>Deepest nesting written; deeper values (only a cycle would get there) are written as a marker.</summary>
        private const int MaxDepth = 24;

        private static readonly JsonWriterOptions Options = new()
        {
            Indented = false,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            SkipValidation = false
        };

        /// <summary>
        /// The dump of one table: a type line, then one row per line (see the class summary).
        /// </summary>
        /// <param name="table">The table's value (a collection; any other value is written on one line).</param>
        /// <param name="declared">The field's declared type (shown on the type line; the runtime type when null).</param>
        /// <param name="tupleNames">The field's tuple element names (<see cref="TupleNames(FieldInfo)"/>); without them
        /// tuple elements are written as Item1, Item2, ...</param>
        /// <param name="skipMembers">Member names left out of every object (e.g. a raw byte copy kept in another golden).</param>
        public static string Table(object table, Type declared = null, IReadOnlyDictionary<Type, string[]> tupleNames = null,
            params string[] skipMembers)
        {
            var text = new StringBuilder();
            text.Append("type: ").Append(ShortName(declared ?? table?.GetType()));
            if (table != null && declared != null && table.GetType() != declared)
                text.Append(" (runtime ").Append(ShortName(table.GetType())).Append(')');
            if (ComparerName(table) is string comparer)
                text.Append(", comparer: ").Append(comparer);
            text.Append('\n');
            return Rows(text, table, new Context(skipMembers, tupleNames));
        }

        /// <summary>
        /// The dump of one table by its values only (the S0 table goldens, Definitions/StaticTableGoldenTests.cs): as
        /// <see cref="Table"/>, but the first line gives the table's shape instead of its C# type, <c>shape: list</c>, or
        /// <c>shape: dictionary, key: &lt;key type&gt;, comparer: &lt;comparer&gt;</c> (the key type and the comparer are
        /// lookup behaviour), or <c>shape: value</c>. So a step S6 move that loads the table into a definition kind of
        /// another element type (a private record replaced by the kind's own) compares the values, which must stay the
        /// same, and not the type's name (Phase 4 core-unblock).
        /// </summary>
        public static string Values(object table, IReadOnlyDictionary<Type, string[]> tupleNames = null, params string[] skipMembers)
        {
            var text = new StringBuilder("shape: ");
            if (table is IDictionary)
            {
                text.Append("dictionary, key: ").Append(ShortName(KeyType(table)));
                text.Append(", comparer: ").Append(ComparerName(table) ?? "none");
            }
            else
                text.Append(table is IEnumerable and not string ? "list" : "value");
            text.Append('\n');
            return Rows(text, table, new Context(skipMembers, tupleNames));
        }

        /// <summary>The key type of a dictionary (its generic IDictionary / IReadOnlyDictionary argument; object if none).</summary>
        private static Type KeyType(object table)
            => table.GetType().GetInterfaces().Append(table.GetType())
                .Where(i => i.IsGenericType && (i.GetGenericTypeDefinition() == typeof(IDictionary<,>)
                    || i.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)))
                .Select(i => i.GetGenericArguments()[0]).FirstOrDefault() ?? typeof(object);

        /// <summary>The rows of a dump after its first line (the class summary has the format).</summary>
        private static string Rows(StringBuilder text, object table, Context context)
        {
            if (table is IDictionary dictionary)
            {
                var keys = new HashSet<string>(StringComparer.Ordinal);
                List<DictionaryEntry> entries = Entries(dictionary);
                bool mixed = MixedKeys(entries);
                text.Append("count: ").Append(entries.Count).Append('\n').Append("{\n");
                for (int i = 0; i < entries.Count; i++)
                {
                    string key = KeyText(entries[i].Key, mixed);
                    if (!keys.Add(key))
                        throw new InvalidOperationException($"two keys of the table dump as '{key}'");
                    text.Append("  ").Append(JsonSerializer.Serialize(key, new JsonSerializerOptions { Encoder = Options.Encoder }))
                        .Append(": ").Append(Compact(entries[i].Value, context));
                    text.Append(i + 1 < entries.Count ? ",\n" : "\n");
                }
                text.Append("}\n");
            }
            else if (table is IEnumerable rows and not string)
            {
                List<object> list = rows.Cast<object>().ToList();
                text.Append("count: ").Append(list.Count).Append('\n').Append("[\n");
                for (int i = 0; i < list.Count; i++)
                    text.Append("  ").Append(Compact(list[i], context)).Append(i + 1 < list.Count ? ",\n" : "\n");
                text.Append("]\n");
            }
            else
            {
                text.Append(Compact(table, context)).Append('\n');
            }
            return text.ToString();
        }

        /// <summary>One value as compact JSON on one line.</summary>
        public static string Compact(object value) => Compact(value, new Context(null, null));

        private static string Compact(object value, Context context)
        {
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, Options))
                Write(writer, value, context, context.TupleNames, 0);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <summary>What one dump carries along: members to leave out, the table field's tuple element names, and the
        /// objects being written (a reference met again inside itself is a cycle).</summary>
        private sealed class Context
        {
            public readonly HashSet<string> Skip;
            public readonly IReadOnlyDictionary<Type, string[]> TupleNames;
            public readonly HashSet<object> Open = new(ReferenceEqualityComparer.Instance);

            public Context(string[] skip, IReadOnlyDictionary<Type, string[]> tupleNames)
            {
                Skip = new HashSet<string>(skip ?? Array.Empty<string>(), StringComparer.Ordinal);
                TupleNames = tupleNames ?? new Dictionary<Type, string[]>();
            }
        }

        /// <param name="names">Tuple element names for the value being written: the table field's for its rows, a member
        /// field's own (<see cref="TupleNames(FieldInfo)"/>) below that member.</param>
        private static void Write(Utf8JsonWriter w, object value, Context context, IReadOnlyDictionary<Type, string[]> names, int depth)
        {
            switch (value)
            {
                case null: w.WriteNullValue(); return;
                case string s: w.WriteStringValue(s); return;
                case bool b: w.WriteBooleanValue(b); return;
                case char c: w.WriteStringValue(c.ToString()); return;
                case Enum e: w.WriteStringValue(e.ToString()); return;
                case byte or sbyte or short or ushort or int:
                    w.WriteNumberValue(Convert.ToInt32(value, CultureInfo.InvariantCulture)); return;
                case uint u: w.WriteNumberValue(u); return;
                case long l: w.WriteNumberValue(l); return;
                case ulong ul: w.WriteNumberValue(ul); return;
                case float f:
                    if (float.IsFinite(f)) w.WriteNumberValue(f); else w.WriteStringValue(f.ToString(CultureInfo.InvariantCulture));
                    return;
                case double d:
                    if (double.IsFinite(d)) w.WriteNumberValue(d); else w.WriteStringValue(d.ToString(CultureInfo.InvariantCulture));
                    return;
                case decimal m: w.WriteNumberValue(m); return;
                case byte[] bytes: w.WriteStringValue(Convert.ToHexString(bytes)); return;
                case Type t: w.WriteStringValue(ShortName(t)); return;
                case Delegate del: w.WriteStringValue("delegate " + ShortName(del.GetType())); return;
                case DateTime dt: w.WriteStringValue(dt.ToString("O", CultureInfo.InvariantCulture)); return;
                case TimeSpan ts: w.WriteStringValue(ts.ToString("c", CultureInfo.InvariantCulture)); return;
            }

            Type type = value.GetType();
            if (depth >= MaxDepth || (!type.IsValueType && !context.Open.Add(value)))
            {
                w.WriteStringValue("(cycle or too deep: " + ShortName(type) + ")");
                return;
            }
            try
            {
                if (value is IDictionary dictionary)
                {
                    List<DictionaryEntry> entries = Entries(dictionary);
                    bool mixed = MixedKeys(entries);
                    w.WriteStartObject();
                    foreach (DictionaryEntry entry in entries)
                    {
                        w.WritePropertyName(KeyText(entry.Key, mixed));
                        Write(w, entry.Value, context, names, depth + 1);
                    }
                    w.WriteEndObject();
                    return;
                }
                if (value is IEnumerable items)
                {
                    w.WriteStartArray();
                    foreach (object item in items)
                        Write(w, item, context, names, depth + 1);
                    w.WriteEndArray();
                    return;
                }
                w.WriteStartObject();
                bool tuple = IsTuple(type);
                foreach ((string name, FieldInfo field) in FieldsOf(type, names))
                {
                    if (context.Skip.Contains(name))
                        continue;
                    w.WritePropertyName(name);
                    // A tuple's elements carry no names of their own: they keep the names of the field the tuple came from.
                    Write(w, field.GetValue(value), context, tuple ? names : TupleNames(field), depth + 1);
                }
                w.WriteEndObject();
            }
            finally
            {
                if (!type.IsValueType)
                    context.Open.Remove(value);
            }
        }

        /// <summary>
        /// The instance fields written for an object, with their shown names: the type's own and its base classes',
        /// public and private, a property's hidden backing field under the property's name. Sorted ordinally by name,
        /// except tuples, whose elements keep their position (Item1 … Item7, Rest) and take the names the C# source
        /// gave them where the table's field declares them (<see cref="TupleNames(FieldInfo)"/>).
        /// </summary>
        private static List<(string Name, FieldInfo Field)> FieldsOf(Type type, IReadOnlyDictionary<Type, string[]> tupleNames)
        {
            var fields = new List<(string, FieldInfo)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (Type t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    string name = f.Name;
                    if (name.StartsWith('<'))
                    {
                        int end = name.IndexOf('>');
                        name = end > 1 ? name[1..end] : name;
                    }
                    // A derived type's field hides a base field of the same name: keep the derived one, mark the other.
                    if (!seen.Add(name))
                        name = ShortName(t) + "." + name;
                    fields.Add((name, f));
                }
            if (!IsTuple(type))
                return fields.OrderBy(f => f.Item1, StringComparer.Ordinal).ToList();
            List<(string Name, FieldInfo Field)> ordered = fields.OrderBy(f => f.Item2.MetadataToken).ToList();
            if (tupleNames.TryGetValue(type, out string[] names))
                for (int i = 0; i < ordered.Count && i < names.Length; i++)
                    if (names[i] != null)
                        ordered[i] = (names[i], ordered[i].Field);
            return ordered;
        }

        private static bool IsTuple(Type type)
            => type.FullName?.StartsWith("System.ValueTuple`", StringComparison.Ordinal) == true
                || type.FullName?.StartsWith("System.Tuple`", StringComparison.Ordinal) == true;

        /// <summary>
        /// The element names a field's declared type gives its value tuples (C# keeps them only as an attribute on the
        /// field, <see cref="System.Runtime.CompilerServices.TupleElementNamesAttribute"/>, listed in a depth-first
        /// pre-order walk of the type), by tuple type: e.g. <c>(uint NameId, string File, ...)[]</c> gives
        /// <c>ValueTuple&lt;UInt32, String, ...&gt;</c> the names NameId, File, ... A tuple type that occurs twice in
        /// the declaration with different names, or one of more than seven elements, keeps Item1, Item2, ...
        /// </summary>
        public static IReadOnlyDictionary<Type, string[]> TupleNames(FieldInfo field)
            => TupleNames(field.FieldType, field.GetCustomAttribute<System.Runtime.CompilerServices.TupleElementNamesAttribute>());

        /// <summary>
        /// As <see cref="TupleNames(FieldInfo)"/> for a property (a test seam over a table field: C# writes the same
        /// attribute on the property, with the names its declaration gives).
        /// </summary>
        public static IReadOnlyDictionary<Type, string[]> TupleNames(PropertyInfo property)
            => TupleNames(property.PropertyType, property.GetCustomAttribute<System.Runtime.CompilerServices.TupleElementNamesAttribute>());

        private static IReadOnlyDictionary<Type, string[]> TupleNames(Type declared, System.Runtime.CompilerServices.TupleElementNamesAttribute attribute)
        {
            var map = new Dictionary<Type, string[]>();
            IList<string> names = attribute?.TransformNames;
            if (names == null)
                return map;
            var conflicted = new HashSet<Type>();
            int at = 0;
            void Walk(Type t)
            {
                if (t.IsArray)
                {
                    Walk(t.GetElementType()!);
                    return;
                }
                if (!t.IsGenericType)
                    return;
                Type[] arguments = t.GetGenericArguments();
                if (t.FullName?.StartsWith("System.ValueTuple`", StringComparison.Ordinal) == true)
                {
                    if (arguments.Length > 7)
                    {
                        // The eighth element nests a further tuple (Rest); no table uses one, so leave all names out.
                        conflicted.Add(t);
                        at = names.Count;
                        return;
                    }
                    string[] mine = Enumerable.Range(at, arguments.Length).Select(i => i < names.Count ? names[i] : null).ToArray();
                    at += arguments.Length;
                    if (map.TryGetValue(t, out string[] earlier) && !earlier.SequenceEqual(mine))
                        conflicted.Add(t);
                    map[t] = mine;
                }
                foreach (Type argument in arguments)
                    Walk(argument);
            }
            Walk(declared);
            foreach (Type t in conflicted)
                map.Remove(t);
            return map;
        }

        /// <summary>
        /// A dictionary key as text: its scalar form (a string as is, numbers invariant, an enum by name). When the keys
        /// of one dictionary are of different types (a <c>Dictionary&lt;object, …&gt;</c> keyed by both a prop id and a
        /// word), each key is prefixed with its type, so <c>2613</c> and <c>"2613"</c> stay apart.
        /// </summary>
        private static string KeyText(object key, bool mixed)
        {
            string text = key switch
            {
                null => "null",
                string s => s,
                Enum e => e.ToString(),
                IFormattable f when key.GetType().IsPrimitive => f.ToString(null, CultureInfo.InvariantCulture),
                _ => Compact(key)
            };
            return mixed ? ShortName(key?.GetType()) + ":" + text : text;
        }

        /// <summary>
        /// A dictionary's entries in its enumeration order, through the non-generic dictionary enumerator (a generic
        /// dictionary's plain enumerator yields KeyValuePair values, which are not DictionaryEntry).
        /// </summary>
        public static List<DictionaryEntry> Entries(IDictionary dictionary)
        {
            var entries = new List<DictionaryEntry>();
            IDictionaryEnumerator e = dictionary.GetEnumerator();
            while (e.MoveNext())
                entries.Add(e.Entry);
            return entries;
        }

        /// <summary>Are a dictionary's keys of more than one runtime type (see <see cref="KeyText"/>)?</summary>
        private static bool MixedKeys(List<DictionaryEntry> entries)
            => entries.Select(e => e.Key?.GetType()).Distinct().Count() > 1;

        /// <summary>A dictionary's key comparer by name (Ordinal, OrdinalIgnoreCase, ..., or "default"); null for other values.</summary>
        private static string ComparerName(object table)
        {
            if (table == null)
                return null;
            PropertyInfo property = table.GetType().GetProperty("Comparer", BindingFlags.Instance | BindingFlags.Public);
            if (property == null || table is not IDictionary)
                return null;
            object comparer = property.GetValue(table);
            foreach ((string name, StringComparer known) in new[]
            {
                ("Ordinal", StringComparer.Ordinal), ("OrdinalIgnoreCase", StringComparer.OrdinalIgnoreCase),
                ("InvariantCulture", StringComparer.InvariantCulture), ("InvariantCultureIgnoreCase", StringComparer.InvariantCultureIgnoreCase)
            })
                if (known.Equals(comparer))
                    return name;
            Type keyType = table.GetType().IsGenericType ? table.GetType().GetGenericArguments()[0] : null;
            if (keyType != null)
            {
                object fallback = typeof(EqualityComparer<>).MakeGenericType(keyType).GetProperty("Default")!.GetValue(null);
                if (Equals(comparer, fallback) || comparer?.GetType().Name.StartsWith("NonRandomized", StringComparison.Ordinal) == true
                    || comparer?.GetType().Name.Contains("Default", StringComparison.Ordinal) == true)
                    return "default";
            }
            return ShortName(comparer?.GetType());
        }

        /// <summary>A type's name without namespaces and with C#-style generic arguments: <c>Dictionary&lt;String, Def&gt;</c>.</summary>
        public static string ShortName(Type type)
        {
            if (type == null)
                return "null";
            if (type.IsArray)
                return ShortName(type.GetElementType()) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
            string name = type.Name;
            int tick = name.IndexOf('`');
            if (tick >= 0)
                name = name[..tick];
            if (type.IsNested && !type.IsGenericParameter)
                name = ShortName(type.DeclaringType!.IsGenericType ? type.DeclaringType.GetGenericTypeDefinition() : type.DeclaringType) + "." + name;
            if (type.IsGenericType)
                name += "<" + string.Join(", ", type.GetGenericArguments().Select(ShortName)) + ">";
            return name;
        }
    }
}
