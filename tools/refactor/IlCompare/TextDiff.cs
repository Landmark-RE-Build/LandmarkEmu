// TextDiff: a small line diff for the --resource-diff report (changed text resources such as JSON or XML tables).
//
// The common first and last lines are trimmed, the middle is diffed with a longest-common-subsequence table (when it
// is small enough: at most 4 million line pairs; otherwise the whole middle is shown as removed + added), and the
// result is printed as unified-diff hunks: "@@ -a,n +b,m @@", " " common, "-" base only, "+" new only, 3 lines of
// context. At most 400 output lines; the rest is summarised in one line.

namespace IlCompare;

internal static class TextDiff
{
    private const int Context = 3;
    private const int MaxOutput = 400;
    private const long MaxCells = 4_000_000;

    public static List<string> Unified(string baseText, string newText)
    {
        string[] a = Lines(baseText), b = Lines(newText);
        var ops = Script(a, b);
        var output = new List<string>();
        // Hunks: every changed op with Context ops around it; overlapping or touching ranges merge.
        var hunks = new List<(int Start, int End)>();
        for (int i = 0; i < ops.Count; i++)
        {
            if (ops[i].Op == ' ')
                continue;
            int start = Math.Max(0, i - Context), end = Math.Min(ops.Count, i + Context + 1);
            if (hunks.Count > 0 && start <= hunks[^1].End)
                hunks[^1] = (hunks[^1].Start, Math.Max(hunks[^1].End, end));
            else
                hunks.Add((start, end));
        }
        foreach (var (start, end) in hunks)
        {
            if (output.Count >= MaxOutput)
            {
                int left = ops.Skip(start).Count(o => o.Op != ' ');
                output.Add($"... (diff cut after {MaxOutput} lines; {left} more changed lines not shown)");
                break;
            }
            int aCount = ops.Skip(start).Take(end - start).Count(o => o.Op != '+');
            int bCount = ops.Skip(start).Take(end - start).Count(o => o.Op != '-');
            output.Add($"@@ -{ops[start].A + 1},{aCount} +{ops[start].B + 1},{bCount} @@");
            for (int k = start; k < end; k++)
                output.Add(ops[k].Op + " " + (ops[k].Op == '+' ? b[ops[k].B] : a[ops[k].A]));
        }
        if (output.Count == 0)
            output.Add("(the texts are equal line by line; the bytes differ, e.g. line endings or a BOM)");
        return output;
    }

    private static string[] Lines(string s)
    {
        var lines = s.Replace("\r\n", "\n").Split('\n');
        return lines.Length > 0 && lines[^1].Length == 0 ? lines[..^1] : lines;
    }

    /// <summary>The edit script: one op per line, with the line index in a (base) and b (new) at that point.</summary>
    private static List<(char Op, int A, int B)> Script(string[] a, string[] b)
    {
        var ops = new List<(char, int, int)>();
        int prefix = 0;
        while (prefix < a.Length && prefix < b.Length && a[prefix] == b[prefix]) prefix++;
        int suffix = 0;
        while (suffix < a.Length - prefix && suffix < b.Length - prefix && a[^(suffix + 1)] == b[^(suffix + 1)]) suffix++;
        for (int k = 0; k < prefix; k++) ops.Add((' ', k, k));

        int n = a.Length - prefix - suffix, m = b.Length - prefix - suffix;
        if ((long)n * m <= MaxCells && n > 0 && m > 0)
        {
            // lcs[i, j] = LCS length of a[prefix+i..] and b[prefix+j..]
            var lcs = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    lcs[i, j] = a[prefix + i] == b[prefix + j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            int x = 0, y = 0;
            while (x < n || y < m)
            {
                if (x < n && y < m && a[prefix + x] == b[prefix + y]) { ops.Add((' ', prefix + x, prefix + y)); x++; y++; }
                else if (y < m && (x == n || lcs[x, y + 1] >= lcs[x + 1, y])) { ops.Add(('+', prefix + x, prefix + y)); y++; }
                else { ops.Add(('-', prefix + x, prefix + y)); x++; }
            }
        }
        else
        {
            for (int k = 0; k < n; k++) ops.Add(('-', prefix + k, prefix));
            for (int k = 0; k < m; k++) ops.Add(('+', prefix + n, prefix + k));
        }
        for (int k = 0; k < suffix; k++) ops.Add((' ', a.Length - suffix + k, b.Length - suffix + k));
        return ops;
    }
}
