# CorrectNpcHeights 0x114 goldens

Recorded on the unchanged server code before the family moved onto its model (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L10) and is kept with its files (named README.L10.md: a new family folder is not in tools/refactor/lanes.tsv yet, and the index test reads the owner of a plain README.md from that table).

| Files | Test | What they record |
|---|---|---|
| `Read.txt` | `Packets/Characters/CorrectNpcHeightsGoldenTests` | What the model reads from each body {u32 game time, u32 n, n × u64 guid, u32 m, m × f32 height}: the fields and the bytes left, or the exception thrown. |
| `World-Request-<case>.hex` | `Packets/Characters/CorrectNpcHeightsGoldenTests` | The same bodies fed through the receive path: nothing is sent back. |
