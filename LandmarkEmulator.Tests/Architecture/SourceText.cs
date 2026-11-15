namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// Reads C# source for the source-scanning ratchets (<see cref="RawPacketSitesTests"/>): blanks comments and
    /// literals so a pattern only matches code, and counts the arguments of a call. A light scanner, not a parser: it
    /// knows comments, character literals and every string form (regular, verbatim, interpolated with nested strings in
    /// its holes, raw), which is all a code pattern needs to stay out of text.
    /// </summary>
    internal static class SourceText
    {
        /// <summary>
        /// <paramref name="text"/> with every comment replaced by spaces and every string or character literal by
        /// underscores (interpolation holes included), line breaks kept. The result has the same length, so an index in
        /// it is an index in the source.
        /// </summary>
        public static string Code(string text)
        {
            var code = new StringBuilder(text);
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                char next = i + 1 < text.Length ? text[i + 1] : '\0';
                int end;
                if (c == '/' && next == '/')
                {
                    end = text.IndexOf('\n', i);
                    end = end < 0 ? text.Length : end;
                    Blank(code, i, end, ' ');
                }
                else if (c == '/' && next == '*')
                {
                    end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    end = end < 0 ? text.Length : end + 2;
                    Blank(code, i, end, ' ');
                }
                else if (c == '\'')
                {
                    end = CharEnd(text, i);
                    Blank(code, i, end, '_');
                }
                else if (IsStringStart(text, i))
                {
                    end = StringEnd(text, i);
                    Blank(code, i, end, '_');
                }
                else
                    end = i + 1;
                i = end;
            }
            return code.ToString();
        }

        /// <summary>
        /// The number of arguments of the call whose opening parenthesis is at <paramref name="open"/> in
        /// <paramref name="code"/> (a <see cref="Code"/> result): top-level commas + 1, or 0 for an empty list; -1 when
        /// the list does not close. A comma inside a generic argument list (<c>F&lt;A, B&gt;()</c> as an argument) is
        /// counted as a separator; no call the ratchets count has one.
        /// </summary>
        public static int ArgumentCount(string code, int open)
        {
            int depth = 0, commas = 0;
            bool any = false;
            for (int k = open; k < code.Length; k++)
            {
                char ch = code[k];
                if (ch is '(' or '[' or '{')
                {
                    if (++depth > 1)
                        any = true;
                }
                else if (ch is ')' or ']' or '}')
                {
                    if (--depth == 0)
                        return any ? commas + 1 : 0;
                }
                else if (depth == 1 && ch == ',')
                    commas++;
                else if (!char.IsWhiteSpace(ch))
                    any = true;
            }
            return -1;
        }

        private static void Blank(StringBuilder code, int start, int end, char with)
        {
            for (int k = start; k < end; k++)
                if (code[k] != '\n' && code[k] != '\r')
                    code[k] = with;
        }

        /// <summary>Whether a string literal starts at <paramref name="i"/>: a quote, after any run of <c>$</c> / <c>@</c>.</summary>
        private static bool IsStringStart(string t, int i)
        {
            int j = i;
            while (j < t.Length && (t[j] == '$' || t[j] == '@'))
                j++;
            return j < t.Length && t[j] == '"' && (j == i || i == 0 || !IsIdentifierChar(t[i - 1]));
        }

        private static bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c == '_';

        /// <summary>The index after the character literal that starts at <paramref name="i"/> (stops at the line end).</summary>
        private static int CharEnd(string t, int i)
        {
            int k = i + 1;
            if (k < t.Length && t[k] == '\\')
                k += 2;
            else
                k++;
            while (k < t.Length && t[k] != '\'' && t[k] != '\n')
                k++;
            return Math.Min(k + 1, t.Length);
        }

        /// <summary>The index after the string literal that starts at <paramref name="i"/> (its prefix included).</summary>
        private static int StringEnd(string t, int i)
        {
            int j = i;
            bool interpolated = false, verbatim = false;
            for (; t[j] != '"'; j++)
            {
                if (t[j] == '$')
                    interpolated = true;
                else
                    verbatim = true;
            }
            int quotes = 0;
            while (j + quotes < t.Length && t[j + quotes] == '"')
                quotes++;
            if (!verbatim && quotes >= 3)
            {
                // A raw string: it ends at the next run of as many quotes (its holes cannot hold that run).
                int close = t.IndexOf(new string('"', quotes), j + quotes, StringComparison.Ordinal);
                return close < 0 ? t.Length : close + quotes;
            }
            int k = j + 1;
            while (k < t.Length)
            {
                char ch = t[k];
                char next = k + 1 < t.Length ? t[k + 1] : '\0';
                if (interpolated && ch == '{')
                {
                    if (next == '{')
                        k += 2;
                    else
                        k = HoleEnd(t, k);
                }
                else if (!verbatim && ch == '\\')
                    k += 2;
                else if (ch == '"')
                {
                    if (verbatim && next == '"')
                        k += 2;
                    else
                        return k + 1;
                }
                else if (!verbatim && ch == '\n')
                    return k;
                else
                    k++;
            }
            return t.Length;
        }

        /// <summary>The index after the interpolation hole whose <c>{</c> is at <paramref name="k"/>.</summary>
        private static int HoleEnd(string t, int k)
        {
            int depth = 0;
            for (int m = k; m < t.Length;)
            {
                char ch = t[m];
                if (ch == '{')
                {
                    depth++;
                    m++;
                }
                else if (ch == '}')
                {
                    m++;
                    if (--depth == 0)
                        return m;
                }
                else if (ch == '\'')
                    m = CharEnd(t, m);
                else if (IsStringStart(t, m))
                    m = StringEnd(t, m);
                else
                    m++;
            }
            return t.Length;
        }
    }
}
