// Naming: turns metadata handles into stable, readable names that are the same in both builds when the code is the same.
//
// Three things are normalised here so that a pure structural refactor compares as "identical":
//
//  1. Namespace / type mapping (--map Old=New). Applied to the BASE side only, to every type name we print: type
//     definitions, type references, the types inside signatures and generic instantiations. A prefix matches at a
//     name boundary ('.', '/', '`' or the end), so "A.B=C.D" maps "A.B.X" and "A.B" but not "A.Bc.X". Longer prefixes
//     win, so a type rename ("A.B.Player=A.B.Participant") can be combined with a namespace move. Type names that the
//     compiler stores as TEXT are mapped too (NameMap.ApplyInText): the names of explicit interface implementations
//     ("IEnumerable<A.B.X>.GetEnumerator") and typeof() arguments of custom attributes (SerializedType).
//
//  2. Compiler-generated names that embed a METHOD ORDINAL (docs/refactor-plan.md, "Compiler-generated names in IL
//     comparisons"). Roslyn numbers lambdas, closures, state
//     machines and local functions by the index of the containing method inside its type, e.g.
//         <M>b__12_0                lambda #0 of the method with ordinal 12
//         <>c__DisplayClass12_0     closure scope #0 of method 12
//         <M>d__12                  async / iterator state machine of method 12
//         <M>g__Local|12_0          local function #0 of method 12
//         <>9__12_0                 cached delegate of lambda #0 of method 12 (field on <>c)
//         <>c__12                   static-lambda container of a generic method 12
//         <>o__12, <M>O__12_0       dynamic call-site / method-group delegate containers of method 12
//     Moving a member to another partial file changes the method ordinals, so the raw names change although the code
//     did not. We replace the ordinal by a tag naming the OWNING method: "@M" when the type has one user method called
//     M, "@M(int32,string)" when M is overloaded. The owner is found by scanning the IL of every user method of the
//     type for references to generated members carrying that ordinal (the user method always references its own
//     lambda / closure / state machine / cache); when that fails, a method name inside the generated name ("<M>")
//     that matches exactly one user method decides. Ordinals that still have no unique owner get "?N", their rank
//     among the unresolved ordinals of the type (occurrence order), and a warning is recorded.
//     The second number (lambda / scope ordinal inside the method) is kept: it only changes when the method changes.
//
//  3. Other generated names that are numbered in compilation order: anonymous types (<>f__AnonymousType3) are renamed
//     by their property names, anonymous delegates by their Invoke signature, method-group cache fields
//     (<>O.<5>__Foo) lose their index, and <PrivateImplementationDetails>{GUID} loses the GUID.
//
// Everything is cached per module because the same names are printed many times.

using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;

namespace IlCompare;

/// <summary>The --map prefixes (old → new), applied to full type names of the base side.</summary>
internal sealed class NameMap
{
    private readonly List<(string Old, string New)> _pairs;

    public NameMap(IEnumerable<(string Old, string New)> pairs)
    {
        // Longest prefix first, so a more specific mapping (a type rename) beats a namespace mapping.
        _pairs = pairs.OrderByDescending(p => p.Old.Length).ToList();
    }

    public static readonly NameMap Empty = new(Array.Empty<(string, string)>());
    public bool IsEmpty => _pairs.Count == 0;

    /// <summary>Maps a top-level full type name ("Namespace.Type`1"). Nested names are built on top of the mapped outer name.</summary>
    public string Apply(string fullName)
    {
        foreach (var (oldPrefix, newPrefix) in _pairs)
        {
            if (!fullName.StartsWith(oldPrefix, StringComparison.Ordinal))
                continue;
            if (fullName.Length == oldPrefix.Length)
                return newPrefix;
            char next = fullName[oldPrefix.Length];
            if (next is '.' or '/' or '`')
                return newPrefix + fullName[oldPrefix.Length..];
        }
        return fullName;
    }

    /// <summary>
    /// Maps every type name that occurs INSIDE a longer text, not just at its start. Used for the places where the
    /// compiler stores type names as plain text instead of metadata tokens:
    /// <list type="bullet">
    ///   <item>explicit interface implementations, whose method / property names carry the interface in C# syntax,
    ///     e.g. <c>System.Collections.Generic.IEnumerable&lt;Ns.Outer.Item&gt;.GetEnumerator</c> (nested types are written
    ///     with '.' there);</item>
    ///   <item>serialized type names inside custom attribute blobs that IlCompare could not resolve to a type of the
    ///     module, e.g. the generic argument of <c>typeof(List&lt;Ns.Item&gt;)</c>.</item>
    /// </list>
    /// A prefix matches where a dotted name starts (start of text, or a character that is neither a letter, digit, '_'
    /// nor '.') and ends where an identifier ends (end of text, or any character that is not a letter, digit or '_').
    /// So "A.B=C.D" rewrites "IEnumerable&lt;A.B.X&gt;" and "[A.B/X]" but not "A.Bc" or "Z.A.B".
    /// </summary>
    public string ApplyInText(string text)
    {
        if (_pairs.Count == 0 || text.Length == 0)
            return text;
        StringBuilder? sb = null;
        int i = 0;
        while (i < text.Length)
        {
            bool atStart = i == 0 || !(IsIdent(text[i - 1]) || text[i - 1] == '.');
            if (atStart && IsIdent(text[i]))
            {
                bool replaced = false;
                foreach (var (oldPrefix, newPrefix) in _pairs)
                {
                    int end = i + oldPrefix.Length;
                    if (end > text.Length || string.CompareOrdinal(text, i, oldPrefix, 0, oldPrefix.Length) != 0)
                        continue;
                    if (end < text.Length && IsIdent(text[end]))
                        continue;
                    sb ??= new StringBuilder(text, 0, i, text.Length + 16);
                    sb.Append(newPrefix);
                    i = end;
                    replaced = true;
                    break;
                }
                if (replaced)
                    continue;
            }
            sb?.Append(text[i]);
            i++;
        }
        return sb?.ToString() ?? text;
    }

    private static bool IsIdent(char c) => char.IsLetterOrDigit(c) || c == '_';
}

/// <summary>One loaded assembly image of one side of the comparison, with its naming helpers.</summary>
internal sealed class ModuleView : IDisposable
{
    public string AssemblyName { get; }
    public string Origin { get; }
    public PEReader PE { get; }
    public MetadataReader Md { get; }
    public Namer Namer { get; }
    public SigProvider Sig { get; }
    /// <summary>Type provider for decoding custom attribute values (MetadataRenderer).</summary>
    public AttributeTypeProvider AttrTypes { get; }
    public List<string> Warnings { get; } = new();

    public ModuleView(string assemblyName, string origin, byte[] image, NameMap map)
    {
        AssemblyName = assemblyName;
        Origin = origin;
        PE = new PEReader(ImmutableArray.Create(image));
        Md = PE.GetMetadataReader();
        Namer = new Namer(this, map);
        Sig = new SigProvider(Namer);
        AttrTypes = new AttributeTypeProvider(this, Sig);
    }

    public void Dispose() => PE.Dispose();
}

/// <summary>Signature decoder output: every type as its normalised, mapped name.</summary>
internal sealed class SigProvider : ISignatureTypeProvider<string, object?>
{
    private readonly Namer _namer;
    public SigProvider(Namer namer) => _namer = namer;

    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
    {
        PrimitiveTypeCode.Boolean => "bool",
        PrimitiveTypeCode.Byte => "uint8",
        PrimitiveTypeCode.SByte => "int8",
        PrimitiveTypeCode.Char => "char",
        PrimitiveTypeCode.Int16 => "int16",
        PrimitiveTypeCode.UInt16 => "uint16",
        PrimitiveTypeCode.Int32 => "int32",
        PrimitiveTypeCode.UInt32 => "uint32",
        PrimitiveTypeCode.Int64 => "int64",
        PrimitiveTypeCode.UInt64 => "uint64",
        PrimitiveTypeCode.Single => "float32",
        PrimitiveTypeCode.Double => "float64",
        PrimitiveTypeCode.IntPtr => "native int",
        PrimitiveTypeCode.UIntPtr => "native uint",
        PrimitiveTypeCode.Object => "object",
        PrimitiveTypeCode.String => "string",
        PrimitiveTypeCode.TypedReference => "typedref",
        PrimitiveTypeCode.Void => "void",
        _ => typeCode.ToString(),
    };

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => _namer.Type(handle);
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => _namer.Type(handle);
    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind)
        => _namer.Type(handle);
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetArrayType(string elementType, ArrayShape shape)
    {
        var sb = new StringBuilder(elementType).Append('[');
        for (int i = 0; i < shape.Rank; i++)
        {
            if (i > 0) sb.Append(',');
            int lower = i < shape.LowerBounds.Length ? shape.LowerBounds[i] : 0;
            if (i < shape.Sizes.Length) sb.Append(lower).Append("...").Append(lower + shape.Sizes[i] - 1);
            else if (lower != 0) sb.Append(lower).Append("...");
        }
        return sb.Append(']').ToString();
    }
    public string GetByReferenceType(string elementType) => elementType + "&";
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetPinnedType(string elementType) => elementType + " pinned";
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments)
        => genericType + "<" + string.Join(",", typeArguments) + ">";
    public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;
    public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired)
        => unmodifiedType + (isRequired ? " modreq(" : " modopt(") + modifier + ")";
    public string GetFunctionPointerType(MethodSignature<string> signature)
        => "method " + signature.ReturnType + " *(" + string.Join(",", signature.ParameterTypes) + ")";
}

/// <summary>Stable names for the types and members of one module (see the file header).</summary>
internal sealed class Namer
{
    private readonly ModuleView _m;
    private readonly NameMap _map;
    private MetadataReader Md => _m.Md;

    private readonly Dictionary<TypeDefinitionHandle, string> _typeDefNames = new();
    private readonly Dictionary<TypeReferenceHandle, string> _typeRefNames = new();
    private readonly Dictionary<TypeSpecificationHandle, string> _typeSpecNames = new();
    private readonly Dictionary<TypeDefinitionHandle, Dictionary<int, string>> _ordinalTags = new();
    private readonly HashSet<TypeDefinitionHandle> _computingTags = new();

    public Namer(ModuleView module, NameMap map)
    {
        _m = module;
        _map = map;
    }

    // ---- generated-name patterns -------------------------------------------------------------------------------
    // Each pattern has a group "o" = the method ordinal. Patterns with a group "m" also name the method.
    private static readonly Regex[] OrdinalPatterns =
    {
        new(@"<(?<m>[^<>]*)>b__(?<o>\d+)_\d+", RegexOptions.Compiled),            // lambda in <>c or on the type
        new(@"<(?<m>[^<>]*)>g__[^|<>]*\|(?<o>\d+)_\d+", RegexOptions.Compiled),   // local function
        new(@"<(?<m>[^<>]*)>d__(?<o>\d+)", RegexOptions.Compiled),                 // async / iterator state machine
        new(@"<(?<m>[^<>]*)>O__(?<o>\d+)", RegexOptions.Compiled),                 // method-group delegate cache (generic method)
        new(@"<>c__DisplayClass(?<o>\d+)_\d+", RegexOptions.Compiled),             // closure class / struct
        new(@"<>9__(?<o>\d+)_\d+", RegexOptions.Compiled),                         // cached lambda delegate field
        new(@"<>c__(?<o>\d+)(?![\d])", RegexOptions.Compiled),                     // static lambda container of a generic method
        new(@"<>o__(?<o>\d+)", RegexOptions.Compiled),                             // dynamic call-site container
    };

    private static readonly Regex MethodGroupCacheField = new(@"^<\d+>__", RegexOptions.Compiled);
    private static readonly Regex AnonymousType = new(@"^<>f__AnonymousType\d+(?<rest>`\d+)?$", RegexOptions.Compiled);
    private static readonly Regex AnonymousDelegate = new(@"^<>f__AnonymousDelegate\d+(?<rest>`\d+)?$", RegexOptions.Compiled);
    private static readonly Regex PrivateImplGuid = new(@"^<PrivateImplementationDetails>\{[0-9A-Fa-f-]+\}$", RegexOptions.Compiled);

    public static bool IsGenerated(string name) => name.StartsWith('<');

    /// <summary>All (ordinal, method name or null) pairs embedded in a raw generated name.</summary>
    public static IEnumerable<(int Ordinal, string? Method)> Ordinals(string raw)
    {
        if (raw.IndexOf('<') < 0)
            yield break;
        foreach (var re in OrdinalPatterns)
            foreach (Match match in re.Matches(raw))
            {
                var m = match.Groups["m"];
                yield return (int.Parse(match.Groups["o"].Value), m.Success ? m.Value : null);
            }
    }

    // ---- types ----------------------------------------------------------------------------------------------------

    /// <summary>Normalised, mapped full name of a type defined in this module ("Ns.Outer/Inner`1").</summary>
    public string Type(TypeDefinitionHandle handle)
    {
        if (_typeDefNames.TryGetValue(handle, out var cached))
            return cached;
        var td = Md.GetTypeDefinition(handle);
        string name = Md.GetString(td.Name);
        string result;
        var declaring = td.GetDeclaringType();
        if (!declaring.IsNil)
        {
            string segment = IsGenerated(name) ? Normalize(name, Context(declaring)) : name;
            result = Type(declaring) + "/" + segment;
        }
        else
        {
            string ns = Md.GetString(td.Namespace);
            if (IsGenerated(name))
                name = NormalizeTopLevelGenerated(handle, name);
            result = _map.Apply(ns.Length > 0 ? ns + "." + name : name);
        }
        _typeDefNames[handle] = result;
        return result;
    }

    /// <summary>Normalised, mapped full name of a referenced type (assembly scope is not printed).</summary>
    public string Type(TypeReferenceHandle handle)
    {
        if (_typeRefNames.TryGetValue(handle, out var cached))
            return cached;
        var tr = Md.GetTypeReference(handle);
        string name = Md.GetString(tr.Name);
        string result;
        if (tr.ResolutionScope.Kind == HandleKind.TypeReference)
            result = Type((TypeReferenceHandle)tr.ResolutionScope) + "/" + name;
        else
        {
            string ns = Md.GetString(tr.Namespace);
            result = _map.Apply(ns.Length > 0 ? ns + "." + name : name);
        }
        _typeRefNames[handle] = result;
        return result;
    }

    public string Type(TypeSpecificationHandle handle)
    {
        if (_typeSpecNames.TryGetValue(handle, out var cached))
            return cached;
        string result = Md.GetTypeSpecification(handle).DecodeSignature(_m.Sig, null);
        _typeSpecNames[handle] = result;
        return result;
    }

    /// <summary>Name of any type handle (def, ref or spec).</summary>
    public string Type(EntityHandle handle) => handle.Kind switch
    {
        HandleKind.TypeDefinition => Type((TypeDefinitionHandle)handle),
        HandleKind.TypeReference => Type((TypeReferenceHandle)handle),
        HandleKind.TypeSpecification => Type((TypeSpecificationHandle)handle),
        _ => $"<bad type handle {handle.Kind}>",
    };

    // ---- serialized type names (custom attribute arguments) --------------------------------------------------------

    private Dictionary<string, TypeDefinitionHandle>? _byReflectionName;
    private readonly Dictionary<string, string> _serializedNames = new(StringComparer.Ordinal);

    /// <summary>"[Ns.Item, Asm, Version=1.0.0.0, ...]" inside a generic serialized name: group "t" is the type part.</summary>
    private static readonly Regex AssemblyQualifier = new(@"\[(?<t>[^\[\],]+?)\s*,[^\[\]]*\]", RegexOptions.Compiled);

    /// <summary>The raw reflection-style name of a type definition: "Ns.Outer+Inner`1" (what attribute blobs store).</summary>
    public string ReflectionName(TypeDefinitionHandle handle)
    {
        var td = Md.GetTypeDefinition(handle);
        string name = Md.GetString(td.Name);
        var declaring = td.GetDeclaringType();
        if (!declaring.IsNil)
            return ReflectionName(declaring) + "+" + name;
        string ns = Md.GetString(td.Namespace);
        return ns.Length > 0 ? ns + "." + name : name;
    }

    /// <summary>The type definition of this module with this reflection-style name, if any.</summary>
    public TypeDefinitionHandle? FindByReflectionName(string name)
    {
        if (_byReflectionName == null)
        {
            _byReflectionName = new Dictionary<string, TypeDefinitionHandle>(StringComparer.Ordinal);
            foreach (var th in Md.TypeDefinitions)
                _byReflectionName.TryAdd(ReflectionName(th), th);
        }
        return _byReflectionName.TryGetValue(name, out var h) ? h : null;
    }

    /// <summary>
    /// A type name as a custom attribute blob stores it (<c>typeof(X)</c> arguments, enum types of object-typed
    /// arguments): "Ns.Outer+Inner, Assembly, Version=..., Culture=..., PublicKeyToken=..." (the assembly part is left out
    /// for types of the same assembly and of the core library), generic forms as "List`1[[Ns.Item, Assembly, ...]]".
    /// Returned in the same form as every other type name: a type of this module through
    /// <see cref="Type(TypeDefinitionHandle)"/> (so compiler-generated names are normalised and --map applies), any other
    /// type with '/' for nesting, the --map prefixes applied (also inside generic arguments), and without the assembly
    /// qualification (like type references, whose assembly scope is not printed either: a type that moved to another
    /// assembly still compares equal).
    /// </summary>
    public string SerializedType(string? serialized)
    {
        if (serialized == null)
            return "null";
        if (_serializedNames.TryGetValue(serialized, out var cached))
            return cached;
        string result;
        string typePart = SerializedTypePart(serialized);
        if (typePart.IndexOf('[') < 0 && FindByReflectionName(typePart) is { } local)
            result = Type(local);
        else
        {
            // Not a type of this module (or a generic / array form): text level. Strip the assembly qualification of
            // generic arguments ("[[Ns.Item, Asm, Version=1.0.0.0, ...]]" -> "[[Ns.Item]]"), write nesting with '/', map.
            string text = typePart, before;
            do
            {
                before = text;
                text = AssemblyQualifier.Replace(text, m => "[" + m.Groups["t"].Value.Trim() + "]");
            } while (text != before);
            result = _map.ApplyInText(text.Replace('+', '/'));
        }
        _serializedNames[serialized] = result;
        return result;
    }

    /// <summary>The part of a serialized type name before the first top-level ',' (the assembly qualification).</summary>
    public static string SerializedTypePart(string serialized)
    {
        int depth = 0;
        for (int i = 0; i < serialized.Length; i++)
        {
            char c = serialized[i];
            if (c == '[') depth++;
            else if (c == ']') depth--;
            else if (c == ',' && depth == 0) return serialized[..i].Trim();
        }
        return serialized.Trim();
    }

    /// <summary>The assembly name of a serialized type name ("Ns.T, Asm, Version=..." -> "Asm"), or null.</summary>
    public static string? SerializedAssembly(string serialized)
    {
        string typePart = SerializedTypePart(serialized);
        if (typePart.Length >= serialized.Trim().Length)
            return null;
        string rest = serialized.Trim()[(typePart.Length + 1)..];
        int comma = rest.IndexOf(',');
        return (comma < 0 ? rest : rest[..comma]).Trim();
    }

    private string NormalizeTopLevelGenerated(TypeDefinitionHandle handle, string name)
    {
        var td = Md.GetTypeDefinition(handle);
        var match = AnonymousType.Match(name);
        if (match.Success)
        {
            // Anonymous types are numbered in compilation order; their property names identify them instead.
            var props = td.GetProperties().Select(p => Md.GetString(Md.GetPropertyDefinition(p).Name));
            return "<>f__AnonymousType{" + string.Join(",", props) + "}" + match.Groups["rest"].Value;
        }
        match = AnonymousDelegate.Match(name);
        if (match.Success)
        {
            foreach (var mh in td.GetMethods())
            {
                var md = Md.GetMethodDefinition(mh);
                if (Md.GetString(md.Name) != "Invoke")
                    continue;
                var sig = md.DecodeSignature(_m.Sig, null);
                return "<>f__AnonymousDelegate{" + sig.ReturnType + "(" + string.Join(",", sig.ParameterTypes) + ")}" + match.Groups["rest"].Value;
            }
        }
        if (PrivateImplGuid.IsMatch(name))
            return "<PrivateImplementationDetails>";
        return name;
    }

    /// <summary>
    /// The "context" of a type: the nearest enclosing type (itself included) that is not compiler-generated. Method
    /// ordinals inside generated names are indexes into the context's method list.
    /// </summary>
    public TypeDefinitionHandle Context(TypeDefinitionHandle handle)
    {
        while (true)
        {
            var td = Md.GetTypeDefinition(handle);
            var declaring = td.GetDeclaringType();
            if (declaring.IsNil || !IsGenerated(Md.GetString(td.Name)))
                return handle;
            handle = declaring;
        }
    }

    // ---- members --------------------------------------------------------------------------------------------------

    /// <summary>
    /// Normalised name of a member (method, field, property or event) declared on a type of this module. A name with a
    /// '.' inside (not ".ctor" / ".cctor") is an explicit interface implementation whose name spells the interface out
    /// as text (<c>IEnumerable&lt;Ns.Item&gt;.GetEnumerator</c>); the --map prefixes are applied inside it, otherwise a
    /// namespace move would leave the old namespace there (seen three times in the M0 merge check).
    /// </summary>
    public string Member(TypeDefinitionHandle declaringType, string rawName)
    {
        if (!IsGenerated(rawName))
            return rawName.IndexOf('.') > 0 ? _map.ApplyInText(rawName) : rawName;
        string name = MethodGroupCacheField.Replace(rawName, "<*>__");
        return Normalize(name, Context(declaringType));
    }

    /// <summary>Replaces every method ordinal inside <paramref name="raw"/> by the owner tag of <paramref name="context"/>.</summary>
    private string Normalize(string raw, TypeDefinitionHandle context)
    {
        if (raw.IndexOf('<') < 0)
            return raw;
        var tags = OrdinalTags(context);
        string result = raw;
        foreach (var re in OrdinalPatterns)
        {
            result = re.Replace(result, match =>
            {
                var g = match.Groups["o"];
                int ordinal = int.Parse(g.Value);
                string tag = tags.TryGetValue(ordinal, out var t) ? t : "?" + ordinal;
                int start = g.Index - match.Index;
                return match.Value[..start] + tag + match.Value[(start + g.Length)..];
            });
        }
        return result;
    }

    // ---- ordinal → owner tags -------------------------------------------------------------------------------------

    private Dictionary<int, string> OrdinalTags(TypeDefinitionHandle context)
    {
        if (_ordinalTags.TryGetValue(context, out var cached))
            return cached;
        if (!_computingTags.Add(context))
            return new Dictionary<int, string>(); // re-entered while formatting an owner signature: leave raw
        try
        {
            var tags = ComputeOrdinalTags(context);
            _ordinalTags[context] = tags;
            return tags;
        }
        finally
        {
            _computingTags.Remove(context);
        }
    }

    private Dictionary<int, string> ComputeOrdinalTags(TypeDefinitionHandle context)
    {
        var td = Md.GetTypeDefinition(context);

        // The user methods of the context type (the possible owners), by name.
        var userMethods = new List<MethodDefinitionHandle>();
        foreach (var mh in td.GetMethods())
            if (!IsGenerated(Md.GetString(Md.GetMethodDefinition(mh).Name)))
                userMethods.Add(mh);
        var byName = userMethods.GroupBy(mh => Md.GetString(Md.GetMethodDefinition(mh).Name))
            .ToDictionary(g => g.Key, g => g.ToList());

        // Every ordinal that occurs anywhere under the context (names of its generated members and nested types).
        var allOrdinals = new SortedDictionary<int, HashSet<string>>(); // ordinal → method names seen with it
        void Note(string raw)
        {
            foreach (var (ordinal, method) in Ordinals(raw))
            {
                if (!allOrdinals.TryGetValue(ordinal, out var set))
                    allOrdinals[ordinal] = set = new HashSet<string>();
                if (method != null)
                    set.Add(method);
            }
        }
        void Walk(TypeDefinitionHandle h)
        {
            var t = Md.GetTypeDefinition(h);
            foreach (var mh in t.GetMethods()) Note(Md.GetString(Md.GetMethodDefinition(mh).Name));
            foreach (var fh in t.GetFields()) Note(Md.GetString(Md.GetFieldDefinition(fh).Name));
            foreach (var nh in t.GetNestedTypes())
            {
                string nested = Md.GetString(Md.GetTypeDefinition(nh).Name);
                if (!IsGenerated(nested))
                    continue; // a user nested type has its own context
                Note(nested);
                Walk(nh);
            }
        }
        Walk(context);
        if (allOrdinals.Count == 0)
            return new Dictionary<int, string>();

        // 1) Owners by reference: a user method's IL references its own generated members.
        var owners = new Dictionary<int, HashSet<MethodDefinitionHandle>>();
        foreach (var mh in userMethods)
        {
            var md = Md.GetMethodDefinition(mh);
            if (md.RelativeVirtualAddress == 0)
                continue;
            var body = _m.PE.GetMethodBody(md.RelativeVirtualAddress);
            foreach (var ins in ILReader.Decode(body.GetILBytes()))
            {
                if (!ILReader.HasToken(ins) || ins.Op.OperandType == System.Reflection.Emit.OperandType.InlineString)
                    continue;
                foreach (var raw in RawNamesInContext(MetadataTokens.EntityHandle(ins.Token), context))
                    foreach (var (ordinal, _) in Ordinals(raw))
                    {
                        if (!owners.TryGetValue(ordinal, out var set))
                            owners[ordinal] = set = new HashSet<MethodDefinitionHandle>();
                        set.Add(mh);
                    }
            }
        }

        // 2) Owners by name, for ordinals no user method references: "<M>…" with exactly one user method M.
        var tags = new Dictionary<int, string>();
        var unresolved = new List<int>();
        foreach (var (ordinal, methodNames) in allOrdinals)
        {
            MethodDefinitionHandle? owner = null;
            if (owners.TryGetValue(ordinal, out var set) && set.Count == 1)
                owner = set.First();
            else if ((set == null || set.Count == 0) && methodNames.Count == 1
                     && byName.TryGetValue(methodNames.First(), out var named) && named.Count == 1)
                owner = named[0];

            if (owner is { } o)
                tags[ordinal] = OwnerTag(o, byName);
            else
                unresolved.Add(ordinal);
        }

        // 3) Fallback: occurrence order among the unresolved ordinals of this type.
        if (unresolved.Count > 0)
        {
            string typeName = Type(context);
            for (int i = 0; i < unresolved.Count; i++)
            {
                tags[unresolved[i]] = "?" + i;
                _m.Warnings.Add($"{_m.AssemblyName}: {typeName}: method ordinal {unresolved[i]} has no unique owner; tagged by occurrence order (?{i})");
            }
        }
        return tags;
    }

    private string OwnerTag(MethodDefinitionHandle owner, Dictionary<string, List<MethodDefinitionHandle>> byName)
    {
        var md = Md.GetMethodDefinition(owner);
        string name = Md.GetString(md.Name);
        if (byName[name].Count == 1)
            return "@" + name;
        var sig = md.DecodeSignature(_m.Sig, null);
        string arity = sig.GenericParameterCount > 0 ? "`" + sig.GenericParameterCount : "";
        return "@" + name + arity + "(" + string.Join(",", sig.ParameterTypes) + ")";
    }

    /// <summary>
    /// The raw (un-normalised) generated names a token refers to, when the referenced member or type lives under
    /// <paramref name="context"/>: the member name plus the names of its generated declaring types.
    /// </summary>
    private IEnumerable<string> RawNamesInContext(EntityHandle handle, TypeDefinitionHandle context)
    {
        TypeDefinitionHandle? declaring = null;
        string? member = null;
        switch (handle.Kind)
        {
            case HandleKind.MethodDefinition:
            {
                var md = Md.GetMethodDefinition((MethodDefinitionHandle)handle);
                declaring = md.GetDeclaringType();
                member = Md.GetString(md.Name);
                break;
            }
            case HandleKind.FieldDefinition:
            {
                var fd = Md.GetFieldDefinition((FieldDefinitionHandle)handle);
                declaring = fd.GetDeclaringType();
                member = Md.GetString(fd.Name);
                break;
            }
            case HandleKind.TypeDefinition:
                declaring = (TypeDefinitionHandle)handle;
                break;
            case HandleKind.TypeSpecification:
                declaring = GenericDefinitionOf((TypeSpecificationHandle)handle);
                break;
            case HandleKind.MemberReference:
            {
                var mr = Md.GetMemberReference((MemberReferenceHandle)handle);
                member = Md.GetString(mr.Name);
                declaring = mr.Parent.Kind switch
                {
                    HandleKind.TypeDefinition => (TypeDefinitionHandle)mr.Parent,
                    HandleKind.TypeSpecification => GenericDefinitionOf((TypeSpecificationHandle)mr.Parent),
                    HandleKind.MethodDefinition => Md.GetMethodDefinition((MethodDefinitionHandle)mr.Parent).GetDeclaringType(),
                    _ => null,
                };
                break;
            }
            case HandleKind.MethodSpecification:
                return RawNamesInContext(Md.GetMethodSpecification((MethodSpecificationHandle)handle).Method, context);
        }
        if (declaring is not { } decl || decl.IsNil || Context(decl) != context)
            return Array.Empty<string>();

        var names = new List<string>();
        if (member != null)
            names.Add(member);
        var h = decl;
        while (h != context)
        {
            var td = Md.GetTypeDefinition(h);
            names.Add(Md.GetString(td.Name));
            h = td.GetDeclaringType();
        }
        return names;
    }

    /// <summary>For a TypeSpec "GenericInst(TypeDef, args)" returns the TypeDef; otherwise null.</summary>
    public TypeDefinitionHandle? GenericDefinitionOf(TypeSpecificationHandle spec)
    {
        var reader = Md.GetBlobReader(Md.GetTypeSpecification(spec).Signature);
        if (reader.ReadSignatureTypeCode() != SignatureTypeCode.GenericTypeInstance)
            return null;
        reader.ReadSignatureTypeCode(); // CLASS or VALUETYPE
        var generic = reader.ReadTypeHandle();
        return generic.Kind == HandleKind.TypeDefinition ? (TypeDefinitionHandle)generic : null;
    }

    // ---- rendering helpers used by MethodRenderer / Comparison ------------------------------------------------------

    /// <summary>Method access + flags as a short, stable text ("public static virtual …").</summary>
    public static string MethodFlags(MethodAttributes a, MethodImplAttributes impl)
    {
        var parts = new List<string>
        {
            (a & MethodAttributes.MemberAccessMask) switch
            {
                MethodAttributes.Private => "private",
                MethodAttributes.FamANDAssem => "private-protected",
                MethodAttributes.Assembly => "internal",
                MethodAttributes.Family => "protected",
                MethodAttributes.FamORAssem => "protected-internal",
                MethodAttributes.Public => "public",
                _ => "privatescope",
            },
        };
        if ((a & MethodAttributes.Static) != 0) parts.Add("static");
        if ((a & MethodAttributes.Final) != 0) parts.Add("final");
        if ((a & MethodAttributes.Virtual) != 0) parts.Add("virtual");
        if ((a & MethodAttributes.HideBySig) != 0) parts.Add("hidebysig");
        if ((a & MethodAttributes.NewSlot) != 0) parts.Add("newslot");
        if ((a & MethodAttributes.Abstract) != 0) parts.Add("abstract");
        if ((a & MethodAttributes.SpecialName) != 0) parts.Add("specialname");
        if ((a & MethodAttributes.RTSpecialName) != 0) parts.Add("rtspecialname");
        if ((a & MethodAttributes.PinvokeImpl) != 0) parts.Add("pinvokeimpl");
        if ((a & MethodAttributes.CheckAccessOnOverride) != 0) parts.Add("strict");
        if (impl != MethodImplAttributes.IL) parts.Add("impl(" + impl + ")");
        return string.Join(" ", parts);
    }

    /// <summary>Field access + flags as a short, stable text.</summary>
    public static string FieldFlags(FieldAttributes a)
    {
        var parts = new List<string>
        {
            (a & FieldAttributes.FieldAccessMask) switch
            {
                FieldAttributes.Private => "private",
                FieldAttributes.FamANDAssem => "private-protected",
                FieldAttributes.Assembly => "internal",
                FieldAttributes.Family => "protected",
                FieldAttributes.FamORAssem => "protected-internal",
                FieldAttributes.Public => "public",
                _ => "privatescope",
            },
        };
        if ((a & FieldAttributes.Static) != 0) parts.Add("static");
        if ((a & FieldAttributes.InitOnly) != 0) parts.Add("initonly");
        if ((a & FieldAttributes.Literal) != 0) parts.Add("literal");
        if ((a & FieldAttributes.SpecialName) != 0) parts.Add("specialname");
        return string.Join(" ", parts);
    }
}
