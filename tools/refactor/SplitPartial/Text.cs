// Text.cs: small text helpers shared by the splitter: file encoding (UTF-8 with or without BOM), line-ending
// detection, blank-line handling, comment wrapping and the "// ----" section banner rules.

using System.Text;
using System.Text.RegularExpressions;

namespace SplitPartial;

/// <summary>Reads and writes source files as UTF-8, remembering whether the file started with a BOM.</summary>
internal static class FileCodec
{
    private static readonly byte[] Bom = [0xEF, 0xBB, 0xBF];

    /// <summary>Strict decoder: a file that is not valid UTF-8 is an error, never silently rewritten.</summary>
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Decodes file bytes; the BOM (if any) is reported, not kept in the text.</summary>
    public static (string Text, bool Bom) Decode(byte[] bytes)
    {
        bool bom = bytes.Length >= 3 && bytes[0] == Bom[0] && bytes[1] == Bom[1] && bytes[2] == Bom[2];
        int skip = bom ? 3 : 0;
        return (Utf8.GetString(bytes, skip, bytes.Length - skip), bom);
    }

    /// <summary>Encodes text as UTF-8, with a BOM in front when <paramref name="bom"/> is set.</summary>
    public static byte[] Encode(string text, bool bom)
    {
        byte[] body = Utf8.GetBytes(text);
        return bom ? [.. Bom, .. body] : body;
    }

    public static (string Text, bool Bom) Read(string path) => Decode(File.ReadAllBytes(path));

    public static void Write(string path, string text, bool bom) => File.WriteAllBytes(path, Encode(text, bom));
}

/// <summary>Plain string helpers.</summary>
internal static class Text
{
    /// <summary>Removes all whitespace: used to compare type names written with different spacing.</summary>
    public static string Squash(string s) => Regex.Replace(s, @"\s+", "");

    /// <summary>
    /// The file's line ending: CRLF when at least as many lines end in CRLF as in a bare LF, LF otherwise.
    /// <paramref name="mixed"/> is set when both kinds occur.
    /// </summary>
    public static string DetectEol(string text, out bool mixed)
    {
        int crlf = 0, lf = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] != '\n')
                continue;
            if (i > 0 && text[i - 1] == '\r')
                crlf++;
            else
                lf++;
        }
        mixed = crlf > 0 && lf > 0;
        if (crlf == 0 && lf == 0)
            return "\r\n";   // a one-line file: .cs files in this repository are CRLF (.gitattributes)
        return crlf >= lf ? "\r\n" : "\n";
    }

    /// <summary>
    /// Length of the run of blank (whitespace-only) lines at the start of <paramref name="s"/>, stopping after
    /// <paramref name="max"/> lines. Returns the number of lines found and the number of characters they cover.
    /// </summary>
    public static (int Lines, int Chars) LeadingBlankLines(string s, int max = int.MaxValue)
    {
        int i = 0, lines = 0;
        while (lines < max)
        {
            int nl = s.IndexOf('\n', i);
            if (nl < 0 || !string.IsNullOrWhiteSpace(s[i..nl]))
                break;
            i = nl + 1;
            lines++;
        }
        return (lines, i);
    }

    /// <summary>Removes whitespace-only lines at the start of <paramref name="s"/>.</summary>
    public static string StripLeadingBlankLines(string s) => s[LeadingBlankLines(s).Chars..];

    /// <summary>Number of lines in <paramref name="s"/> (a final line ending does not start a new line).</summary>
    public static int LineCount(string s)
    {
        if (s.Length == 0)
            return 0;
        int n = s.Count(c => c == '\n');
        return s.EndsWith('\n') ? n : n + 1;
    }

    /// <summary>
    /// Wraps a summary into "// " comment lines no wider than <paramref name="width"/> columns. A line break in
    /// the summary starts a new paragraph, separated by an empty "//" line.
    /// </summary>
    public static IEnumerable<string> WrapComment(string summary, string indent, int width = 120)
    {
        string[] paragraphs = summary.Replace("\r\n", "\n").Split('\n');
        bool first = true;
        foreach (string paragraph in paragraphs)
        {
            if (string.IsNullOrWhiteSpace(paragraph))
                continue;
            if (!first)
                yield return indent + "//";
            first = false;

            string line = "";
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length > 0 && indent.Length + 3 + line.Length + 1 + word.Length > width)
                {
                    yield return indent + "// " + line;
                    line = word;
                }
                else
                    line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0)
                yield return indent + "// " + line;
        }
    }
}

/// <summary>
/// Section banners: single-line comments that start with "//" followed by at least three dashes, as in
/// <c>// ---- Packets ------------------------------------</c>. Only banners in the leading trivia of a direct member
/// of the class count (banners inside method bodies are ignored).
/// </summary>
internal static class Banners
{
    private static readonly Regex BannerLine = new(@"^//\s*-{3,}", RegexOptions.CultureInvariant);

    /// <summary>True for a comment line that is a section banner.</summary>
    public static bool IsBanner(string comment) => BannerLine.IsMatch(comment.Trim());

    /// <summary>
    /// The text of a banner or of a section selector: leading "//", dashes and whitespace removed from both ends.
    /// "// ---- Packets ----" and "Packets" both give "Packets".
    /// </summary>
    public static string Normalise(string s)
    {
        s = s.Trim();
        if (s.StartsWith("//", StringComparison.Ordinal))
            s = s[2..];
        return s.Trim().Trim('-').Trim();
    }
}
