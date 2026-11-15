// Splitter.cs: the in-memory core of SplitPartial. Given the text of one .cs file and a map, it plans which members
// go to which part, refuses unsafe moves, builds the new main file and the part files, and checks the result before
// anything is written. It never touches the disk (Runner.cs does that), so the self-test can drive it directly too.
//
// How a move works (all edits are plain text edits on the original file, so every byte that is not moved stays
// exactly as it was):
//   * a member is taken with its full span: leading trivia (blank lines, doc comments, "// ----" banners, research
//     notes) + the member + its trailing trivia (end of line). Members therefore always move as whole lines;
//   * the part file gets the original file header comment, the using directives, the same namespace form (block or
//     file-scoped) and the same indentation, then the class (and any containing classes) declared "partial" with
//     their original modifiers but without attributes, base lists or constraints (those stay in the main file);
//   * the main file loses the moved members and gains "partial" on the class (and on containing classes).
//
// Why some members are refused: the C# compiler emits field / auto-property / field-like-event initialisers into the
// static constructor (.cctor) and the instance constructors (.ctor) in syntax-tree order ACROSS partial files, so
// moving an initialised member to another file can change initialisation order. Initialised members, explicit
// static constructors and instance constructors therefore stay in the main file (docs/refactor-plan.md, "Partial
// files and the size guard").
//
// Member order is refused too: fields (const included), properties, indexers and events keep their declaration
// order in metadata, and reflection returns them in that order (GameTable<T> maps table columns through
// typeof(T).GetFields() / GetProperties(); the settings page (ServerSettings) walks WorldServerConfiguration's
// properties in order; System.Text.Json writes properties in order; EF Core builds its model and new migrations in
// entity property order). Moving one into a part file moves it behind every member of the main file, so they move only when the map
// lists them under "allowFieldMoves" (after checking nothing reads the type by reflection). The initialiser, struct
// and constructor rules above apply even then.

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SplitPartial;

/// <summary>Another .cs file that may hold a part of the same partial class (scanned from the project).</summary>
internal sealed record OtherFile(string Path, string Text);

/// <summary>A file the split produces: the new main file or one part file.</summary>
internal sealed record OutputFile(string Path, string Text);

/// <summary>What <see cref="Splitter.Split"/> found and built. Nothing in it is written when <see cref="Ok"/> is false.</summary>
internal sealed class SplitResult
{
    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();
    public List<string> Plan { get; } = new();
    public string? MainText { get; set; }
    public List<OutputFile> Parts { get; } = new();
    public bool Ok => Errors.Count == 0;
}

/// <summary>One direct member of the class being split.</summary>
internal sealed class MemberInfo
{
    public required int Index { get; init; }
    public required MemberDeclarationSyntax Node { get; init; }
    /// <summary>"method", "field", "const", "property", "class", ...: used in messages and the plan.</summary>
    public required string Kind { get; init; }
    /// <summary>The names a selector can use (several for "int a, b;").</summary>
    public required IReadOnlyList<string> Names { get; init; }
    /// <summary>Parameter types with whitespace removed; null for members without a parameter list.</summary>
    public IReadOnlyList<string>? ParamTypes { get; init; }
    /// <summary>The same parameters with their modifiers ("refint"); null without a parameter list.</summary>
    public IReadOnlyList<string>? ParamFull { get; init; }
    /// <summary>Normalised texts of the "// ----" banners in the leading trivia, in order.</summary>
    public required IReadOnlyList<string> Banners { get; init; }
    /// <summary>1-based first and last line of the full span (trivia included).</summary>
    public required int FirstLine { get; init; }
    public required int LastLine { get; init; }

    public int LineCount => LastLine - FirstLine + 1;

    /// <summary>"method Send(int, string)" for messages.</summary>
    public string Display
    {
        get
        {
            string name = Names.Count == 0 ? "(unnamed)" : string.Join(", ", Names);
            if (Node is BaseMethodDeclarationSyntax or IndexerDeclarationSyntax)
            {
                BaseParameterListSyntax? list = Node switch
                {
                    BaseMethodDeclarationSyntax m => m.ParameterList,
                    IndexerDeclarationSyntax ix => ix.ParameterList,
                    _ => null,
                };
                string ps = list == null ? "" : string.Join(", ", list.Parameters.Select(p => p.Type?.ToString() ?? p.ToString()));
                return $"{Kind} {name}({ps})";
            }
            return $"{Kind} {name}";
        }
    }
}

internal static class Splitter
{
    /// <summary>Preview, so the tool reads every syntax the compiler of the server projects accepts.</summary>
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    /// <summary>
    /// Plans and builds the split of <paramref name="sourceText"/> (the file at <paramref name="sourcePath"/>).
    /// <paramref name="otherFiles"/> are the other .cs files of the project that may hold parts of the same class;
    /// <paramref name="fileExists"/> tells whether a part file path is already taken.
    /// </summary>
    public static SplitResult Split(string sourcePath, string sourceText, SplitMap map,
        IReadOnlyList<OtherFile> otherFiles, Func<string, bool> fileExists)
    {
        var r = new SplitResult();
        SourceText text = SourceText.From(sourceText);
        SyntaxTree tree = CSharpSyntaxTree.ParseText(text, ParseOptions, sourcePath);
        CompilationUnitSyntax cu = tree.GetCompilationUnitRoot();
        Diagnostic? parseError = tree.GetDiagnostics().FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error);
        if (parseError != null)
        {
            r.Errors.Add($"{Path.GetFileName(sourcePath)} does not parse: {parseError}");
            return r;
        }

        string eol = Text.DetectEol(sourceText, out bool mixedEol);
        if (mixedEol)
            r.Warnings.Add($"{Path.GetFileName(sourcePath)} mixes CRLF and LF line endings; new lines use {(eol == "\r\n" ? "CRLF" : "LF")}");

        // ---- find the class --------------------------------------------------------------------------------------
        List<TypeDeclarationSyntax> candidates = cu.DescendantNodes().OfType<TypeDeclarationSyntax>()
            .Where(t => QualifiedName(t) == map.Class || QualifiedName(t).EndsWith("." + map.Class, StringComparison.Ordinal))
            .ToList();
        if (candidates.Count == 0)
        {
            r.Errors.Add($"class {map.Class} is not declared in {Path.GetFileName(sourcePath)}");
            return r;
        }
        if (candidates.Count > 1)
        {
            r.Errors.Add($"class {map.Class} is declared {candidates.Count} times in {Path.GetFileName(sourcePath)} "
                + $"({string.Join(", ", candidates.Select(QualifiedName))}); name it more precisely");
            return r;
        }
        TypeDeclarationSyntax target = candidates[0];
        // The target and the types that contain it, outermost first. All of them must be partial in every file.
        List<TypeDeclarationSyntax> typeChain = target.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Reverse().ToList();
        string chainName = string.Join(".", typeChain.Select(t => t.Identifier.Text));
        bool targetIsStruct = target is StructDeclarationSyntax
            || target is RecordDeclarationSyntax rec && rec.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);

        List<MemberInfo> members = target.Members.Select((m, i) => Describe(m, i, text)).ToList();

        // Members of the same class that already live in other files (other partial parts).
        Dictionary<string, List<string>> elsewhere = MembersInOtherParts(target, sourcePath, otherFiles);

        // ---- resolve the selectors -------------------------------------------------------------------------------
        var assigned = new Dictionary<int, string>();        // member index → part
        var reason = new Dictionary<int, string>();          // member index → the first selector that matched it
        var conflicts = new HashSet<int>();
        var partNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string part, List<string> selectors) in map.Parts)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(part, "^[A-Z][A-Za-z0-9]*$"))
                r.Errors.Add($"part name \"{part}\" must be a PascalCase identifier (it becomes {chainName}.<Part>.cs)");
            if (!partNames.Add(part))
                r.Errors.Add($"part name \"{part}\" differs from another part only by case");
            if (!map.Headers.TryGetValue(part, out string? summary) || string.IsNullOrWhiteSpace(summary))
                r.Errors.Add($"part {part} has no header summary (\"headers\": {{ \"{part}\": \"...\" }})");
            if (selectors.Count == 0)
                r.Errors.Add($"part {part} lists no selectors");

            foreach (string raw in selectors)
            {
                Selector? sel = Selector.Parse(raw, out string? selError);
                if (sel == null)
                {
                    r.Errors.Add($"part {part}: {selError}");
                    continue;
                }
                List<int> hits = Resolve(sel, members, part, r);
                if (hits.Count == 0)
                {
                    string? name = sel switch { NameSelector n => n.Name, SignatureSelector s => s.Name, _ => null };
                    if (name != null && elsewhere.TryGetValue(name, out List<string>? files))
                        r.Errors.Add($"part {part}: \"{raw}\" is already in another partial file part ({string.Join(", ", files.Select(Path.GetFileName))}); "
                            + "only members of the source file can be moved");
                    else if (sel is not SectionSelector || !r.Errors.Any(e => e.Contains(raw, StringComparison.Ordinal)))
                        r.Errors.Add($"part {part}: \"{raw}\" matched nothing in class {chainName}"
                            + (sel is SectionSelector ? $" (banners: {BannerList(members)})" : ""));
                    continue;
                }
                if (sel is NameSelector or SignatureSelector)
                {
                    string name = sel is NameSelector n ? n.Name : ((SignatureSelector)sel).Name;
                    if (elsewhere.TryGetValue(name, out List<string>? files))
                        r.Warnings.Add($"\"{raw}\": other members named {name} already live in {string.Join(", ", files.Select(Path.GetFileName))}; "
                            + "only the ones in the source file move");
                }
                foreach (int h in hits)
                {
                    if (assigned.TryGetValue(h, out string? already) && already != part)
                    {
                        if (conflicts.Add(h))
                            r.Errors.Add($"{members[h].Display} (line {members[h].FirstLine}) is matched by two parts: "
                                + $"{already} (\"{reason[h]}\") and {part} (\"{raw}\")");
                        continue;
                    }
                    assigned.TryAdd(h, part);
                    reason.TryAdd(h, raw);
                }
            }
        }
        foreach (string headerPart in map.Headers.Keys.Where(h => map.Parts.All(p => p.Part != h)))
            r.Warnings.Add($"headers.{headerPart} names no part");

        // ---- refuse unsafe moves ---------------------------------------------------------------------------------
        // Every preprocessor directive outside the file header, in file order: used to find members that sit inside
        // an #if block or after a #nullable line (moving those would change what they compile to).
        int headerEnd = HeaderEnd(cu);
        List<SyntaxTrivia> directives = cu.DescendantTrivia(descendIntoTrivia: false)
            .Where(t => t.IsDirective && t.SpanStart >= headerEnd).ToList();
        // "allowFieldMoves" must name members of this class that have a declaration order (else it is a typo).
        foreach (string allowed in map.AllowFieldMoves.OrderBy(a => a, StringComparer.Ordinal))
        {
            List<MemberInfo> named = members.Where(m => m.Names.Contains(allowed)).ToList();
            if (named.Count == 0)
                r.Errors.Add($"allowFieldMoves: \"{allowed}\" is not a member of class {chainName}");
            else if (!named.Any(HasDeclarationOrder))
                r.Errors.Add($"allowFieldMoves: \"{allowed}\" is a {named[0].Kind}, not a field / property / event (those need no opt-in)");
            else if (!named.Any(m => assigned.ContainsKey(m.Index)))
                r.Warnings.Add($"allowFieldMoves: \"{allowed}\" is listed but no part selects it");
        }
        foreach ((int index, string part) in assigned.OrderBy(a => a.Key))
        {
            string? refusal = Refusal(members[index], targetIsStruct, text, directives, map.AllowFieldMoves, chainName);
            if (refusal != null)
                r.Errors.Add($"refused: {members[index].Display} (line {members[index].FirstLine}, \"{reason[index]}\" -> {part}) is {refusal}");
        }

        // A section selector that pulls in refused members cannot be used as it is; print the members of that
        // section that could move, as selectors ready to paste into the map instead.
        foreach (var group in assigned.Where(a => reason[a.Key].StartsWith("section:", StringComparison.OrdinalIgnoreCase))
                     .GroupBy(a => (Selector: reason[a.Key], Part: a.Value)))
        {
            var movable = group.Select(a => members[a.Key]).OrderBy(m => m.Index)
                .Where(m => Refusal(m, targetIsStruct, text, directives, map.AllowFieldMoves, chainName) == null).ToList();
            if (movable.Count == group.Count())
                continue;
            string list = string.Join(", ", movable.Select(m => "\"" + SelectorFor(m, members) + "\""));
            r.Warnings.Add($"hint: the movable members of \"{group.Key.Selector}\" ({group.Key.Part}): [{list}]"
                + (movable.Count > 0 && movable[0].Banners.Count == 0 ? " (the banner stays with the first, refused member)" : ""));
        }

        // #pragma warning lines further down only change which warnings are shown, and the part files get only the
        // header ones: say so, since a moved member may now show (or hide) a warning.
        foreach (SyntaxTrivia d in directives.Where(t => t.IsKind(SyntaxKind.PragmaWarningDirectiveTrivia)))
        {
            if (assigned.Count > 0 && !assigned.Keys.Any(i => members[i].Node.FullSpan.Contains(d.SpanStart)))
                r.Warnings.Add($"line {text.Lines.GetLineFromPosition(d.SpanStart).LineNumber + 1}: \"{d.ToString().Trim()}\" "
                    + "is not copied to the part files; check the warnings of the moved members");
        }

        // A banner that moves with a member while the rest of its section stays behind.
        foreach ((int index, string part) in assigned)
        {
            MemberInfo m = members[index];
            if (m.Banners.Count == 0 || index + 1 >= members.Count || members[index + 1].Banners.Count > 0)
                continue;
            if (!assigned.TryGetValue(index + 1, out string? nextPart) || nextPart != part)
                r.Warnings.Add($"the banner \"{m.Banners[^1]}\" moves with {m.Display} to {part}, but the next member of "
                    + $"that section ({members[index + 1].Display}) {(nextPart == null ? "stays in the main file" : "goes to " + nextPart)}");
        }

        // ---- part files ------------------------------------------------------------------------------------------
        string dir = Path.GetDirectoryName(sourcePath) ?? "";
        var partPaths = new Dictionary<string, string>();
        foreach ((string part, _) in map.Parts)
        {
            string path = Path.Combine(dir, $"{chainName}.{part}.cs");
            partPaths[part] = path;
            if (fileExists(path))
                r.Errors.Add($"part {part}: {Path.GetFileName(path)} already exists; choose another part name or merge by hand");
            else if (!assigned.ContainsValue(part) && selectorsResolvedOk(part))
                r.Errors.Add($"part {part} matched no members");
        }
        bool selectorsResolvedOk(string part) => !r.Errors.Any(e => e.StartsWith($"part {part}:", StringComparison.Ordinal));

        string header;
        try
        {
            header = FileHeader(cu, eol);
        }
        catch (InvalidOperationException e)
        {
            r.Errors.Add(e.Message);
            header = "";
        }

        if (!r.Ok)
            return r;

        // ---- the plan --------------------------------------------------------------------------------------------
        string form = cu.Members.OfType<FileScopedNamespaceDeclarationSyntax>().Any() ? "file-scoped namespace"
            : target.Ancestors().OfType<NamespaceDeclarationSyntax>().Any() ? "block namespace" : "no namespace";
        r.Plan.Add($"{Path.GetFileName(sourcePath)}: class {chainName} ({form}, {(eol == "\r\n" ? "CRLF" : "LF")}, "
            + $"{(sourceText.Length > 0 ? "" : "empty, ")}{Text.LineCount(sourceText)} lines, {members.Count} members)");

        foreach ((string part, _) in map.Parts)
        {
            List<MemberInfo> moved = members.Where(m => assigned.TryGetValue(m.Index, out string? p) && p == part).ToList();
            string partText = BuildPart(cu, text, typeChain, members, moved, header, eol, map.Headers[part],
                Path.GetFileName(partPaths[part]), Path.GetFileName(sourcePath), sourceText.EndsWith('\n'));
            r.Parts.Add(new OutputFile(partPaths[part], partText));
            r.Plan.Add($"  part {part} -> {Path.GetFileName(partPaths[part])}: {moved.Count} members, "
                + $"{moved.Sum(m => m.LineCount)} member lines, {Text.LineCount(partText)} file lines");
            foreach (MemberInfo m in moved)
                r.Plan.Add($"    L{m.FirstLine,-5} {m.LineCount,5} lines  {m.Display}   <- \"{reason[m.Index]}\"");
        }

        r.MainText = BuildMain(text, typeChain, members, assigned.Keys.ToHashSet());
        r.Plan.Add($"  main {Path.GetFileName(sourcePath)}: keeps {members.Count - assigned.Count} members, "
            + $"{Text.LineCount(sourceText)} -> {Text.LineCount(r.MainText)} lines");

        // ---- check before anything is written ----------------------------------------------------------------------
        foreach (string problem in Verify(sourcePath, sourceText, r.MainText, r.Parts, typeChain))
            r.Errors.Add("internal check failed: " + problem);
        return r;
    }

    // ==== selectors ===================================================================================================

    private static List<int> Resolve(Selector sel, List<MemberInfo> members, string part, SplitResult r)
    {
        switch (sel)
        {
            case NameSelector n:
                return members.Where(m => m.Names.Contains(n.Name)).Select(m => m.Index).ToList();

            case SignatureSelector s:
                return members.Where(m => m.Names.Contains(s.Name) && m.ParamTypes != null
                        && m.ParamTypes.Count == s.Parameters.Count
                        && s.Parameters.Select((p, i) => p == m.ParamTypes[i] || p == m.ParamFull![i]).All(ok => ok))
                    .Select(m => m.Index).ToList();

            case SectionSelector sec:
            {
                // Every (member, banner position) whose banner text matches: exact first, then a unique prefix.
                var all = members.SelectMany(m => m.Banners.Select((b, bi) => (m, b, last: bi == m.Banners.Count - 1))).ToList();
                var exact = all.Where(x => string.Equals(x.b, sec.Banner, StringComparison.OrdinalIgnoreCase)).ToList();
                var found = exact.Count > 0 ? exact
                    : all.Where(x => x.b.StartsWith(sec.Banner, StringComparison.OrdinalIgnoreCase)).ToList();
                if (found.Count == 0)
                    return [];
                if (found.Count > 1)
                {
                    r.Errors.Add($"part {part}: \"{sec.Raw}\" is ambiguous: banners at lines "
                        + string.Join(", ", found.Select(f => $"{f.m.FirstLine} (\"{f.b}\")")));
                    return [];
                }
                (MemberInfo start, string banner, bool isLast) = found[0];
                if (!isLast)
                {
                    r.Errors.Add($"part {part}: \"{sec.Raw}\" is an empty section (another banner follows \"{banner}\" directly)");
                    return [];
                }
                var run = new List<int> { start.Index };
                for (int i = start.Index + 1; i < members.Count && members[i].Banners.Count == 0; i++)
                    run.Add(i);
                return run;
            }
        }
        return [];
    }

    /// <summary>The shortest selector that picks exactly this member: its name, or its signature for an overload.</summary>
    private static string SelectorFor(MemberInfo m, List<MemberInfo> members)
    {
        string name = m.Names.Count > 0 ? m.Names[0] : "";
        if (members.Count(x => x.Names.Contains(name)) == 1 || m.ParamTypes == null)
            return name;
        BaseParameterListSyntax? list = m.Node switch
        {
            BaseMethodDeclarationSyntax b => b.ParameterList,
            IndexerDeclarationSyntax ix => ix.ParameterList,
            _ => null,
        };
        return $"{name}({string.Join(", ", list!.Parameters.Select(p => p.Type?.ToString() ?? ""))})";
    }

    private static string BannerList(List<MemberInfo> members)
    {
        var banners = members.SelectMany(m => m.Banners).Select(b => "\"" + b + "\"").ToList();
        return banners.Count == 0 ? "none" : string.Join(", ", banners);
    }

    /// <summary>
    /// Members whose declaration order is visible through reflection: fields (const included), field-like events,
    /// properties, indexers and events with accessors.
    /// </summary>
    private static bool HasDeclarationOrder(MemberInfo m) => m.Node is BaseFieldDeclarationSyntax or BasePropertyDeclarationSyntax;

    /// <summary>Why a member may not move, or null when it may.</summary>
    private static string? Refusal(MemberInfo m, bool targetIsStruct, SourceText text, List<SyntaxTrivia> directives,
        IReadOnlySet<string> allowFieldMoves, string className)
    {
        const string order = "(initialisers run in syntax-tree order across partial files; it stays in the main file)";
        switch (m.Node)
        {
            case FieldDeclarationSyntax f when !f.Modifiers.Any(SyntaxKind.ConstKeyword):
                if (f.Declaration.Variables.Any(v => v.Initializer != null))
                    return "a field with an initialiser " + order;
                if (targetIsStruct && !f.Modifiers.Any(SyntaxKind.StaticKeyword))
                    return "an instance field of a struct (field order across partial struct files is undefined, CS0282)";
                break;
            case PropertyDeclarationSyntax p:
                if (p.Initializer != null)
                    return "an auto-property with an initialiser " + order;
                if (targetIsStruct && !p.Modifiers.Any(SyntaxKind.StaticKeyword) && IsAutoProperty(p))
                    return "an instance auto-property of a struct (its backing field is a struct field, CS0282)";
                break;
            case EventFieldDeclarationSyntax e:
                if (e.Declaration.Variables.Any(v => v.Initializer != null))
                    return "an event with an initialiser " + order;
                if (targetIsStruct && !e.Modifiers.Any(SyntaxKind.StaticKeyword))
                    return "an instance field-like event of a struct (its backing field is a struct field, CS0282)";
                break;
            case ConstructorDeclarationSyntax c:
                return c.Modifiers.Any(SyntaxKind.StaticKeyword)
                    ? "an explicit static constructor (it stays next to the static initialisers in the main file)"
                    : "an instance constructor (it stays next to the field initialisers in the main file)";
        }

        // Member order (see the file header): only with the map's explicit opt-in.
        if (HasDeclarationOrder(m) && !m.Names.All(allowFieldMoves.Contains))
        {
            string article = m.Kind is "event" or "indexer" ? "an" : "a";
            return $"{article} {m.Kind}: its declaration order is behaviour for types read by reflection (GameTable<T> "
                + "columns via GetFields / GetProperties, the settings page, System.Text.Json output, EF Core model and "
                + "migration order), and moving it to a part file changes that order. If nothing reads "
                + $"{className} by reflection, list {string.Join(", ", m.Names.Select(n => "\"" + n + "\""))} under "
                + "\"allowFieldMoves\" in the map, and run IlCompare on this type without --ignore-order (or with --keep-order)";
        }

        SyntaxTrivia directive = m.Node.GetLeadingTrivia().FirstOrDefault(t => t.IsDirective);
        if (directive.IsDirective)
            return $"preceded by the directive \"{directive.ToString().Trim()}\" in its leading trivia (move it by hand)";

        // Conditional compilation: a member between #if and #endif would lose its condition in the part file.
        int depth = 0;
        foreach (SyntaxTrivia d in directives.Where(d => d.SpanStart < m.Node.FullSpan.Start))
        {
            if (d.IsKind(SyntaxKind.IfDirectiveTrivia))
                depth++;
            else if (d.IsKind(SyntaxKind.EndIfDirectiveTrivia))
                depth--;
        }
        if (depth > 0)
            return "inside an #if block (the part file would compile it unconditionally)";
        // A #nullable line above the member changes its nullable context (and the nullable metadata it compiles to);
        // the part file starts in the project's default context.
        SyntaxTrivia nullable = directives.LastOrDefault(d => d.IsKind(SyntaxKind.NullableDirectiveTrivia) && d.SpanStart < m.Node.FullSpan.Start);
        if (nullable.IsDirective)
            return $"after the directive \"{nullable.ToString().Trim()}\" (line {text.Lines.GetLineFromPosition(nullable.SpanStart).LineNumber + 1}); "
                + "its nullable context would change";

        TextSpan span = m.Node.FullSpan;
        if (text.Lines.GetLineFromPosition(span.Start).Start != span.Start)
            return "on a line it shares with the code before it (put it on its own line first)";
        if (span.End != text.Length && text.Lines.GetLineFromPosition(span.End).Start != span.End)
            return "on a line it shares with the code after it (put it on its own line first)";
        return null;
    }

    private static bool IsAutoProperty(PropertyDeclarationSyntax p) =>
        p.AccessorList != null && p.AccessorList.Accessors.All(a => a.Body == null && a.ExpressionBody == null);

    // ==== member description ==========================================================================================

    private static MemberInfo Describe(MemberDeclarationSyntax m, int index, SourceText text)
    {
        (string kind, IReadOnlyList<string> names, BaseParameterListSyntax? ps) = KindAndNames(m);

        List<string>? types = ps?.Parameters.Select(p => Text.Squash(p.Type?.ToString() ?? "")).ToList();
        List<string>? full = ps?.Parameters.Select(p => Text.Squash(string.Join(" ", p.Modifiers.Select(t => t.Text)) + (p.Type?.ToString() ?? ""))).ToList();
        List<string> banners = m.GetLeadingTrivia()
            .Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) && Banners.IsBanner(t.ToString()))
            .Select(t => Banners.Normalise(t.ToString()))
            .ToList();

        return new MemberInfo
        {
            Index = index,
            Node = m,
            Kind = kind,
            Names = names,
            ParamTypes = types,
            ParamFull = full,
            Banners = banners,
            FirstLine = text.Lines.GetLineFromPosition(m.FullSpan.Start).LineNumber + 1,
            LastLine = text.Lines.GetLineFromPosition(Math.Max(m.FullSpan.Start, m.FullSpan.End - 1)).LineNumber + 1,
        };
    }

    /// <summary>Kind word, selectable names and parameter list (if any) of a member.</summary>
    private static (string Kind, IReadOnlyList<string> Names, BaseParameterListSyntax? Params) KindAndNames(MemberDeclarationSyntax m) =>
        m switch
        {
            MethodDeclarationSyntax x => ("method", [x.Identifier.Text], x.ParameterList),
            ConstructorDeclarationSyntax x => (x.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static constructor" : "constructor", [x.Identifier.Text], x.ParameterList),
            DestructorDeclarationSyntax x => ("finalizer", ["~" + x.Identifier.Text], x.ParameterList),
            PropertyDeclarationSyntax x => ("property", [x.Identifier.Text], null),
            IndexerDeclarationSyntax x => ("indexer", ["this"], x.ParameterList),
            EventDeclarationSyntax x => ("event", [x.Identifier.Text], null),
            EventFieldDeclarationSyntax x => ("event", x.Declaration.Variables.Select(v => v.Identifier.Text).ToList(), null),
            FieldDeclarationSyntax x => (x.Modifiers.Any(SyntaxKind.ConstKeyword) ? "const" : "field",
                x.Declaration.Variables.Select(v => v.Identifier.Text).ToList(), null),
            OperatorDeclarationSyntax x => ("operator", ["operator" + x.OperatorToken.Text], x.ParameterList),
            ConversionOperatorDeclarationSyntax x => ("conversion", ["operator " + x.ImplicitOrExplicitKeyword.Text], x.ParameterList),
            DelegateDeclarationSyntax x => ("delegate", [x.Identifier.Text], null),
            EnumDeclarationSyntax x => ("enum", [x.Identifier.Text], null),
            RecordDeclarationSyntax x => (x.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "record struct" : "record", [x.Identifier.Text], null),
            TypeDeclarationSyntax x => (x.Keyword.Text, [x.Identifier.Text], null),
            _ => (m.Kind().ToString(), Array.Empty<string>(), null),
        };

    /// <summary>"Ns.Inner.Outer.Type": namespaces and containing types, dot-separated.</summary>
    private static string QualifiedName(BaseTypeDeclarationSyntax t)
    {
        IEnumerable<string> ns = t.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n => n.Name.ToString());
        IEnumerable<string> types = t.AncestorsAndSelf().OfType<BaseTypeDeclarationSyntax>().Reverse().Select(x => x.Identifier.Text);
        return string.Join(".", ns.Concat(types));
    }

    /// <summary>
    /// Identity of a type across files: namespaces + containing types + generic arity. Two partial declarations of
    /// one class have the same key.
    /// </summary>
    private static string TypeKey(TypeDeclarationSyntax t)
    {
        IEnumerable<string> ns = t.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n => Text.Squash(n.Name.ToString()));
        IEnumerable<string> types = t.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Reverse()
            .Select(x => x.Identifier.Text + "`" + (x.TypeParameterList?.Parameters.Count ?? 0));
        return string.Join(".", ns) + "+" + string.Join("+", types);
    }

    /// <summary>Member name → the other files where a member of that name of the same class is declared.</summary>
    private static Dictionary<string, List<string>> MembersInOtherParts(TypeDeclarationSyntax target, string sourcePath,
        IReadOnlyList<OtherFile> otherFiles)
    {
        var result = new Dictionary<string, List<string>>();
        string key = TypeKey(target);
        foreach (OtherFile other in otherFiles)
        {
            if (string.Equals(Path.GetFullPath(other.Path), Path.GetFullPath(sourcePath), StringComparison.OrdinalIgnoreCase))
                continue;
            SyntaxTree otherTree = CSharpSyntaxTree.ParseText(other.Text, ParseOptions, other.Path);
            SourceText otherText = otherTree.GetText();
            CompilationUnitSyntax root = otherTree.GetCompilationUnitRoot();
            foreach (TypeDeclarationSyntax t in root.DescendantNodes().OfType<TypeDeclarationSyntax>().Where(t => TypeKey(t) == key))
            {
                foreach (MemberInfo m in t.Members.Select((x, i) => Describe(x, i, otherText)))
                {
                    foreach (string name in m.Names)
                    {
                        if (!result.TryGetValue(name, out List<string>? files))
                            result[name] = files = new List<string>();
                        if (!files.Contains(other.Path))
                            files.Add(other.Path);
                    }
                }
            }
        }
        return result;
    }

    // ==== building the files ==========================================================================================

    /// <summary>Position where the file header ends (the first token of the file, or the cut described below).</summary>
    private static int HeaderEnd(CompilationUnitSyntax cu) => cu.GetFirstToken(includeZeroWidth: true).SpanStart;

    /// <summary>
    /// The comment block at the top of the file (licence, file description, #nullable / #pragma lines), ending with a
    /// line ending, or "" when there is none. When the file starts directly with a type (no usings, no namespace), the
    /// header is only what comes before the first blank line: the rest is the type's own doc comment.
    /// </summary>
    private static string FileHeader(CompilationUnitSyntax cu, string eol)
    {
        SyntaxToken first = cu.GetFirstToken(includeZeroWidth: true);
        bool startsWithDirectiveOrNamespace = first.Parent is UsingDirectiveSyntax or ExternAliasDirectiveSyntax
            or BaseNamespaceDeclarationSyntax || first.Parent?.Parent is UsingDirectiveSyntax;
        List<SyntaxTrivia> trivia = first.LeadingTrivia.ToList();
        if (!startsWithDirectiveOrNamespace)
        {
            int cut = -1;
            for (int i = 1; i < trivia.Count; i++)
            {
                // A blank line: an end of line directly after another (optionally with whitespace between).
                if (trivia[i].IsKind(SyntaxKind.EndOfLineTrivia)
                    && (trivia[i - 1].IsKind(SyntaxKind.EndOfLineTrivia)
                        || trivia[i - 1].IsKind(SyntaxKind.WhitespaceTrivia) && i >= 2 && trivia[i - 2].IsKind(SyntaxKind.EndOfLineTrivia)))
                {
                    cut = i;
                    break;
                }
            }
            trivia = cut < 0 ? [] : trivia.Take(cut).ToList();
        }

        // Directives anywhere before the first token: #if / #region / #define would wrap the whole file, and a
        // #nullable / #pragma line that is not part of the copied header (it sits between the header and the type)
        // would be lost from the part files. Both need a human.
        foreach (SyntaxTrivia t in first.LeadingTrivia.Where(t => t.IsDirective))
        {
            bool copied = trivia.Contains(t);
            if (!t.IsKind(SyntaxKind.NullableDirectiveTrivia) && !t.IsKind(SyntaxKind.PragmaWarningDirectiveTrivia) || !copied)
                throw new InvalidOperationException($"the top of the file holds the directive \"{t.ToString().Trim()}\"; split this file by hand");
        }

        string header = string.Concat(trivia.Select(t => t.ToFullString()));
        header = Text.StripLeadingBlankLines(header).TrimEnd();
        return header.Length == 0 ? "" : header + eol;
    }

    /// <summary>Indentation of the line that holds <paramref name="position"/>: the whitespace before the token.</summary>
    private static string IndentOf(SourceText text, int position)
    {
        TextLine line = text.Lines.GetLineFromPosition(position);
        string before = text.ToString(TextSpan.FromBounds(line.Start, position));
        int n = 0;
        while (n < before.Length && (before[n] == ' ' || before[n] == '\t'))
            n++;
        return before[..n];
    }

    /// <summary>"public static partial class Name&lt;T&gt;": the original modifiers plus partial, no attributes or base list.</summary>
    private static string PartialDeclarationLine(TypeDeclarationSyntax t, SourceText text)
    {
        SyntaxToken firstToken = t.Modifiers.Count > 0 ? t.Modifiers[0] : t.Keyword;
        var mods = t.Modifiers.Select(m => m.Text).ToList();
        if (!t.Modifiers.Any(SyntaxKind.PartialKeyword))
            mods.Add("partial");
        string keyword = t is RecordDeclarationSyntax r && !r.ClassOrStructKeyword.IsKind(SyntaxKind.None)
            ? "record " + r.ClassOrStructKeyword.Text
            : t.Keyword.Text;
        return IndentOf(text, firstToken.SpanStart) + string.Join(" ", mods) + " " + keyword + " " + t.Identifier.Text
            + (t.TypeParameterList?.ToString() ?? "");
    }

    /// <summary>Using / extern alias lines of a compilation unit or namespace, each with its original indentation.</summary>
    private static List<string> UsingLines(SyntaxList<ExternAliasDirectiveSyntax> externs, SyntaxList<UsingDirectiveSyntax> usings, SourceText text)
    {
        var lines = externs.Select(e => IndentOf(text, e.SpanStart) + e.ToString()).ToList();
        // A global using applies to the whole project already; repeating it in the part file would only add a warning.
        lines.AddRange(usings.Where(u => !u.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
            .Select(u => IndentOf(text, u.SpanStart) + u.ToString()));
        return lines;
    }

    private static string BuildPart(CompilationUnitSyntax cu, SourceText text, List<TypeDeclarationSyntax> typeChain,
        List<MemberInfo> members, List<MemberInfo> moved, string header, string eol, string summary, string partFileName, string mainFileName,
        bool endsWithEol)
    {
        var sb = new StringBuilder();
        void Line(string s) => sb.Append(s).Append(eol);

        if (header.Length > 0)
        {
            sb.Append(header);
            Line("");
        }
        TypeDeclarationSyntax target = typeChain[^1];
        string what = target is RecordDeclarationSyntax ? "record" : target.Keyword.Text;
        Line($"// {partFileName}: part of the partial {what} {string.Join(".", typeChain.Select(t => t.Identifier.Text))} "
            + $"(main file: {mainFileName}).");
        Line("//");
        foreach (string l in Text.WrapComment(summary, ""))
            Line(l);
        Line("");

        List<string> topUsings = UsingLines(cu.Externs, cu.Usings, text);
        if (topUsings.Count > 0)
        {
            topUsings.ForEach(Line);
            Line("");
        }

        // Containers from the outermost namespace down to the class, each opened with its original indentation.
        var closers = new List<string>();
        foreach (SyntaxNode container in typeChain[0].Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse()
                     .Cast<SyntaxNode>().Concat(typeChain))
        {
            switch (container)
            {
                case FileScopedNamespaceDeclarationSyntax fs:
                {
                    Line(IndentOf(text, fs.NamespaceKeyword.SpanStart) + "namespace " + fs.Name + ";");
                    Line("");
                    List<string> u = UsingLines(fs.Externs, fs.Usings, text);
                    if (u.Count > 0)
                    {
                        u.ForEach(Line);
                        Line("");
                    }
                    break;
                }
                case NamespaceDeclarationSyntax ns:
                {
                    Line(IndentOf(text, ns.NamespaceKeyword.SpanStart) + "namespace " + ns.Name);
                    Line(IndentOf(text, ns.OpenBraceToken.SpanStart) + "{");
                    List<string> u = UsingLines(ns.Externs, ns.Usings, text);
                    if (u.Count > 0)
                    {
                        u.ForEach(Line);
                        Line("");
                    }
                    closers.Add(IndentOf(text, ns.CloseBraceToken.SpanStart) + "}");
                    break;
                }
                case TypeDeclarationSyntax t:
                    Line(PartialDeclarationLine(t, text));
                    Line(IndentOf(text, t.OpenBraceToken.SpanStart) + "{");
                    closers.Add(IndentOf(text, t.CloseBraceToken.SpanStart) + "}");
                    break;
            }
        }

        // The members, verbatim (their own indentation and line endings), in source order. The first loses the blank
        // lines that separated it from its predecessor in the main file. A member whose original predecessor stays
        // behind gets as many blank lines as the gap had (max of its own and the first skipped member's), so a
        // member that directly followed a kept one does not end up glued to the previous moved member.
        for (int i = 0; i < moved.Count; i++)
        {
            string memberText = moved[i].Node.ToFullString();
            if (i == 0)
                memberText = Text.StripLeadingBlankLines(memberText);
            else if (moved[i].Index != moved[i - 1].Index + 1)
            {
                int gap = Text.LeadingBlankLines(members[moved[i - 1].Index + 1].Node.ToFullString()).Lines;
                int own = Text.LeadingBlankLines(memberText).Lines;
                for (int b = own; b < gap; b++)
                    sb.Append(eol);
            }
            sb.Append(memberText);
            if (!memberText.EndsWith('\n'))
                sb.Append(eol);   // the last member of a file without a final line ending
        }

        for (int i = closers.Count - 1; i >= 0; i--)
            Line(closers[i]);

        string result = sb.ToString();
        return endsWithEol ? result : result[..^eol.Length];
    }

    /// <summary>The main file: moved members cut out, "partial" added where missing, nothing else changed.</summary>
    private static string BuildMain(SourceText text, List<TypeDeclarationSyntax> typeChain, List<MemberInfo> members,
        HashSet<int> moved)
    {
        var edits = new List<(int Start, int End, string Insert)>();
        foreach (TypeDeclarationSyntax t in typeChain.Where(t => !t.Modifiers.Any(SyntaxKind.PartialKeyword)))
            edits.Add((t.Keyword.SpanStart, t.Keyword.SpanStart, "partial "));
        foreach (int i in moved)
        {
            int start = members[i].Node.FullSpan.Start;
            // The first member of a run of moved members that sits between two kept members: keep enough of its
            // leading blank lines that the kept members around the gap stay separated as much as they were
            // (blank lines after the cut = max of the run's and the next kept member's).
            bool runStart = i > 0 && !moved.Contains(i - 1);
            int next = i;
            while (next < members.Count && moved.Contains(next))
                next++;
            if (runStart && next < members.Count)
            {
                string runText = members[i].Node.ToFullString();
                int runBlanks = Text.LeadingBlankLines(runText).Lines;
                int nextBlanks = Text.LeadingBlankLines(members[next].Node.ToFullString()).Lines;
                int keep = Math.Max(0, runBlanks - nextBlanks);
                start += Text.LeadingBlankLines(runText, keep).Chars;
            }
            edits.Add((start, members[i].Node.FullSpan.End, ""));
        }

        // When the first members move out, the new first member must not start with more blank lines than the old
        // first member did (otherwise a blank line would follow the opening brace).
        MemberInfo? firstKept = members.FirstOrDefault(m => !moved.Contains(m.Index));
        if (firstKept != null && moved.Contains(0))
        {
            int allowed = Text.LeadingBlankLines(members[0].Node.ToFullString()).Lines;
            string keptText = firstKept.Node.ToFullString();
            int have = Text.LeadingBlankLines(keptText).Lines;
            if (have > allowed)
            {
                int chars = Text.LeadingBlankLines(keptText, have - allowed).Chars;
                edits.Add((firstKept.Node.FullSpan.Start, firstKept.Node.FullSpan.Start + chars, ""));
            }
        }

        string original = text.ToString();
        var sb = new StringBuilder(original.Length);
        int pos = 0;
        foreach ((int start, int end, string insert) in edits.OrderBy(e => e.Start).ThenBy(e => e.End))
        {
            if (start < pos)
                throw new InvalidOperationException($"overlapping edits at offset {start}");
            sb.Append(original, pos, start - pos).Append(insert);
            pos = end;
        }
        sb.Append(original, pos, original.Length - pos);
        return sb.ToString();
    }

    // ==== verification ================================================================================================

    /// <summary>
    /// Checks the outputs against the input: every output parses; every type of the chain is partial in every output;
    /// the multiset of members (exact text without outer trivia) over the outputs equals the input's; every comment of
    /// the input is still present.
    /// </summary>
    internal static List<string> Verify(string sourcePath, string sourceText, string mainText, IReadOnlyList<OutputFile> parts,
        List<TypeDeclarationSyntax> typeChain)
    {
        var problems = new List<string>();
        var chainKeys = typeChain.Select(TypeKey).ToHashSet();
        var outputs = new List<(string Path, string Text)> { (sourcePath, mainText) };
        outputs.AddRange(parts.Select(p => (p.Path, p.Text)));

        var outTrees = new List<CompilationUnitSyntax>();
        foreach ((string path, string body) in outputs)
        {
            SyntaxTree t = CSharpSyntaxTree.ParseText(body, ParseOptions, path);
            Diagnostic? err = t.GetDiagnostics().FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error);
            if (err != null)
                problems.Add($"{Path.GetFileName(path)} does not re-parse: {err}");
            CompilationUnitSyntax root = t.GetCompilationUnitRoot();
            outTrees.Add(root);
            foreach (TypeDeclarationSyntax td in root.DescendantNodes().OfType<TypeDeclarationSyntax>().Where(x => chainKeys.Contains(TypeKey(x))))
            {
                if (!td.Modifiers.Any(SyntaxKind.PartialKeyword))
                    problems.Add($"{Path.GetFileName(path)}: {td.Identifier.Text} is not partial");
            }
        }

        CompilationUnitSyntax input = CSharpSyntaxTree.ParseText(sourceText, ParseOptions, sourcePath).GetCompilationUnitRoot();
        List<string> before = MemberKeys(input, chainKeys);
        List<string> after = outTrees.SelectMany(t => MemberKeys(t, chainKeys)).ToList();
        before.Sort(StringComparer.Ordinal);
        after.Sort(StringComparer.Ordinal);
        if (!before.SequenceEqual(after))
        {
            var lost = before.Except(after).Take(3).Select(Short);
            var gained = after.Except(before).Take(3).Select(Short);
            problems.Add($"member multiset differs ({before.Count} in, {after.Count} out); missing: [{string.Join("; ", lost)}], "
                + $"extra: [{string.Join("; ", gained)}]");
        }

        Dictionary<string, int> commentsIn = CommentCounts(input);
        Dictionary<string, int> commentsOut = new();
        foreach (CompilationUnitSyntax t in outTrees)
            foreach ((string c, int n) in CommentCounts(t))
                commentsOut[c] = commentsOut.GetValueOrDefault(c) + n;
        foreach ((string c, int n) in commentsIn)
        {
            if (commentsOut.GetValueOrDefault(c) < n)
                problems.Add($"comment lost: {Short(c)}");
        }
        return problems;

        static string Short(string s) => s.Length <= 80 ? s.ReplaceLineEndings(" ") : s[..80].ReplaceLineEndings(" ") + "...";
    }

    /// <summary>
    /// The members of a file as "kind|text" keys: the direct members of every type of the chain (except the chain types
    /// themselves, which are containers) plus every other top-level member of the file.
    /// </summary>
    private static List<string> MemberKeys(CompilationUnitSyntax root, HashSet<string> chainKeys)
    {
        var keys = new List<string>();
        void Visit(SyntaxList<MemberDeclarationSyntax> list)
        {
            foreach (MemberDeclarationSyntax m in list)
            {
                if (m is BaseNamespaceDeclarationSyntax ns)
                    Visit(ns.Members);
                else if (m is TypeDeclarationSyntax td && chainKeys.Contains(TypeKey(td)))
                    Visit(td.Members);
                else
                    keys.Add(m.Kind() + "|" + m.ToString());
            }
        }
        Visit(root.Members);
        return keys;
    }

    private static Dictionary<string, int> CommentCounts(CompilationUnitSyntax root)
    {
        var counts = new Dictionary<string, int>();
        foreach (SyntaxTrivia t in root.DescendantTrivia(descendIntoTrivia: false))
        {
            if (t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia)
                || t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            {
                string key = t.ToFullString().TrimEnd();
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }
        }
        return counts;
    }
}
