// MethodRenderer: renders one method (and the field list of a type) as build-independent text lines.
//
// A method becomes:
//     flags: public static hidebysig            (skipped with --bodies-only)
//     param 1 count [opt] [hasdefault] = I4:05000000   parameter metadata, generic parameters and attributes
//     attr System.ObsoleteAttribute(string "x")         (MetadataRenderer; also skipped with --bodies-only)
//     maxstack 3
//     locals init: [0] int32, [1] string
//     IL_0000: ldarg.0
//     IL_0001: brtrue.s -> +3                   branch targets: relative instruction index, never byte offsets
//     IL_0002: call void Ns.T::M(int32)          tokens: resolved, mapped, normalised names
//     IL_0003: ldstr "text"                      string literals: the text itself
//     IL_0004: ldtoken field <PrivateImplementationDetails>::A1B2 [data 16 bytes sha256 …]  RVA data: content hash
//     try IL_0000..IL_0005 catch System.Exception handler IL_0006..IL_0009
// Two methods are identical when all of their lines are equal.

using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Security.Cryptography;
using System.Text;

namespace IlCompare;

internal static class MethodRenderer
{
    /// <summary>Text key of a method: "Type::Name`n(params) : ret" (normalised and mapped).</summary>
    public static string MethodKey(ModuleView m, MethodDefinitionHandle handle)
    {
        var md = m.Md.GetMethodDefinition(handle);
        var sig = md.DecodeSignature(m.Sig, null);
        string name = m.Namer.Member(md.GetDeclaringType(), m.Md.GetString(md.Name));
        string arity = sig.GenericParameterCount > 0 ? "`" + sig.GenericParameterCount : "";
        return name + arity + "(" + string.Join(",", sig.ParameterTypes) + ") : " + sig.ReturnType;
    }

    /// <summary>
    /// All comparison lines of a method: flags, then (MetadataRenderer.MethodMetadata) generic parameters with their
    /// constraints, parameter names / flags / default values and every attribute of the method, its return value and
    /// its parameters, then the body. With --bodies-only the flags and that metadata are left out.
    /// </summary>
    public static List<string> Render(ModuleView m, MethodDefinitionHandle handle, bool bodiesOnly, bool sortAttributes)
    {
        var md = m.Md.GetMethodDefinition(handle);
        var lines = new List<string>();
        if (!bodiesOnly)
        {
            lines.Add("flags: " + Namer.MethodFlags(md.Attributes, md.ImplAttributes));
            lines.AddRange(MetadataRenderer.MethodMetadata(m, md, sortAttributes));
        }
        if (md.RelativeVirtualAddress == 0)
        {
            lines.Add("no body");
            return lines;
        }

        var body = m.PE.GetMethodBody(md.RelativeVirtualAddress);
        lines.Add("maxstack " + body.MaxStack);
        if (!body.LocalSignature.IsNil)
        {
            var locals = m.Md.GetStandaloneSignature(body.LocalSignature).DecodeLocalSignature(m.Sig, null);
            lines.Add("locals" + (body.LocalVariablesInitialized ? " init" : "") + ": "
                      + string.Join(", ", locals.Select((t, i) => $"[{i}] {t}")));
        }

        var code = ILReader.Decode(body.GetILBytes());
        // byte offset → instruction index (the end of the code maps to code.Count, used by region ends)
        var index = new Dictionary<int, int>(code.Count + 1);
        for (int i = 0; i < code.Count; i++)
            index[code[i].Offset] = i;
        index[body.Size] = code.Count;
        string Idx(int offset) => index.TryGetValue(offset, out int i) ? $"IL_{i:D4}" : $"IL_?{offset:X4}";
        string Rel(int from, int offset) => index.TryGetValue(offset, out int i) ? (i - from >= 0 ? "+" : "") + (i - from) : $"?{offset:X4}";

        for (int i = 0; i < code.Count; i++)
        {
            var ins = code[i];
            var sb = new StringBuilder();
            sb.Append($"IL_{i:D4}: ").Append(ins.Op.Name);
            switch (ins.Op.OperandType)
            {
                case OperandType.InlineNone:
                    break;
                case OperandType.ShortInlineBrTarget:
                case OperandType.InlineBrTarget:
                    sb.Append(" -> ").Append(Rel(i, ins.Target));
                    break;
                case OperandType.InlineSwitch:
                    sb.Append(" (").Append(string.Join(", ", ins.SwitchTargets!.Select(t => Rel(i, t)))).Append(')');
                    break;
                case OperandType.ShortInlineI:
                case OperandType.InlineI:
                case OperandType.InlineI8:
                case OperandType.ShortInlineVar:
                case OperandType.InlineVar:
                    sb.Append(' ').Append(ins.Int);
                    break;
                case OperandType.ShortInlineR:
                    sb.Append(' ').Append(((float)ins.Real).ToString("R")).Append($" (0x{(uint)ins.Int:X8})");
                    break;
                case OperandType.InlineR:
                    sb.Append(' ').Append(ins.Real.ToString("R")).Append($" (0x{ins.Int:X16})");
                    break;
                case OperandType.InlineString:
                    sb.Append(' ').Append(Quote(m.Md.GetUserString(MetadataTokens.UserStringHandle(ins.Token & 0xFFFFFF))));
                    break;
                case OperandType.InlineSig:
                {
                    var sig = m.Md.GetStandaloneSignature((StandaloneSignatureHandle)MetadataTokens.EntityHandle(ins.Token))
                        .DecodeMethodSignature(m.Sig, null);
                    sb.Append(" method ").Append(sig.ReturnType).Append(" *(").Append(string.Join(",", sig.ParameterTypes)).Append(')');
                    break;
                }
                case OperandType.InlineTok:
                {
                    var h = MetadataTokens.EntityHandle(ins.Token);
                    string kind = h.Kind switch
                    {
                        HandleKind.TypeDefinition or HandleKind.TypeReference or HandleKind.TypeSpecification => "type ",
                        HandleKind.FieldDefinition => "field ",
                        HandleKind.MemberReference when m.Md.GetMemberReference((MemberReferenceHandle)h).GetKind() == MemberReferenceKind.Field => "field ",
                        _ => "method ",
                    };
                    sb.Append(' ').Append(kind).Append(Token(m, h));
                    break;
                }
                default: // InlineMethod, InlineField, InlineType
                    sb.Append(' ').Append(Token(m, MetadataTokens.EntityHandle(ins.Token)));
                    break;
            }
            lines.Add(sb.ToString());
        }

        foreach (var r in body.ExceptionRegions)
        {
            var sb = new StringBuilder();
            sb.Append($"try {Idx(r.TryOffset)}..{Idx(r.TryOffset + r.TryLength)} ");
            switch (r.Kind)
            {
                case ExceptionRegionKind.Catch: sb.Append("catch ").Append(m.Namer.Type(r.CatchType)); break;
                case ExceptionRegionKind.Filter: sb.Append("filter ").Append(Idx(r.FilterOffset)); break;
                case ExceptionRegionKind.Finally: sb.Append("finally"); break;
                case ExceptionRegionKind.Fault: sb.Append("fault"); break;
            }
            sb.Append($" handler {Idx(r.HandlerOffset)}..{Idx(r.HandlerOffset + r.HandlerLength)}");
            lines.Add(sb.ToString());
        }
        return lines;
    }

    /// <summary>Readable name of a token operand: method, field or type (all normalised and mapped).</summary>
    public static string Token(ModuleView m, EntityHandle h)
    {
        var md = m.Md;
        switch (h.Kind)
        {
            case HandleKind.TypeDefinition:
            case HandleKind.TypeReference:
            case HandleKind.TypeSpecification:
                return m.Namer.Type(h);

            case HandleKind.MethodDefinition:
                return MethodToken(m, h, null);

            case HandleKind.FieldDefinition:
            {
                var def = md.GetFieldDefinition((FieldDefinitionHandle)h);
                var decl = def.GetDeclaringType();
                string text = def.DecodeSignature(m.Sig, null) + " " + m.Namer.Type(decl) + "::" + m.Namer.Member(decl, md.GetString(def.Name));
                if ((def.Attributes & FieldAttributes.HasFieldRVA) != 0)
                    text += " " + RvaData(m, def);
                return text;
            }

            case HandleKind.MemberReference:
            {
                var mr = md.GetMemberReference((MemberReferenceHandle)h);
                if (mr.GetKind() != MemberReferenceKind.Field)
                    return MethodToken(m, h, null);
                var (parent, name) = MemberRefOwner(m, mr);
                return mr.DecodeFieldSignature(m.Sig, null) + " " + parent + "::" + name;
            }

            case HandleKind.MethodSpecification:
            {
                // a generic method instantiation: the method plus its type arguments
                var spec = md.GetMethodSpecification((MethodSpecificationHandle)h);
                var args = spec.DecodeSignature(m.Sig, null);
                return MethodToken(m, spec.Method, "<" + string.Join(",", args) + ">");
            }

            default:
                return $"<{h.Kind} 0x{MetadataTokens.GetToken(h):X8}>";
        }
    }

    /// <summary>Text of a method token (MethodDef or method MemberRef), optionally with generic arguments.</summary>
    private static string MethodToken(ModuleView m, EntityHandle h, string? genericArgs)
    {
        var md = m.Md;
        if (h.Kind == HandleKind.MethodDefinition)
        {
            var def = md.GetMethodDefinition((MethodDefinitionHandle)h);
            var decl = def.GetDeclaringType();
            return MethodText(def.DecodeSignature(m.Sig, null), m.Namer.Type(decl), m.Namer.Member(decl, md.GetString(def.Name)), genericArgs);
        }
        var mr = md.GetMemberReference((MemberReferenceHandle)h);
        var (parent, name) = MemberRefOwner(m, mr);
        return MethodText(mr.DecodeMethodSignature(m.Sig, null), parent, name, genericArgs);
    }

    /// <summary>
    /// Declaring-type text and normalised member name of a MemberRef. When the parent is a type of this module (a
    /// TypeDef, or a generic instantiation of one) the member name is normalised like a definition name.
    /// </summary>
    private static (string Parent, string Name) MemberRefOwner(ModuleView m, MemberReference mr)
    {
        var md = m.Md;
        string rawName = md.GetString(mr.Name);
        string parent;
        TypeDefinitionHandle? localDecl = null;
        switch (mr.Parent.Kind)
        {
            case HandleKind.TypeDefinition:
                localDecl = (TypeDefinitionHandle)mr.Parent;
                parent = m.Namer.Type(mr.Parent);
                break;
            case HandleKind.TypeSpecification:
                localDecl = m.Namer.GenericDefinitionOf((TypeSpecificationHandle)mr.Parent);
                parent = m.Namer.Type(mr.Parent);
                break;
            case HandleKind.TypeReference:
                parent = m.Namer.Type(mr.Parent);
                break;
            case HandleKind.MethodDefinition: // vararg call site: the parent is the method itself
                localDecl = md.GetMethodDefinition((MethodDefinitionHandle)mr.Parent).GetDeclaringType();
                parent = m.Namer.Type(localDecl.Value);
                break;
            case HandleKind.ModuleReference:
                parent = "[module " + md.GetString(md.GetModuleReference((ModuleReferenceHandle)mr.Parent).Name) + "]";
                break;
            default:
                parent = "<" + mr.Parent.Kind + ">";
                break;
        }
        return (parent, localDecl is { } ld ? m.Namer.Member(ld, rawName) : rawName);
    }

    private static string MethodText(MethodSignature<string> sig, string declaringType, string name, string? genericArgs)
    {
        var sb = new StringBuilder();
        if (sig.Header.IsInstance) sb.Append("instance ");
        if (sig.Header.CallingConvention == SignatureCallingConvention.VarArgs) sb.Append("vararg ");
        sb.Append(sig.ReturnType).Append(' ').Append(declaringType).Append("::").Append(name);
        if (genericArgs != null) sb.Append(genericArgs);
        else if (sig.GenericParameterCount > 0) sb.Append('`').Append(sig.GenericParameterCount);
        sb.Append('(').Append(string.Join(",", sig.ParameterTypes)).Append(')');
        return sb.ToString();
    }

    /// <summary>"[data N bytes sha256 xxxxxxxxxxxxxxxx]" for a field with RVA data (array / span initialisers).</summary>
    public static string RvaData(ModuleView m, FieldDefinition def)
    {
        int rva = def.GetRelativeVirtualAddress();
        int size = FieldDataSize(m, def);
        if (rva == 0 || size <= 0)
            return "[data size unknown]";
        var block = m.PE.GetSectionData(rva);
        var bytes = block.GetContent(0, Math.Min(size, block.Length));
        string hash = Convert.ToHexString(SHA256.HashData(bytes.AsSpan()))[..16].ToLowerInvariant();
        return $"[data {size} bytes sha256 {hash}]";
    }

    private static int FieldDataSize(ModuleView m, FieldDefinition def)
    {
        var reader = m.Md.GetBlobReader(def.Signature);
        reader.ReadSignatureHeader();
        var code = reader.ReadSignatureTypeCode();
        switch (code)
        {
            case SignatureTypeCode.Boolean: case SignatureTypeCode.SByte: case SignatureTypeCode.Byte: return 1;
            case SignatureTypeCode.Char: case SignatureTypeCode.Int16: case SignatureTypeCode.UInt16: return 2;
            case SignatureTypeCode.Int32: case SignatureTypeCode.UInt32: case SignatureTypeCode.Single: return 4;
            case SignatureTypeCode.Int64: case SignatureTypeCode.UInt64: case SignatureTypeCode.Double: return 8;
            case SignatureTypeCode.TypeHandle:
            {
                var t = reader.ReadTypeHandle();
                if (t.Kind == HandleKind.TypeDefinition)
                    return m.Md.GetTypeDefinition((TypeDefinitionHandle)t).GetLayout().Size;
                return 0;
            }
            default:
                return 0;
        }
    }

    /// <summary>C#-style quoted string with control characters escaped.</summary>
    public static string Quote(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20 || (c >= 0x7F && c < 0xA0)) sb.Append($"\\u{(int)c:X4}");
                    else sb.Append(c);
                    break;
            }
        }
        return sb.Append('"').ToString();
    }
}
