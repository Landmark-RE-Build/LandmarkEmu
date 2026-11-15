// Report: renders a CompareResult as Markdown (written with --report, otherwise printed to stdout).
//
// Layout: the counts table, then every changed entry with its first differing line and a few lines of context
// ("-" = base, "+" = new, " " = common lines before the difference), then the only-in-base / only-in-new keys, the
// assembly pairing and the naming warnings. With --resource-diff a changed text resource also gets a line diff of
// its content (unified-diff style hunks, 3 lines of context).

using System.Text;

namespace IlCompare;

internal static class Report
{
    private const int ContextBefore = 3;
    private const int ContextAfter = 4;

    public static string Markdown(CompareResult r, string baseInput, string newInput, CompareOptions o)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# IlCompare report").AppendLine();
        sb.AppendLine($"- base: `{baseInput}`");
        sb.AppendLine($"- new: `{newInput}`");
        sb.AppendLine($"- options: ignore-order={o.IgnoreOrder}, bodies-only={o.BodiesOnly}, pool={o.Pool}, resource-diff={o.ResourceDiff}"
                      + (o.KeepOrder.Count > 0 ? ", keep-order " + string.Join(", ", o.KeepOrder.Select(k => $"`{k}`")) : "")
                      + (o.Map.Count > 0 && o.Map.Count <= 20 ? ", map " + string.Join(", ", o.Map.Select(p => $"`{p.Old}={p.New}`")) : "")
                      + (o.Map.Count > 20 ? $", {o.Map.Count} map entries" : ""));
        sb.AppendLine($"- result: **{(r.HasDifferences ? "DIFFERENT" : "IDENTICAL")}**").AppendLine();

        sb.AppendLine("| | count |").AppendLine("|---|---:|");
        sb.AppendLine($"| methods compared | {r.MethodsCompared} |");
        sb.AppendLine($"| identical | {r.MethodsIdentical} |");
        sb.AppendLine($"| changed | {r.MethodsChanged} |");
        sb.AppendLine($"| only in base | {r.MethodsOnlyInBase} |");
        sb.AppendLine($"| only in new | {r.MethodsOnlyInNew} |");
        sb.AppendLine($"| types compared (shape: flags, base, interfaces, fields) | {r.TypesCompared} |");
        sb.AppendLine($"| types changed | {r.TypesChanged} |");
        sb.AppendLine($"| types only in base / only in new | {r.TypesOnlyInBase} / {r.TypesOnlyInNew} |");
        if (!o.IgnoreOrder || o.KeepOrder.Count > 0)
            sb.AppendLine($"| member order changed (of {r.OrderCompared} user types) | {r.OrderChanged} |");
        sb.AppendLine($"| assembly metadata + resources compared | {r.MetadataCompared} |");
        sb.AppendLine($"| assembly metadata + resources changed | {r.MetadataChanged} |");
        sb.AppendLine($"| assembly metadata + resources only in base / only in new | {r.MetadataOnlyInBase} / {r.MetadataOnlyInNew} |");
        sb.AppendLine($"| assemblies compared / byte-identical | {r.AssembliesCompared.Count} / {r.AssembliesByteIdentical.Count} |");
        sb.AppendLine($"| assemblies only in base / only in new | {r.AssembliesOnlyInBase.Count} / {r.AssembliesOnlyInNew.Count} |");
        sb.AppendLine($"| naming warnings | {r.Warnings.Count} |").AppendLine();

        Section(sb, "Changed methods", r.Changed.Where(d => d.Kind == EntryKind.Method));
        Section(sb, "Changed types", r.Changed.Where(d => d.Kind == EntryKind.Shape));
        Section(sb, "Changed member order", r.Changed.Where(d => d.Kind == EntryKind.Order));
        Section(sb, "Changed assembly metadata", r.Changed.Where(d => d.Kind == EntryKind.Assembly));
        Section(sb, "Changed resources", r.Changed.Where(d => d.Kind == EntryKind.Resource), o.ResourceDiff);

        List(sb, "Only in base", r.OnlyInBase);
        List(sb, "Only in new", r.OnlyInNew);
        List(sb, "Assemblies only in base", r.AssembliesOnlyInBase);
        List(sb, "Assemblies only in new", r.AssembliesOnlyInNew);
        List(sb, "Assemblies compared", r.AssembliesCompared);
        List(sb, "Assemblies byte-identical (skipped)", r.AssembliesByteIdentical);
        List(sb, "Warnings", r.Warnings);
        return sb.ToString();
    }

    /// <summary>The short summary printed to stdout.</summary>
    public static string Summary(CompareResult r) =>
        $"IlCompare: {(r.HasDifferences ? "DIFFERENT" : "IDENTICAL")}: methods {r.MethodsCompared} compared, {r.MethodsIdentical} identical, "
        + $"{r.MethodsChanged} changed, {r.MethodsOnlyInBase} only in base, {r.MethodsOnlyInNew} only in new; "
        + $"types {r.TypesCompared} compared, {r.TypesChanged} changed, {r.TypesOnlyInBase}/{r.TypesOnlyInNew} only in base/new; "
        + $"order changes {r.OrderChanged}; metadata/resources {r.MetadataCompared} compared, {r.MetadataChanged} changed, "
        + $"{r.MetadataOnlyInBase}/{r.MetadataOnlyInNew} only in base/new; assemblies {r.AssembliesCompared.Count} compared, {r.AssembliesByteIdentical.Count} byte-identical, "
        + $"{r.AssembliesOnlyInBase.Count}/{r.AssembliesOnlyInNew.Count} only in base/new; warnings {r.Warnings.Count}";

    private static void Section(StringBuilder sb, string title, IEnumerable<Difference> diffs, bool textDiff = false)
    {
        var list = diffs.ToList();
        if (list.Count == 0)
            return;
        sb.AppendLine($"## {title} ({list.Count})").AppendLine();
        foreach (var d in list)
        {
            sb.AppendLine($"### {Code(d.Key)}").AppendLine();
            sb.AppendLine($"First difference at line {d.Index + 1} (base {d.Base.Count} lines, new {d.New.Count} lines):").AppendLine();
            sb.AppendLine("```diff");
            for (int i = Math.Max(0, d.Index - ContextBefore); i < d.Index; i++)
                sb.AppendLine("  " + d.Base[i]);
            for (int i = d.Index; i < Math.Min(d.Base.Count, d.Index + ContextAfter); i++)
                sb.AppendLine("- " + d.Base[i]);
            for (int i = d.Index; i < Math.Min(d.New.Count, d.Index + ContextAfter); i++)
                sb.AppendLine("+ " + d.New[i]);
            sb.AppendLine("```").AppendLine();

            // When the first difference is in the header (flags, maxstack, locals), also show the first differing
            // instruction, which is usually what explains the change.
            if (d.Kind == EntryKind.Method && d.Index < d.Base.Count && !d.Base[d.Index].StartsWith("IL_", StringComparison.Ordinal))
            {
                var baseCode = d.Base.Where(IsInstruction).ToList();
                var newCode = d.New.Where(IsInstruction).ToList();
                int first = Comparison.FirstDifference(baseCode, newCode);
                if (first >= 0)
                {
                    sb.AppendLine($"First differing instruction: IL_{first:D4}").AppendLine();
                    sb.AppendLine("```diff");
                    for (int i = Math.Max(0, first - ContextBefore); i < first; i++)
                        sb.AppendLine("  " + baseCode[i]);
                    for (int i = first; i < Math.Min(baseCode.Count, first + ContextAfter); i++)
                        sb.AppendLine("- " + baseCode[i]);
                    for (int i = first; i < Math.Min(newCode.Count, first + ContextAfter); i++)
                        sb.AppendLine("+ " + newCode[i]);
                    sb.AppendLine("```").AppendLine();
                }
                else
                    sb.AppendLine("The instructions themselves are identical.").AppendLine();
            }

            if (textDiff)
            {
                if (d.BaseText != null && d.NewText != null)
                {
                    sb.AppendLine("Content diff:").AppendLine();
                    sb.AppendLine("```diff");
                    foreach (var line in TextDiff.Unified(d.BaseText, d.NewText))
                        sb.AppendLine(line);
                    sb.AppendLine("```").AppendLine();
                }
                else
                    sb.AppendLine("(not shown as text: at least one side is not UTF-8 text)").AppendLine();
            }
        }
    }

    private static bool IsInstruction(string line) => line.StartsWith("IL_", StringComparison.Ordinal);

    /// <summary>Inline code that survives backticks inside the text (generic arity "`1").</summary>
    private static string Code(string s) => s.Contains('`') ? "`` " + s + " ``" : "`" + s + "`";

    private static void List(StringBuilder sb, string title, List<string> items)
    {
        if (items.Count == 0)
            return;
        sb.AppendLine($"## {title} ({items.Count})").AppendLine();
        foreach (var item in items)
            sb.AppendLine($"- {Code(item)}");
        sb.AppendLine();
    }
}
