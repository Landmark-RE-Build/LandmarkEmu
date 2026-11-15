# Parser goldens

What the capture parser (`LandmarkEmulator.Parser`) makes of known packets, recorded on the unchanged code before the
parser moved onto the message registry (docs/refactor-plan.md, "Packet models", step W0.6). A structural commit must
leave every file here unchanged; see `../README.md` for the format and for how to re-record.

| File | Test | What it records |
|---|---|---|
| `0x<base>-<Family>[-<lane>].txt` | `Packets/ParserGoldenTests` | The files of `LandmarkEmulator.Tests/Data/PacketDumps` (the replayed captures, in the world server's `Resources/PacketDumps` until step S5; whole server packets) of one family, decoded the parser's way: per dump a `== <dump file>` line, the opcode line, then the model as the parser writes it (Newtonsoft JSON), or that no model reads it. A JSON text over 64 KB is pinned by its SHA-256 and length plus its first 60 lines. |
| `Unknown.txt` | the same | The dumps whose opcode the codec does not know (`PropTints.bin`). |

One file per family since Phase 4 core step 2 (it was one core file, `PacketDumps.txt`; the split changed no block:
the blocks of the new files in dump-name order are the old file's text). The names are the handler-table golden's
(`../Handlers/`): the family of the dump's first two bytes, with the lane slice when the dump's (base, sub) belongs to
another lane than the family (`tools/refactor/packet-owners.tsv`). Each file is the lane's that owns the packet
(`tools/refactor/lanes.tsv`), so the lane whose new model starts to decode a dump re-records its own file in commit B
(docs/packets/recipe.md, "The parser golden"). Today: `0x000F-SendSelfToClient` (core: SendSelf.bin),
`0x001E-Command` (L13: 44-CommandBase), `0x002F-ReferenceData` (core: 39 and 41), `0x0092-Achievement` (L4:
71-AchievementBase), `0x00EC-TerrainCell` (L7: TerrainCellManifest.bin), `0x00ED-Prop` (L3: 145-PropBase), `Unknown`
(core). `ParserGoldenTests.EveryGoldenFile_IsAFileOfTheDumps` fails on a file no dump gives.
