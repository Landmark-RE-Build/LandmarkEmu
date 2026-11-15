// The parser's verbs (its first argument): one table, so adding a verb is one entry here (rewrite plan,
// docs/refactor-plan.md: the definitions verbs `defs export / build / verify / schema` of step S3, `conformance` of
// step W3.7 and `catalog`, the docs/packets generator, are in this table).
namespace LandmarkEmulator.Parser
{
    /// <summary>
    /// One verb of the parser: its name, its usage lines (printed under "Usage:" in this order), what runs it, whether it
    /// needs the message managers and string tables first (<see cref="Parser.InitManagers"/>), and whether its second
    /// argument may be a folder without <c>--out</c>. A verb with sub-commands of its own sets <see cref="RunArgs"/>
    /// instead of <see cref="Run"/>: it gets the whole command line and parses it itself (the common options parser
    /// would refuse its arguments).
    /// </summary>
    public sealed record ParserVerb(string Name, string Usage, Func<ParseCliOptions, int> Run = null,
        bool NeedsManagers = true, bool OutDirArgument = false, Func<string[], int> RunArgs = null);

    public partial class Parser
    {
        /// <summary>Every verb, in the order the usage lists them.</summary>
        public static readonly ParserVerb[] Verbs =
        {
            new("triage", "  triage       <captures-dir> [--out <dir>] [--no-enrich]", RunTriage),
            new("parse",
                "  parse        <file-or-dir>  [--out <dir>] [--opcodes|--dump-opcodes 0xED00,0xF900,...]\n"
                + "                              [--summary-only] [--with-timeline] [--seconds 60] [--markdown <path>]\n"
                + "                              [--dump-all-ec|--no-dump-all-ec] [--dump-large N] [--no-dump-anchors]\n"
                + "                              [--force] [--from-triage <triage.json>] [--quiet]", RunParse),
            new("timeline", "  timeline     <file-or-dir>  [--out <dir>] [--seconds 60] [--markdown <path>] [--quiet]", RunTimeline),
            new("pack-terrain", "  pack-terrain <bins-dir> [packet-dumps-dir] [--out <packet-dumps-dir>]", RunPackTerrain,
                NeedsManagers: false, OutDirArgument: true),
            new("merge-cel2", "  merge-cel2   <miss-ids-file> [packet-dumps-dir] [--cel2 <path>] [--primary-bins <dir>] [--fallback-bins <dir>] [--ticket <name>]",
                RunMergeCel2, NeedsManagers: false, OutDirArgument: true),
            // The definition files and the packet dumps they come from (Parser.Definitions.cs, rewrite step S3).
            new("defs", DefsUsage, NeedsManagers: false, RunArgs: RunDefs),
            // Live-capture conformance of the packet models (Parser.Conformance.cs, rewrite step W3.7).
            new("conformance", ConformanceUsage, RunConformance),
            // The packet catalog docs/packets, from the registry and the models' XML docs (Parser.Catalog.cs).
            new("catalog", CatalogUsage, NeedsManagers: false, RunArgs: RunCatalog),
        };

        /// <summary>The verb named <paramref name="name"/> (lower case), or null.</summary>
        public static ParserVerb Verb(string name) => Verbs.FirstOrDefault(v => v.Name == name);
    }
}
