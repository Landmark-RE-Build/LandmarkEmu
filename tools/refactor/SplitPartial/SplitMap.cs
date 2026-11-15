// SplitMap.cs: the JSON map that tells SplitPartial what to move, and the member selectors it contains.
//
// Map format (comments and trailing commas are allowed):
//
//   {
//     "file":    "LandmarkEmulator.WorldServer/Game/Sites/Claims.cs",   // repo-relative path of the source file
//     "class":   "Claims",                                              // class to split ("Outer.Inner" for nested)
//     "parts":   { "Network": ["SendFull", "Send(Player,int)", "section:// ---- Packets"], "Ai": [ ... ] },
//     "headers": { "Network": "One paragraph saying what the part holds.", "Ai": "..." },
//     "allowFieldMoves": ["pending", "Count"]                           // optional, see below
//   }
//
// Every part named under "parts" becomes <Dir>/<Class>.<Part>.cs and needs a header under "headers".
//
// "allowFieldMoves" (optional): the names of the fields and properties of this class that may move to a part file.
// Without it, SplitPartial refuses to move ANY field, constant, property, indexer or field-like event: their
// declaration order is behaviour for types read by reflection (GameTable<T> maps columns through GetFields() /
// GetProperties() in declaration order, the settings page walks WorldServerConfiguration's properties in order,
// System.Text.Json writes properties in order, EF Core's model and migrations follow entity property order), and
// moving one into another partial file changes that order. List a name only after checking that nothing reads this type's members by
// reflection; IlCompare must then run WITHOUT --ignore-order (or with --keep-order) on this type to show the change.

using System.Text.Json;

namespace SplitPartial;

/// <summary>A map file that could not be read; the message says which key is wrong.</summary>
internal sealed class MapException(string message) : Exception(message);

/// <summary>The parsed map: source file, class, the parts in map order and their header paragraphs.</summary>
internal sealed class SplitMap
{
    /// <summary>The source file as written in the map (repo-relative, resolved by <see cref="Runner"/>).</summary>
    public string File { get; private set; } = "";

    /// <summary>The class to split: a simple name, a nested path ("Outer.Inner") or a namespace-qualified name.</summary>
    public string Class { get; private set; } = "";

    /// <summary>The parts in the order the map lists them, each with its raw selector strings.</summary>
    public List<(string Part, List<string> Selectors)> Parts { get; } = new();

    /// <summary>Part name → the one-paragraph summary written at the top of the part file.</summary>
    public Dictionary<string, string> Headers { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// "allowFieldMoves": names of fields / properties / events of the class that may move (the explicit opt-in of the
    /// member-order rule, see the file header). Empty = none may move.
    /// </summary>
    public HashSet<string> AllowFieldMoves { get; } = new(StringComparer.Ordinal);

    /// <summary>Parses the JSON text of a map. Throws <see cref="MapException"/> with a readable message.</summary>
    public static SplitMap Parse(string json)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });
        }
        catch (JsonException e)
        {
            throw new MapException($"the map is not valid JSON: {e.Message}");
        }

        using (doc)
        {
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new MapException("the map must be a JSON object");

            var map = new SplitMap
            {
                File = RequiredString(root, "file"),
                Class = RequiredString(root, "class"),
            };

            if (!root.TryGetProperty("parts", out JsonElement parts) || parts.ValueKind != JsonValueKind.Object)
                throw new MapException("\"parts\" must be an object of part name → array of selectors");
            foreach (JsonProperty part in parts.EnumerateObject())
            {
                if (part.Value.ValueKind != JsonValueKind.Array)
                    throw new MapException($"parts.{part.Name} must be an array of selector strings");
                var selectors = new List<string>();
                foreach (JsonElement s in part.Value.EnumerateArray())
                {
                    if (s.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(s.GetString()))
                        throw new MapException($"parts.{part.Name} holds a selector that is not a non-empty string");
                    selectors.Add(s.GetString()!.Trim());
                }
                if (map.Parts.Any(p => p.Part == part.Name))
                    throw new MapException($"part {part.Name} is listed twice");
                map.Parts.Add((part.Name, selectors));
            }

            if (root.TryGetProperty("headers", out JsonElement headers))
            {
                if (headers.ValueKind != JsonValueKind.Object)
                    throw new MapException("\"headers\" must be an object of part name → summary text");
                foreach (JsonProperty h in headers.EnumerateObject())
                {
                    if (h.Value.ValueKind != JsonValueKind.String)
                        throw new MapException($"headers.{h.Name} must be a string");
                    map.Headers[h.Name] = h.Value.GetString()!;
                }
            }

            if (root.TryGetProperty("allowFieldMoves", out JsonElement allow))
            {
                if (allow.ValueKind != JsonValueKind.Array)
                    throw new MapException("\"allowFieldMoves\" must be an array of member names");
                foreach (JsonElement name in allow.EnumerateArray())
                {
                    if (name.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(name.GetString()))
                        throw new MapException("\"allowFieldMoves\" holds an entry that is not a non-empty member name");
                    map.AllowFieldMoves.Add(Selector.NormaliseName(name.GetString()!));
                }
            }
            return map;
        }
    }

    private static string RequiredString(JsonElement root, string key)
    {
        if (!root.TryGetProperty(key, out JsonElement v) || v.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(v.GetString()))
            throw new MapException($"\"{key}\" must be a non-empty string");
        return v.GetString()!.Trim();
    }
}

/// <summary>
/// One entry of a part's selector list. Three forms:
/// <list type="bullet">
/// <item><c>Name</c>: every member called Name (all overloads of a method; a nested type; a field, property, event…).
/// Generic arguments are ignored (<c>Make&lt;T&gt;</c> = <c>Make</c>). Special names: <c>this</c> (indexer),
/// <c>~Name</c> (finalizer), <c>operator+</c>, <c>operator implicit</c> / <c>operator explicit</c>.</item>
/// <item><c>Name(Type1, Type2)</c>: one overload, matched on the parameter types as written in the source
/// (whitespace ignored; a parameter may also be written with its modifier, e.g. <c>ref int</c>).
/// <c>Name()</c> is the overload without parameters.</item>
/// <item><c>section:&lt;banner text&gt;</c>: the contiguous run of members starting at the member whose leading
/// trivia holds a <c>// ----</c> banner with that text, up to (not including) the next member that carries a
/// banner. The text may be given with or without the leading <c>// ----</c> and trailing dashes; an exact
/// (case-insensitive) match wins, otherwise a unique prefix match is used.</item>
/// </list>
/// </summary>
internal abstract record Selector(string Raw)
{
    /// <summary>Parses one selector string. Returns null and sets <paramref name="error"/> when it is malformed.</summary>
    public static Selector? Parse(string raw, out string? error)
    {
        error = null;
        if (raw.StartsWith("section:", StringComparison.OrdinalIgnoreCase))
        {
            string banner = Banners.Normalise(raw["section:".Length..]);
            if (banner.Length == 0)
            {
                error = $"selector \"{raw}\" names no banner text";
                return null;
            }
            return new SectionSelector(raw, banner);
        }

        int paren = raw.IndexOf('(');
        if (paren < 0)
            return new NameSelector(raw, NormaliseName(raw));

        if (!raw.EndsWith(')'))
        {
            error = $"selector \"{raw}\" has an opening parenthesis but does not end with ')'";
            return null;
        }
        string name = NormaliseName(raw[..paren]);
        string inner = raw[(paren + 1)..^1];
        List<string> parameters = SplitTopLevel(inner).Select(Text.Squash).ToList();
        if (parameters.Count == 1 && parameters[0].Length == 0)
            parameters.Clear();   // "Name()"
        if (parameters.Any(p => p.Length == 0))
        {
            error = $"selector \"{raw}\" has an empty parameter type";
            return null;
        }
        return new SignatureSelector(raw, name, parameters);
    }

    /// <summary>
    /// Member names as the planner stores them: no whitespace around, no generic argument list, operators without
    /// inner spaces ("operator +" → "operator+") except conversions ("operator implicit").
    /// </summary>
    public static string NormaliseName(string name)
    {
        name = name.Trim();
        if (name.StartsWith("operator", StringComparison.Ordinal))
        {
            string rest = name["operator".Length..].Trim();
            return rest is "implicit" or "explicit" ? "operator " + rest : "operator" + Text.Squash(rest);
        }
        int lt = name.IndexOf('<');
        return lt > 0 ? name[..lt].Trim() : name;
    }

    /// <summary>Splits "List&lt;int, string&gt;, ref int" on the commas that are not inside &lt;&gt;, () or [].</summary>
    private static List<string> SplitTopLevel(string s)
    {
        var result = new List<string>();
        int depth = 0, start = 0;
        for (int i = 0; i < s.Length; i++)
        {
            switch (s[i])
            {
                case '<' or '(' or '[': depth++; break;
                case '>' or ')' or ']': depth--; break;
                case ',' when depth == 0:
                    result.Add(s[start..i]);
                    start = i + 1;
                    break;
            }
        }
        result.Add(s[start..]);
        return result;
    }
}

/// <summary>Every member with this name (all overloads).</summary>
internal sealed record NameSelector(string Raw, string Name) : Selector(Raw);

/// <summary>The overload of <see cref="Name"/> whose parameter types (whitespace removed) are <see cref="Parameters"/>.</summary>
internal sealed record SignatureSelector(string Raw, string Name, List<string> Parameters) : Selector(Raw);

/// <summary>The run of members under the <c>// ----</c> banner whose normalised text is <see cref="Banner"/>.</summary>
internal sealed record SectionSelector(string Raw, string Banner) : Selector(Raw);
