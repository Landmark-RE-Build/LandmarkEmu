// MetadataRenderer: renders the metadata that is not IL as build-independent text lines, so it is compared too:
//
//   * custom attributes (on the assembly, the module, types, methods, return values, parameters, generic parameters
//     and their constraints, fields, properties and events), decoded to text: the attribute type, every constructor
//     argument and every named argument with its type, typeof() arguments resolved and normalised like every other type
//     name (so the --map prefixes and the compiler-generated-name normalisation apply inside them too);
//   * parameter metadata: sequence number, name, flags (in / out / optional / has default / marshal) and the default
//     value constant; the return value's row (sequence 0) when it carries flags or attributes;
//   * generic parameters: position, name, variance and special constraints (class / struct / new()) and every type
//     constraint;
//   * property and event definitions: name, flags, signature / event type, default value and the accessor mapping
//     (which method is the getter / setter / adder / remover / raiser / other);
//   * the assembly definition (name, version, culture, flags, public key hash) and the embedded / linked manifest
//     resources (name, visibility, size and SHA-256 of the content; the decoded text for the --resource-diff report).
//
// Why: none of this shows up in the IL of a method, but all of it is behaviour: reflection reads attributes (EF Core
// mapping, System.Text.Json, the server's own [ZoneMessageHandler] / [Command] tables), callers compile parameter
// default values in, named arguments bind to parameter names, and resources are read at run time.
//
// Normalisation: AssemblyInformationalVersionAttribute carries "+<git commit>" (SourceLink) in every build made from a
// git checkout, which changes with every commit even when nothing else does, and is missing in a build of an export
// without .git. The "+<commit>" part is left out, so two builds of the same code compare equal whether they were made
// at different commits or one of them from an export.

using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace IlCompare;

internal static class MetadataRenderer
{
    private static readonly Regex SourceRevision = new(@"\+[0-9A-Fa-f]{7,64}(?="")", RegexOptions.Compiled);

    // ---- custom attributes ----------------------------------------------------------------------------------------

    /// <summary>
    /// One line per attribute: "attr Ns.FooAttribute(int32 5, string "x", typeof(Ns.Bar)) { property Level = int32 3 }".
    /// Sorted when <paramref name="sort"/> (--ignore-order: the attributes of a partial type come from several files).
    /// </summary>
    public static List<string> Attributes(ModuleView m, CustomAttributeHandleCollection handles, bool sort, string prefix = "attr ")
    {
        var lines = new List<string>();
        foreach (var h in handles)
            lines.Add(prefix + Attribute(m, h));
        if (sort)
            lines.Sort(StringComparer.Ordinal);
        return lines;
    }

    /// <summary>The text of one custom attribute (see <see cref="Attributes"/>).</summary>
    public static string Attribute(ModuleView m, CustomAttributeHandle handle)
    {
        var md = m.Md;
        var ca = md.GetCustomAttribute(handle);
        string type = AttributeType(m, ca);
        string text;
        try
        {
            var value = ca.DecodeValue(m.AttrTypes);
            var sb = new StringBuilder(type).Append('(');
            sb.Append(string.Join(", ", value.FixedArguments.Select(a => Argument(a))));
            sb.Append(')');
            if (value.NamedArguments.Length > 0)
            {
                sb.Append(" { ");
                sb.Append(string.Join(", ", value.NamedArguments.Select(n =>
                    (n.Kind == CustomAttributeNamedArgumentKind.Field ? "field " : "property ") + n.Name + " = " + Argument(n.Type, n.Value))));
                sb.Append(" }");
            }
            text = sb.ToString();
        }
        catch (Exception e) when (e is BadImageFormatException or InvalidOperationException or ArgumentException or NotSupportedException)
        {
            // Should not happen for compiler output; compare the raw blob instead (no --map inside it) and say so.
            byte[] blob = md.GetBlobBytes(ca.Value);
            text = $"{type} <undecoded blob {blob.Length} bytes sha256 {Hash(blob)[..16]}>";
            m.Warnings.Add($"{m.AssemblyName}: attribute {type} could not be decoded ({e.Message}); compared as a blob hash");
        }
        if (type == "System.Reflection.AssemblyInformationalVersionAttribute")
            text = SourceRevision.Replace(text, "");
        return text;
    }

    private static string AttributeType(ModuleView m, CustomAttribute ca)
    {
        var md = m.Md;
        switch (ca.Constructor.Kind)
        {
            case HandleKind.MethodDefinition:
                return m.Namer.Type(md.GetMethodDefinition((MethodDefinitionHandle)ca.Constructor).GetDeclaringType());
            case HandleKind.MemberReference:
                return m.Namer.Type(md.GetMemberReference((MemberReferenceHandle)ca.Constructor).Parent);
            default:
                return "<attribute ctor " + ca.Constructor.Kind + ">";
        }
    }

    private static string Argument(CustomAttributeTypedArgument<string> a) => Argument(a.Type, a.Value);

    private static string Argument(string type, object? value)
    {
        switch (value)
        {
            case null:
                return type + " null";
            case ImmutableArray<CustomAttributeTypedArgument<string>> array:
                return type + " { " + string.Join(", ", array.Select(Argument)) + " }";
            case string s when type == "System.Type":
                return "typeof(" + s + ")";
            case string s:
                return type + " " + MethodRenderer.Quote(s);
            case float f:
                return type + " " + f.ToString("R", CultureInfo.InvariantCulture);
            case double d:
                return type + " " + d.ToString("R", CultureInfo.InvariantCulture);
            case bool b:
                return type + " " + (b ? "true" : "false");
            case char c:
                return type + " " + MethodRenderer.Quote(c.ToString());
            case IFormattable f:
                return type + " " + f.ToString(null, CultureInfo.InvariantCulture);
            default:
                return type + " " + value;
        }
    }

    // ---- methods: generic parameters, parameters, attributes --------------------------------------------------------

    /// <summary>
    /// The metadata lines of a method that are not its body: generic parameters, parameters (and the return value row)
    /// and the method's own attributes.
    /// </summary>
    public static List<string> MethodMetadata(ModuleView m, MethodDefinition md, bool sort)
    {
        var lines = new List<string>();
        lines.AddRange(GenericParameters(m, md.GetGenericParameters(), "!!", sort));
        foreach (var ph in md.GetParameters())
        {
            var p = m.Md.GetParameter(ph);
            var attrs = Attributes(m, p.GetCustomAttributes(), sort, "  attr ");
            string flags = ParameterFlags(p.Attributes);
            if (p.SequenceNumber == 0)
            {
                // The return value row only exists for attributes / marshalling on the return value.
                if (attrs.Count == 0 && flags.Length == 0)
                    continue;
                lines.Add("return" + (flags.Length > 0 ? " " + flags : ""));
            }
            else
            {
                string text = $"param {p.SequenceNumber} {m.Md.GetString(p.Name)}" + (flags.Length > 0 ? " " + flags : "");
                if (!p.GetDefaultValue().IsNil)
                    text += " = " + Constant(m, p.GetDefaultValue());
                lines.Add(text);
            }
            lines.AddRange(attrs);
        }
        lines.AddRange(Attributes(m, md.GetCustomAttributes(), sort));
        return lines;
    }

    private static string ParameterFlags(ParameterAttributes a)
    {
        var parts = new List<string>();
        if ((a & ParameterAttributes.In) != 0) parts.Add("[in]");
        if ((a & ParameterAttributes.Out) != 0) parts.Add("[out]");
        if ((a & ParameterAttributes.Optional) != 0) parts.Add("[opt]");
        if ((a & ParameterAttributes.HasDefault) != 0) parts.Add("[hasdefault]");
        if ((a & ParameterAttributes.HasFieldMarshal) != 0) parts.Add("[marshal]");
        return string.Join(" ", parts);
    }

    /// <summary>"generic !0 T covariant class new() : System.IComparable`1&lt;!0&gt;" plus attribute lines.</summary>
    public static List<string> GenericParameters(ModuleView m, GenericParameterHandleCollection handles, string marker, bool sort)
    {
        var lines = new List<string>();
        foreach (var gh in handles)
        {
            var gp = m.Md.GetGenericParameter(gh);
            var sb = new StringBuilder($"generic {marker}{gp.Index} {m.Md.GetString(gp.Name)}");
            var a = gp.Attributes;
            if ((a & GenericParameterAttributes.VarianceMask) == GenericParameterAttributes.Covariant) sb.Append(" covariant");
            if ((a & GenericParameterAttributes.VarianceMask) == GenericParameterAttributes.Contravariant) sb.Append(" contravariant");
            if ((a & GenericParameterAttributes.ReferenceTypeConstraint) != 0) sb.Append(" class");
            if ((a & GenericParameterAttributes.NotNullableValueTypeConstraint) != 0) sb.Append(" struct");
            if ((a & GenericParameterAttributes.DefaultConstructorConstraint) != 0) sb.Append(" new()");
            if (((int)a & 0x20) != 0) sb.Append(" allows-ref-struct"); // GenericParameterAttributes.AllowByRefLike (C# 13)
            var constraints = new List<(string Text, List<string> Attrs)>();
            foreach (var ch in gp.GetConstraints())
            {
                var c = m.Md.GetGenericParameterConstraint(ch);
                constraints.Add((m.Namer.Type(c.Type), Attributes(m, c.GetCustomAttributes(), sort, "    attr ")));
            }
            if (sort)
                constraints.Sort((x, y) => string.CompareOrdinal(x.Text, y.Text));
            if (constraints.Count > 0)
                sb.Append(" : ").Append(string.Join(", ", constraints.Select(c => c.Text)));
            lines.Add(sb.ToString());
            lines.AddRange(Attributes(m, gp.GetCustomAttributes(), sort, "  attr "));
            foreach (var (text, attrs) in constraints.Where(c => c.Attrs.Count > 0))
            {
                lines.Add("  constraint " + text);
                lines.AddRange(attrs);
            }
        }
        return lines;
    }

    // ---- properties and events -------------------------------------------------------------------------------------

    /// <summary>
    /// One group per property: "property instance int32 Name() get=get_Name set=set_Name" (flags, default value and
    /// attribute lines below it). A group is kept together when the shape is sorted.
    /// </summary>
    public static List<List<string>> Properties(ModuleView m, TypeDefinitionHandle th, bool sort)
    {
        var md = m.Md;
        var groups = new List<List<string>>();
        foreach (var ph in md.GetTypeDefinition(th).GetProperties())
        {
            var p = md.GetPropertyDefinition(ph);
            var sig = p.DecodeSignature(m.Sig, null);
            var sb = new StringBuilder("property ");
            if (sig.Header.IsInstance) sb.Append("instance ");
            sb.Append(sig.ReturnType).Append(' ').Append(m.Namer.Member(th, md.GetString(p.Name)));
            sb.Append('(').Append(string.Join(",", sig.ParameterTypes)).Append(')');
            if ((p.Attributes & PropertyAttributes.SpecialName) != 0) sb.Append(" specialname");
            if ((p.Attributes & PropertyAttributes.RTSpecialName) != 0) sb.Append(" rtspecialname");
            if (!p.GetDefaultValue().IsNil) sb.Append(" = ").Append(Constant(m, p.GetDefaultValue()));
            var acc = p.GetAccessors();
            if (!acc.Getter.IsNil) sb.Append(" get=").Append(Accessor(m, acc.Getter));
            if (!acc.Setter.IsNil) sb.Append(" set=").Append(Accessor(m, acc.Setter));
            foreach (var other in acc.Others.Select(o => Accessor(m, o)).OrderBy(o => o, StringComparer.Ordinal))
                sb.Append(" other=").Append(other);
            var group = new List<string> { sb.ToString() };
            group.AddRange(Attributes(m, p.GetCustomAttributes(), sort, "  attr "));
            groups.Add(group);
        }
        return groups;
    }

    /// <summary>One group per event: "event System.Action Changed add=add_Changed remove=remove_Changed" + attributes.</summary>
    public static List<List<string>> Events(ModuleView m, TypeDefinitionHandle th, bool sort)
    {
        var md = m.Md;
        var groups = new List<List<string>>();
        foreach (var eh in md.GetTypeDefinition(th).GetEvents())
        {
            var e = md.GetEventDefinition(eh);
            var sb = new StringBuilder("event ").Append(m.Namer.Type(e.Type)).Append(' ').Append(m.Namer.Member(th, md.GetString(e.Name)));
            if ((e.Attributes & EventAttributes.SpecialName) != 0) sb.Append(" specialname");
            if ((e.Attributes & EventAttributes.RTSpecialName) != 0) sb.Append(" rtspecialname");
            var acc = e.GetAccessors();
            if (!acc.Adder.IsNil) sb.Append(" add=").Append(Accessor(m, acc.Adder));
            if (!acc.Remover.IsNil) sb.Append(" remove=").Append(Accessor(m, acc.Remover));
            if (!acc.Raiser.IsNil) sb.Append(" raise=").Append(Accessor(m, acc.Raiser));
            foreach (var other in acc.Others.Select(o => Accessor(m, o)).OrderBy(o => o, StringComparer.Ordinal))
                sb.Append(" other=").Append(other);
            var group = new List<string> { sb.ToString() };
            group.AddRange(Attributes(m, e.GetCustomAttributes(), sort, "  attr "));
            groups.Add(group);
        }
        return groups;
    }

    /// <summary>An accessor as its method key without the type ("get_Name() : int32"), so the mapping is unambiguous.</summary>
    private static string Accessor(ModuleView m, MethodDefinitionHandle h) => MethodRenderer.MethodKey(m, h);

    /// <summary>A constant (field / parameter / property default) as "TypeCode:hex bytes".</summary>
    public static string Constant(ModuleView m, ConstantHandle handle)
    {
        var c = m.Md.GetConstant(handle);
        return c.TypeCode + ":" + Convert.ToHexString(m.Md.GetBlobBytes(c.Value));
    }

    // ---- assembly and resources ------------------------------------------------------------------------------------

    /// <summary>
    /// The assembly-level lines: the assembly definition (name, version, culture, flags, public key hash), its
    /// attributes and the module's attributes.
    /// </summary>
    public static List<string> AssemblyMetadata(ModuleView m, bool sort)
    {
        var md = m.Md;
        var lines = new List<string>();
        if (md.IsAssembly)
        {
            var a = md.GetAssemblyDefinition();
            string key = a.PublicKey.IsNil ? "none" : Hash(md.GetBlobBytes(a.PublicKey))[..16];
            lines.Add($"assembly {md.GetString(a.Name)} version={a.Version} culture={md.GetString(a.Culture)} flags={a.Flags} "
                      + $"hash={a.HashAlgorithm} publickey={key}");
            lines.AddRange(Attributes(m, a.GetCustomAttributes(), sort));
        }
        lines.AddRange(Attributes(m, md.GetModuleDefinition().GetCustomAttributes(), sort, "module attr "));
        return lines;
    }

    /// <summary>One entry per manifest resource: visibility, where it lives and (embedded) size + SHA-256.</summary>
    public static IEnumerable<(string Name, List<string> Lines, string? Text)> Resources(ModuleView m)
    {
        var md = m.Md;
        foreach (var rh in md.ManifestResources)
        {
            var r = md.GetManifestResource(rh);
            string name = md.GetString(r.Name);
            var lines = new List<string> { "visibility " + ((r.Attributes & ManifestResourceAttributes.VisibilityMask) == ManifestResourceAttributes.Public ? "public" : "private") };
            string? text = null;
            if (r.Implementation.IsNil)
            {
                byte[]? bytes = EmbeddedBytes(m.PE, r.Offset);
                if (bytes == null)
                    lines.Add("embedded <unreadable>");
                else
                {
                    lines.Add($"embedded {bytes.Length} bytes sha256 {Hash(bytes)}");
                    text = AsText(bytes);
                }
            }
            else if (r.Implementation.Kind == HandleKind.AssemblyFile)
                lines.Add("linked file " + md.GetString(md.GetAssemblyFile((AssemblyFileHandle)r.Implementation).Name) + " offset " + r.Offset);
            else if (r.Implementation.Kind == HandleKind.AssemblyReference)
                lines.Add("in assembly " + md.GetString(md.GetAssemblyReference((AssemblyReferenceHandle)r.Implementation).Name));
            lines.AddRange(Attributes(m, r.GetCustomAttributes(), sort: false));
            yield return (name, lines, text);
        }
    }

    /// <summary>The bytes of an embedded resource: a 4-byte length, then the data, at its offset in the CLI resources.</summary>
    private static byte[]? EmbeddedBytes(PEReader pe, long offset)
    {
        var dir = pe.PEHeaders.CorHeader?.ResourcesDirectory;
        if (dir is not { } d || d.RelativeVirtualAddress == 0)
            return null;
        var block = pe.GetSectionData(d.RelativeVirtualAddress);
        if (offset < 0 || offset + 4 > block.Length)
            return null;
        var reader = block.GetReader((int)offset, block.Length - (int)offset);
        int length = reader.ReadInt32();
        if (length < 0 || length > reader.RemainingBytes)
            return null;
        return reader.ReadBytes(length);
    }

    /// <summary>The resource as text when it is valid UTF-8 without NUL characters (and not huge), else null.</summary>
    private static string? AsText(byte[] bytes)
    {
        if (bytes.Length > 8 * 1024 * 1024 || Array.IndexOf(bytes, (byte)0) >= 0)
            return null;
        try
        {
            string s = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
            return s.Length > 0 && s[0] == '﻿' ? s[1..] : s;
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    public static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}

/// <summary>
/// Type provider for <see cref="CustomAttribute.DecodeValue{TType}"/>: every type as the same normalised, mapped name
/// <see cref="Namer"/> gives it everywhere else, and the underlying type of enum arguments (needed to read their value
/// from the blob) resolved from this module, from a sibling assembly file of the input folder, from the .NET runtime
/// IlCompare runs on (framework enums), or else int32 (the underlying type of nearly every enum). A wrong guess makes
/// the blob unreadable, which is reported as a warning and compared by blob hash instead.
/// </summary>
internal sealed class AttributeTypeProvider : ICustomAttributeTypeProvider<string>
{
    private readonly ModuleView _m;
    private readonly SigProvider _sig;

    /// <summary>Returned type name → how to find its enum underlying type (filled as names are handed out).</summary>
    private readonly Dictionary<string, Func<PrimitiveTypeCode>> _enumLookups = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PrimitiveTypeCode?> _siblingCache = new(StringComparer.Ordinal);

    public AttributeTypeProvider(ModuleView m, SigProvider sig)
    {
        _m = m;
        _sig = sig;
    }

    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => _sig.GetPrimitiveType(typeCode);
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetSystemType() => "System.Type";
    public bool IsSystemType(string type) => type == "System.Type";

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        string name = _m.Namer.Type(handle);
        _enumLookups.TryAdd(name, () => LocalUnderlying(handle) ?? PrimitiveTypeCode.Int32);
        return name;
    }

    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        string name = _m.Namer.Type(handle);
        _enumLookups.TryAdd(name, () => ReferenceUnderlying(handle) ?? PrimitiveTypeCode.Int32);
        return name;
    }

    public string GetTypeFromSerializedName(string name)
    {
        string result = _m.Namer.SerializedType(name);
        if (name != null)
            _enumLookups.TryAdd(result, () =>
            {
                string typePart = Namer.SerializedTypePart(name);
                if (_m.Namer.FindByReflectionName(typePart) is { } local)
                    return LocalUnderlying(local) ?? PrimitiveTypeCode.Int32;
                string? asm = Namer.SerializedAssembly(name);
                return (asm != null ? SiblingUnderlying(asm, typePart) : RuntimeUnderlying(null, typePart)) ?? PrimitiveTypeCode.Int32;
            });
        return result;
    }

    public PrimitiveTypeCode GetUnderlyingEnumType(string type)
        => _enumLookups.TryGetValue(type, out var lookup) ? lookup() : PrimitiveTypeCode.Int32;

    /// <summary>The type of the "value__" field of an enum defined in this module.</summary>
    private PrimitiveTypeCode? LocalUnderlying(TypeDefinitionHandle handle) => Underlying(_m.Md, handle);

    private static PrimitiveTypeCode? Underlying(MetadataReader md, TypeDefinitionHandle handle)
    {
        foreach (var fh in md.GetTypeDefinition(handle).GetFields())
        {
            var fd = md.GetFieldDefinition(fh);
            if ((fd.Attributes & FieldAttributes.Static) != 0)
                continue;
            var reader = md.GetBlobReader(fd.Signature);
            reader.ReadSignatureHeader();
            return reader.ReadSignatureTypeCode() switch
            {
                SignatureTypeCode.SByte => PrimitiveTypeCode.SByte,
                SignatureTypeCode.Byte => PrimitiveTypeCode.Byte,
                SignatureTypeCode.Int16 => PrimitiveTypeCode.Int16,
                SignatureTypeCode.UInt16 => PrimitiveTypeCode.UInt16,
                SignatureTypeCode.Int32 => PrimitiveTypeCode.Int32,
                SignatureTypeCode.UInt32 => PrimitiveTypeCode.UInt32,
                SignatureTypeCode.Int64 => PrimitiveTypeCode.Int64,
                SignatureTypeCode.UInt64 => PrimitiveTypeCode.UInt64,
                SignatureTypeCode.Boolean => PrimitiveTypeCode.Boolean,
                SignatureTypeCode.Char => PrimitiveTypeCode.Char,
                _ => null,
            };
        }
        return null;
    }

    /// <summary>An enum referenced from another assembly: looked up in that assembly's file next to the input, if there.</summary>
    private PrimitiveTypeCode? ReferenceUnderlying(TypeReferenceHandle handle)
    {
        var md = _m.Md;
        var outer = handle;
        string reflectionName = "";
        while (true)
        {
            var tr = md.GetTypeReference(outer);
            string name = md.GetString(tr.Name);
            reflectionName = reflectionName.Length == 0 ? name : name + "+" + reflectionName;
            if (tr.ResolutionScope.Kind == HandleKind.TypeReference)
            {
                outer = (TypeReferenceHandle)tr.ResolutionScope;
                continue;
            }
            string ns = md.GetString(tr.Namespace);
            if (ns.Length > 0)
                reflectionName = ns + "." + reflectionName;
            if (tr.ResolutionScope.Kind != HandleKind.AssemblyReference)
                return null;
            string asm = md.GetString(md.GetAssemblyReference((AssemblyReferenceHandle)tr.ResolutionScope).Name);
            return SiblingUnderlying(asm, reflectionName);
        }
    }

    private PrimitiveTypeCode? SiblingUnderlying(string assembly, string reflectionName)
    {
        string key = assembly + "|" + reflectionName;
        if (_siblingCache.TryGetValue(key, out var cached))
            return cached;
        PrimitiveTypeCode? result = null;
        try
        {
            string? dir = File.Exists(_m.Origin) ? Path.GetDirectoryName(Path.GetFullPath(_m.Origin)) : null;
            string? file = dir == null ? null : Path.Combine(dir, assembly + ".dll");
            if (file != null && File.Exists(file))
            {
                using var pe = new PEReader(File.OpenRead(file));
                if (pe.HasMetadata)
                {
                    var md = pe.GetMetadataReader();
                    foreach (var th in md.TypeDefinitions)
                    {
                        if (ReflectionName(md, th) != reflectionName)
                            continue;
                        result = Underlying(md, th);
                        break;
                    }
                }
            }
        }
        catch (Exception e) when (e is IOException or BadImageFormatException or UnauthorizedAccessException)
        {
            result = null;
        }
        result ??= RuntimeUnderlying(assembly, reflectionName);
        _siblingCache[key] = result;
        return result;
    }

    /// <summary>
    /// A framework enum (e.g. System.Diagnostics.Tracing.EventKeywords, a long; EventChannel, a byte): asked from the
    /// .NET runtime IlCompare itself runs on. Type.GetType only resolves assemblies of the runtime / the tool's own
    /// context here (type forwarders included), never loads a file of the compared build, and returns null otherwise.
    /// </summary>
    private static PrimitiveTypeCode? RuntimeUnderlying(string? assembly, string reflectionName)
    {
        try
        {
            Type? t = (assembly != null ? Type.GetType(reflectionName + ", " + assembly, throwOnError: false) : null)
                      ?? Type.GetType(reflectionName, throwOnError: false);
            if (t == null || !t.IsEnum)
                return null;
            return Type.GetTypeCode(Enum.GetUnderlyingType(t)) switch
            {
                TypeCode.SByte => PrimitiveTypeCode.SByte,
                TypeCode.Byte => PrimitiveTypeCode.Byte,
                TypeCode.Int16 => PrimitiveTypeCode.Int16,
                TypeCode.UInt16 => PrimitiveTypeCode.UInt16,
                TypeCode.Int32 => PrimitiveTypeCode.Int32,
                TypeCode.UInt32 => PrimitiveTypeCode.UInt32,
                TypeCode.Int64 => PrimitiveTypeCode.Int64,
                TypeCode.UInt64 => PrimitiveTypeCode.UInt64,
                _ => null,
            };
        }
        catch (Exception e) when (e is IOException or BadImageFormatException or ArgumentException or TypeLoadException)
        {
            return null;
        }
    }

    private static string ReflectionName(MetadataReader md, TypeDefinitionHandle handle)
    {
        var td = md.GetTypeDefinition(handle);
        string name = md.GetString(td.Name);
        var declaring = td.GetDeclaringType();
        if (!declaring.IsNil)
            return ReflectionName(md, declaring) + "+" + name;
        string ns = md.GetString(td.Namespace);
        return ns.Length > 0 ? ns + "." + name : name;
    }
}
