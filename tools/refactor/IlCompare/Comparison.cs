// Comparison: pairs the assemblies of the two builds, renders every method / type of both sides into text entries
// and compares them by key.
//
// Entry kinds (all keyed "[Assembly] Type::member"):
//   Method    one per method definition (".ctor" and ".cctor" included), key "Type::Name`n(params) : ret". Lines:
//             flags, generic parameters + constraints, parameter names / flags / defaults, the attributes of the
//             method, its return value and parameters, then the body (MethodRenderer).
//   Shape     one per type ("Type::<type>"): type flags, base type, interfaces, generic parameters + constraints, the
//             type's attributes, layout, the field list (field flags, type, name, constant value, RVA data hash,
//             attributes), the property definitions and the event definitions (signature, flags, accessor mapping,
//             attributes). With --ignore-order the interfaces, fields, properties, events and attributes are sorted,
//             except the instance fields of a type with sequential / explicit layout (structs): their order is the
//             memory layout, so it is always compared.
//   Order     only without --ignore-order (or for the types named by --keep-order), one per user-written type
//             ("Type::<order>"): the declaration order of its user-written fields, methods, properties and events,
//             which is the order reflection returns them in (GetFields / GetMethods / GetProperties / GetEvents).
//             Compiler-generated types have no order entry and their shape is always sorted (their member order follows
//             compilation order and is never meaningful).
//   Assembly  one per assembly ("<assembly>::<metadata>"): the assembly definition, assembly and module attributes.
//   Resource  one per manifest resource ("<resources>::<name>"): visibility, location, size + SHA-256.
// Types are compared through their entries, so nested and compiler-generated types are covered automatically.

using System.Reflection;
using System.Reflection.Metadata;

namespace IlCompare;

internal sealed class CompareOptions
{
    public List<(string Old, string New)> Map { get; } = new();
    public bool IgnoreOrder { get; set; }
    public bool BodiesOnly { get; set; }
    public bool Pool { get; set; }
    /// <summary>--resource-diff: the report prints a line diff of every changed text resource.</summary>
    public bool ResourceDiff { get; set; }
    /// <summary>
    /// --keep-order: type name prefixes (base-side names after --map, i.e. the new names) whose member order is still
    /// compared under --ignore-order (types read by reflection in declaration order, see the README).
    /// </summary>
    public List<string> KeepOrder { get; } = new();

    /// <summary>Does member order count for this (mapped) type name?</summary>
    public bool OrderCounts(string typeKey) => !IgnoreOrder || KeepOrder.Any(p =>
        typeKey.StartsWith(p, StringComparison.Ordinal) && (typeKey.Length == p.Length || typeKey[p.Length] is '.' or '/' or '`'));
}

/// <summary>One assembly file (or in-memory image) of one side.</summary>
internal sealed record AssemblyImage(string Name, string Origin, byte[] Bytes);

internal enum EntryKind { Method, Shape, Order, Assembly, Resource }

internal sealed class Entry
{
    public required EntryKind Kind { get; init; }
    public required string Assembly { get; init; }
    public required string TypeKey { get; init; }
    public required string MemberKey { get; init; }
    public required List<string> Lines { get; init; }
    /// <summary>Resource entries: the content as text when it is UTF-8 text (for --resource-diff), else null.</summary>
    public string? Text { get; init; }
}

internal sealed class Difference
{
    public required string Key { get; init; }
    public required EntryKind Kind { get; init; }
    public required int Index { get; init; }          // first differing line
    public required List<string> Base { get; init; }
    public required List<string> New { get; init; }
    public string? BaseText { get; init; }
    public string? NewText { get; init; }
}

internal sealed class CompareResult
{
    public int MethodsCompared, MethodsIdentical, MethodsChanged, MethodsOnlyInBase, MethodsOnlyInNew;
    public int TypesCompared, TypesChanged, TypesOnlyInBase, TypesOnlyInNew;
    public int OrderCompared, OrderChanged;
    /// <summary>Assembly metadata entries and resources.</summary>
    public int MetadataCompared, MetadataChanged, MetadataOnlyInBase, MetadataOnlyInNew;
    public List<Difference> Changed { get; } = new();
    public List<string> OnlyInBase { get; } = new();
    public List<string> OnlyInNew { get; } = new();
    public List<string> AssembliesOnlyInBase { get; } = new();
    public List<string> AssembliesOnlyInNew { get; } = new();
    public List<string> AssembliesByteIdentical { get; } = new();
    public List<string> AssembliesCompared { get; } = new();
    public List<string> Warnings { get; } = new();

    public bool HasDifferences => MethodsChanged + MethodsOnlyInBase + MethodsOnlyInNew + TypesChanged + TypesOnlyInBase
        + TypesOnlyInNew + OrderChanged + MetadataChanged + MetadataOnlyInBase + MetadataOnlyInNew
        + AssembliesOnlyInBase.Count + AssembliesOnlyInNew.Count > 0;

    /// <summary>Changed method keys (handy for the self-test).</summary>
    public IEnumerable<string> ChangedMethods => Changed.Where(d => d.Kind == EntryKind.Method).Select(d => d.Key);
}

internal static class Comparison
{
    public static CompareResult Run(IReadOnlyList<AssemblyImage> baseSide, IReadOnlyList<AssemblyImage> newSide, CompareOptions options)
    {
        var result = new CompareResult();
        var baseByName = baseSide.ToDictionary(a => a.Name, StringComparer.OrdinalIgnoreCase);
        var newByName = newSide.ToDictionary(a => a.Name, StringComparer.OrdinalIgnoreCase);
        var baseMap = new NameMap(options.Map);

        var baseEntries = new List<Entry>();
        var newEntries = new List<Entry>();
        foreach (var name in baseByName.Keys.Union(newByName.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
        {
            baseByName.TryGetValue(name, out var b);
            newByName.TryGetValue(name, out var n);
            if (b != null && n != null && b.Bytes.AsSpan().SequenceEqual(n.Bytes))
            {
                // Deterministic builds of unchanged code are byte-identical: nothing to decode.
                result.AssembliesByteIdentical.Add(name);
                continue;
            }
            if (b == null && !options.Pool) { result.AssembliesOnlyInNew.Add(name); continue; }
            if (n == null && !options.Pool) { result.AssembliesOnlyInBase.Add(name); continue; }

            result.AssembliesCompared.Add(name);
            if (b != null)
                using (var view = new ModuleView(b.Name, b.Origin, b.Bytes, baseMap))
                {
                    baseEntries.AddRange(Collect(view, options));
                    result.Warnings.AddRange(view.Warnings.Select(w => "base: " + w));
                }
            if (n != null)
                using (var view = new ModuleView(n.Name, n.Origin, n.Bytes, NameMap.Empty))
                {
                    newEntries.AddRange(Collect(view, options));
                    result.Warnings.AddRange(view.Warnings.Select(w => "new: " + w));
                }
        }

        var baseKeyed = Key(baseEntries, options.Pool, result.Warnings, "base");
        var newKeyed = Key(newEntries, options.Pool, result.Warnings, "new");

        foreach (var (key, b) in baseKeyed.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            if (!newKeyed.TryGetValue(key, out var n))
            {
                if (b.Kind == EntryKind.Order) continue; // reported through the methods / types themselves
                result.OnlyInBase.Add(key);
                switch (b.Kind)
                {
                    case EntryKind.Method: result.MethodsOnlyInBase++; break;
                    case EntryKind.Shape: result.TypesOnlyInBase++; break;
                    default: result.MetadataOnlyInBase++; break;
                }
                continue;
            }
            int diff = FirstDifference(b.Lines, n.Lines);
            switch (b.Kind)
            {
                case EntryKind.Method:
                    result.MethodsCompared++;
                    if (diff < 0) result.MethodsIdentical++; else result.MethodsChanged++;
                    break;
                case EntryKind.Shape:
                    result.TypesCompared++;
                    if (diff >= 0) result.TypesChanged++;
                    break;
                case EntryKind.Order:
                    result.OrderCompared++;
                    if (diff >= 0) result.OrderChanged++;
                    break;
                default:
                    result.MetadataCompared++;
                    if (diff >= 0) result.MetadataChanged++;
                    break;
            }
            if (diff >= 0)
                result.Changed.Add(new Difference
                {
                    Key = key, Kind = b.Kind, Index = diff, Base = b.Lines, New = n.Lines, BaseText = b.Text, NewText = n.Text,
                });
        }
        foreach (var (key, n) in newKeyed.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            if (baseKeyed.ContainsKey(key) || n.Kind == EntryKind.Order)
                continue;
            result.OnlyInNew.Add(key);
            switch (n.Kind)
            {
                case EntryKind.Method: result.MethodsOnlyInNew++; break;
                case EntryKind.Shape: result.TypesOnlyInNew++; break;
                default: result.MetadataOnlyInNew++; break;
            }
        }
        return result;
    }

    /// <summary>
    /// --dump: writes every entry of one side exactly as it is compared (keys and lines). Useful to see why two
    /// methods differ, or to diff two dumps with any text diff tool.
    /// </summary>
    public static void Dump(IReadOnlyList<AssemblyImage> images, CompareOptions options, TextWriter output)
    {
        var map = new NameMap(options.Map);
        foreach (var image in images.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
        {
            using var view = new ModuleView(image.Name, image.Origin, image.Bytes, map);
            foreach (var e in Collect(view, options).OrderBy(e => e.TypeKey + "::" + e.MemberKey, StringComparer.Ordinal))
            {
                output.WriteLine($"[{e.Assembly}] {e.TypeKey}::{e.MemberKey}");
                foreach (var line in e.Lines)
                    output.WriteLine("    " + line);
            }
            foreach (var w in view.Warnings)
                output.WriteLine("warning: " + w);
        }
    }

    /// <summary>Index of the first differing line, or -1 when both lists are equal.</summary>
    public static int FirstDifference(List<string> a, List<string> b)
    {
        int n = Math.Min(a.Count, b.Count);
        for (int i = 0; i < n; i++)
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
                return i;
        return a.Count == b.Count ? -1 : n;
    }

    /// <summary>
    /// Builds the final keys. Normally "[Assembly] Type::member". With --pool the assembly is left out so a type can
    /// move between assemblies, except for type names that occur in more than one assembly of the same side (this
    /// always includes the per-assembly "&lt;assembly&gt;" and "&lt;resources&gt;" pseudo types when several assemblies
    /// are compared). Duplicate keys (should not happen) get " #2", " #3" … and a warning.
    /// </summary>
    private static Dictionary<string, Entry> Key(List<Entry> entries, bool pool, List<string> warnings, string side)
    {
        HashSet<string> ambiguousTypes = new(StringComparer.Ordinal);
        if (pool)
            ambiguousTypes = entries.GroupBy(e => e.TypeKey, StringComparer.Ordinal)
                .Where(g => g.Select(e => e.Assembly).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
                .Select(g => g.Key).ToHashSet(StringComparer.Ordinal);

        var keyed = new Dictionary<string, Entry>(StringComparer.Ordinal);
        foreach (var e in entries)
        {
            bool perAssembly = e.Kind is EntryKind.Assembly or EntryKind.Resource;
            string prefix = !pool || perAssembly || ambiguousTypes.Contains(e.TypeKey) ? "[" + e.Assembly + "] " : "";
            string key = prefix + e.TypeKey + "::" + e.MemberKey;
            if (keyed.ContainsKey(key))
            {
                int i = 2;
                while (keyed.ContainsKey(key + " #" + i)) i++;
                warnings.Add($"{side}: duplicate key {key} (kept as #{i})");
                key += " #" + i;
            }
            keyed[key] = e;
        }
        return keyed;
    }

    /// <summary>All entries of one module.</summary>
    public static IEnumerable<Entry> Collect(ModuleView m, CompareOptions options)
    {
        var md = m.Md;
        bool sortAttributes = options.IgnoreOrder;

        // The assembly itself and its resources.
        if (!options.BodiesOnly)
            yield return new Entry
            {
                Kind = EntryKind.Assembly, Assembly = m.AssemblyName, TypeKey = "<assembly>", MemberKey = "<metadata>",
                Lines = MetadataRenderer.AssemblyMetadata(m, sortAttributes),
            };
        foreach (var (name, lines, text) in MetadataRenderer.Resources(m))
            yield return new Entry
            {
                Kind = EntryKind.Resource, Assembly = m.AssemblyName, TypeKey = "<resources>", MemberKey = name,
                Lines = lines, Text = text,
            };

        foreach (var th in md.TypeDefinitions)
        {
            var td = md.GetTypeDefinition(th);
            string typeKey = m.Namer.Type(th);
            // A "user" type is one whose own name and every enclosing type name are not compiler-generated.
            // Generated types (and types nested in them, e.g. <PrivateImplementationDetails>/__StaticArrayInitTypeSize=9)
            // get their members in compilation order, so their member order is never compared.
            bool userType = true;
            for (var h = th; !h.IsNil; h = md.GetTypeDefinition(h).GetDeclaringType())
                if (Namer.IsGenerated(md.GetString(md.GetTypeDefinition(h).Name)))
                    userType = false;
            bool orderCounts = options.OrderCounts(typeKey) && userType;

            var order = new List<string>();
            foreach (var mh in td.GetMethods())
            {
                string key = MethodRenderer.MethodKey(m, mh);
                // generated methods (lambdas / local functions emitted on the type) are appended in compilation
                // order, so only user-written methods take part in the order check
                if (!Namer.IsGenerated(md.GetString(md.GetMethodDefinition(mh).Name)))
                    order.Add("method " + key);
                yield return new Entry
                {
                    Kind = EntryKind.Method, Assembly = m.AssemblyName, TypeKey = typeKey, MemberKey = key,
                    Lines = MethodRenderer.Render(m, mh, options.BodiesOnly, sortAttributes),
                };
            }

            yield return new Entry
            {
                Kind = EntryKind.Shape, Assembly = m.AssemblyName, TypeKey = typeKey, MemberKey = "<type>",
                Lines = Shape(m, th, !orderCounts, sortAttributes, options.BodiesOnly, order),
            };

            if (orderCounts)
                yield return new Entry
                {
                    Kind = EntryKind.Order, Assembly = m.AssemblyName, TypeKey = typeKey, MemberKey = "<order>",
                    Lines = order,
                };
        }
    }

    /// <summary>
    /// Type shape lines. Also prepends the field names to <paramref name="order"/> and appends the property and event
    /// names (declaration order of each kind).
    /// </summary>
    private static List<string> Shape(ModuleView m, TypeDefinitionHandle th, bool ignoreOrder, bool sortAttributes,
        bool bodiesOnly, List<string> order)
    {
        var md = m.Md;
        var td = md.GetTypeDefinition(th);
        var lines = new List<string>();
        var attrs = td.Attributes;
        lines.Add($"flags: 0x{(int)attrs:X8} ({attrs})");
        if (!td.BaseType.IsNil)
            lines.Add("extends " + m.Namer.Type(td.BaseType));
        var interfaces = new List<List<string>>();
        foreach (var ih in td.GetInterfaceImplementations())
        {
            var impl = md.GetInterfaceImplementation(ih);
            var group = new List<string> { "implements " + m.Namer.Type(impl.Interface) };
            if (!bodiesOnly)
                group.AddRange(MetadataRenderer.Attributes(m, impl.GetCustomAttributes(), sortAttributes, "  attr "));
            interfaces.Add(group);
        }
        lines.AddRange(Flatten(interfaces, ignoreOrder));
        int genericCount = td.GetGenericParameters().Count;
        if (genericCount > 0)
            lines.Add("generic parameters " + genericCount);
        if (!bodiesOnly)
        {
            lines.AddRange(MetadataRenderer.GenericParameters(m, td.GetGenericParameters(), "!", sortAttributes));
            lines.AddRange(MetadataRenderer.Attributes(m, td.GetCustomAttributes(), sortAttributes));
        }

        var layout = td.GetLayout();
        bool fixedLayout = (attrs & TypeAttributes.LayoutMask) != TypeAttributes.AutoLayout;
        if (fixedLayout || !layout.IsDefault)
            lines.Add($"layout {(attrs & TypeAttributes.LayoutMask)} pack={layout.PackingSize} size={layout.Size}");

        var instanceFields = new List<List<string>>();
        var otherFields = new List<List<string>>();
        var fieldNames = new List<string>();
        foreach (var fh in td.GetFields())
        {
            var fd = md.GetFieldDefinition(fh);
            string name = m.Namer.Member(th, md.GetString(fd.Name));
            if (!Namer.IsGenerated(name))
                fieldNames.Add("field " + name); // backing fields etc. follow their property, not a declaration
            string text = "field " + Namer.FieldFlags(fd.Attributes) + " " + fd.DecodeSignature(m.Sig, null) + " " + name;
            if (fd.GetOffset() >= 0)
                text += " @" + fd.GetOffset();
            if (!fd.GetDefaultValue().IsNil)
                text += " = " + MetadataRenderer.Constant(m, fd.GetDefaultValue());
            if ((fd.Attributes & FieldAttributes.HasFieldRVA) != 0)
                text += " " + MethodRenderer.RvaData(m, fd);
            var group = new List<string> { text };
            if (!bodiesOnly)
                group.AddRange(MetadataRenderer.Attributes(m, fd.GetCustomAttributes(), sortAttributes, "  attr "));
            if ((fd.Attributes & FieldAttributes.Static) == 0) instanceFields.Add(group); else otherFields.Add(group);
        }
        // struct field order = memory layout: keep it even with --ignore-order
        lines.AddRange(Flatten(instanceFields, ignoreOrder && !fixedLayout));
        lines.AddRange(Flatten(otherFields, ignoreOrder));
        order.InsertRange(0, fieldNames);

        // Property and event definitions (their accessor methods are compared as methods; this is the definition
        // itself: name, signature, flags, accessor mapping, default value and attributes).
        var properties = MetadataRenderer.Properties(m, th, sortAttributes);
        var events = MetadataRenderer.Events(m, th, sortAttributes);
        if (bodiesOnly)
        {
            properties = properties.Select(g => g.Take(1).ToList()).ToList();
            events = events.Select(g => g.Take(1).ToList()).ToList();
        }
        foreach (var ph in td.GetProperties())
            order.Add("property " + m.Namer.Member(th, md.GetString(md.GetPropertyDefinition(ph).Name)));
        foreach (var eh in td.GetEvents())
            order.Add("event " + m.Namer.Member(th, md.GetString(md.GetEventDefinition(eh).Name)));
        lines.AddRange(Flatten(properties, ignoreOrder));
        lines.AddRange(Flatten(events, ignoreOrder));
        return lines;
    }

    /// <summary>Concatenates line groups (a member line + its attribute lines), sorted by their first line when asked.</summary>
    private static IEnumerable<string> Flatten(List<List<string>> groups, bool sort)
    {
        if (sort)
            groups = groups.OrderBy(g => string.Join("\n", g), StringComparer.Ordinal).ToList();
        return groups.SelectMany(g => g);
    }
}
