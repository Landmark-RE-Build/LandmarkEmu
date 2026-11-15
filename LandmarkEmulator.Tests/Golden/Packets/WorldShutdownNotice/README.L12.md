# WorldShutdownNotice 0x5F goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World.hex` | `Packets/Families/ServerNoticeGoldenTests` | Shutdown's warning steps to everyone online (600 s with a text, the kick-warning step at 30 s with its 0x65, 0 s without a text). |
