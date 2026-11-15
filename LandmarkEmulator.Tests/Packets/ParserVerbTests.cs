namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The parser's verb table (LandmarkEmulator.Parser/Parser.Verbs.cs, rewrite step W0.6): the verbs it had, and the usage
    /// text exactly as the parser printed it before the table (the copy below), plus the <c>defs</c> verb that step S3
    /// added to the table (its usage lines after the earlier verbs'), the <c>conformance</c> verb of step W3.7 and the
    /// <c>catalog</c> verb that writes docs/packets (their usage lines last, their examples and notes after the others).
    /// </summary>
    public sealed class ParserVerbTests
    {
        private const string Usage = @"
Usage:
  triage       <captures-dir> [--out <dir>] [--no-enrich]
  parse        <file-or-dir>  [--out <dir>] [--opcodes|--dump-opcodes 0xED00,0xF900,...]
                              [--summary-only] [--with-timeline] [--seconds 60] [--markdown <path>]
                              [--dump-all-ec|--no-dump-all-ec] [--dump-large N] [--no-dump-anchors]
                              [--force] [--from-triage <triage.json>] [--quiet]
  timeline     <file-or-dir>  [--out <dir>] [--seconds 60] [--markdown <path>] [--quiet]
  pack-terrain <bins-dir> [packet-dumps-dir] [--out <packet-dumps-dir>]
  merge-cel2   <miss-ids-file> [packet-dumps-dir] [--cel2 <path>] [--primary-bins <dir>] [--fallback-bins <dir>] [--ticket <name>]
  defs         export [--dumps <packet-dumps-dir>] [--out <definitions-dir>]
               build  [--in <definitions-dir>] --out <dir>
               verify [--in <definitions-dir>] [--dumps <packet-dumps-dir>] [--schemas <schemas-dir>]
                      [--write-manifest [--baseline <yyyy-mm-dd.n>]]
               schema [--out <schemas-dir>]
  conformance  <file-or-dir>  [--out <dir>] [--quiet]
  catalog      [--src <repo-root>] [--out <dir>] [--check]

Examples:
  # Fast RE: dump listed opcodes only, no PacketParse.txt, include timing CSV
  dotnet run --project LandmarkEmulator.Parser -- parse capture.pcapng --opcodes 0xED00,0xF900 --summary-only --with-timeline

  # Terrain / CEL2 opcode dumps
  dotnet run --project LandmarkEmulator.Parser -- parse NetworkCaptures --opcodes 0xEC000100,0xEC000500,0xEC000A00 --dump-all-ec

  # Pack CEL2 + manifest into PacketDumps from a green-control parse
  dotnet run --project LandmarkEmulator.Parser -- pack-terrain NetworkCaptures/_parsed/5JeosOMXzw5P1f2S_session/bins

  # Merge miss cellIds into existing CEL2 (Ube primary, 5Jeos fallback)
  dotnet run --project LandmarkEmulator.Parser -- merge-cel2 KeptLogs/E-UBE-CEL2-GAP-DUMP-1788254720/cel2-miss-ids.txt

  dotnet run --project LandmarkEmulator.Parser -- triage NetworkCaptures --no-enrich
  dotnet run --project LandmarkEmulator.Parser -- timeline capture.pcapng --seconds 60 --markdown AgentShare/ZoneEntryTimeline.md

  # Which captured zone packets the models do not write back byte for byte
  dotnet run --project LandmarkEmulator.Parser -- conformance LandmarkEmulator.Tests/Data/PacketDumps

  # Regenerate the packet catalog docs/packets (run from the repository root), or check it
  dotnet run --project LandmarkEmulator.Parser -- catalog [--check]

Notes:
  - --opcodes / --dump-opcodes: dump bins + verbose JSON for listed opcodes only.
  - With a filter, --dump-all-ec and --dump-large default OFF (opt in). Without a filter,
    dump all 0xEC* and packets >5000 bytes (legacy). Anchors (SendSelf, manifest) dump by default.
  - --summary-only / --no-packet-log: skip PacketParse.txt (summary.json + bins + dumps-index.csv).
  - --with-timeline: also write zone-timeline.csv (+ markdown) in one decrypt pass.
  - dumps-index.csv includes rel_sendself_ms / rel_clientready_ms for each bin.
  - Run triage first. parse skips gateway-only / no-Auth unless --force. --no-enrich skips Auth decrypt.
  - pack-terrain: builds TerrainCellBlobStore.bin (CEL2) from CellsUpdate bins; copies manifest/raws;
    refreshes SendSelf.bin + PROVENANCE.md. Prefer green-control 5JeosOMXzw5P1f2S (see docs/packet-dumps-terrain.md).
  - merge-cel2: adds capture blobs for listed miss cellIds into existing CEL2; does not touch manifest/spawn.
  - conformance: decodes every zone packet of the dumps (whole packets; parse's NNNN_C_* bins are client packets)
    and captures (both directions), writes each again with its model and lists what differs. Exit 1 when one differs.
  - catalog: one page per zone family with a model (sub, direction, class, layout, XML-doc notes; no client addresses)
    and an index. --check writes nothing and exits 1 when a page differs; the tests run the same check.
";

        [Fact]
        public void TheUsage_IsAsBefore_PlusTheDefsConformanceAndCatalogVerbs()
            => Assert.Equal(Usage.ReplaceLineEndings(), LandmarkEmulator.Parser.Parser.UsageText().ReplaceLineEndings());

        [Fact]
        public void TheVerbs_AreTheParsersModes()
        {
            Assert.Equal(new[] { "triage", "parse", "timeline", "pack-terrain", "merge-cel2", "defs", "conformance", "catalog" },
                LandmarkEmulator.Parser.Parser.Verbs.Select(v => v.Name).ToArray());
            Assert.All(LandmarkEmulator.Parser.Parser.Verbs, v => Assert.True((v.Run == null) != (v.RunArgs == null), $"{v.Name}: one of Run / RunArgs"));
            Assert.Equal(new[] { "pack-terrain", "merge-cel2", "defs", "catalog" },
                LandmarkEmulator.Parser.Parser.Verbs.Where(v => !v.NeedsManagers).Select(v => v.Name).ToArray());
            Assert.Equal(new[] { "defs", "catalog" }, LandmarkEmulator.Parser.Parser.Verbs.Where(v => v.RunArgs != null).Select(v => v.Name).ToArray());
            Assert.Equal(new[] { "pack-terrain", "merge-cel2" },
                LandmarkEmulator.Parser.Parser.Verbs.Where(v => v.OutDirArgument).Select(v => v.Name).ToArray());
        }
    }
}
