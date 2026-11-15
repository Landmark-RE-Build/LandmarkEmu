# Definition goldens

What the server's definition data looks like today, recorded from the unchanged code (docs/refactor-plan.md, the
static-data track, step S0). Later steps move this data out of captured packets and C# literals into data files; each
of them must reproduce these files exactly.

| Folder | Recorded by | What |
|---|---|---|
| `ItemDefinitions/` | `Definitions/DefinitionGoldenTests.cs` | `LoginList.hex`: the CommandBase 0x4B login list body as one packet (captured items, then the server-built ones). `LoginList-DefaultChunks.txt`: how the default setting (100 per packet) cuts it, one line per packet with a SHA-256 of its body. `RelogTag.txt`: the relogin tag for zone server ids 1 and 93. `ParsedDefinitions.txt`: the fields the server reads from every definition, one item per line. |
| `Achievements/` | same | `Template.hex`: the goal template after `Achievements.Load` (the captured AchievementInitialize body with the server-made goals appended). `Records.txt`: the goal table with the per-character field offsets into that template, and the goal reward items. |
| `ReferenceData/` | same | The PropBase prop list, the item categories, the profile definitions (bodies as sent at login / zone-in), and the prop tint palette as sent to one player. |
| `Tables/<module>/<Class>.<field>.txt` | `Definitions/StaticTableGoldenTests.cs` | One file per hard-coded definition table: its type line, then one row per line as stable JSON (`Support/DefinitionsDump.cs` describes the format). |

The data comes only from what ships with the server (since step S5 the definition files `data/definitions`; before it, when the goldens were recorded, the captures in `Resources/PacketDumps`; and the C# tables); no client game file is
read, so the files are the same on every machine. Where a loader would look up a client text, it takes its no-text
path here, and that is what is recorded. The goal goldens load the item definitions first, as the server's start-up
does: the goal tiers and the advanced tutorial goals name their reward items with each item's icon and name text.

Re-record only on unchanged product code, as a tests-only commit:

```bash
GOLDEN_RECORD=1 TEST_FILTER="DefinitionGolden;StaticTableGolden" tools/refactor/buildq.sh test
git diff --stat LandmarkEmulator.Tests/Golden/Definitions
tools/refactor/buildq.sh test && TEST_ORDER=reverse tools/refactor/buildq.sh test
```
