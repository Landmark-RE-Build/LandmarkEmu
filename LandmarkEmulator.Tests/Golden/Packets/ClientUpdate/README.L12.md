# ClientUpdate 0x29 (the L12 slice; files `L12-*`) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `L12-ZoneIn.hex` | `Packets/Families/ZoneInGoldenTests` | DoneSendingPreloadCharacters (0x1B), ZonePopulation (0x1F) and MovementVersion (0x26) at the first ClientIsReady. |
| `L12-Rezone.hex` | `Packets/Families/ZoneInGoldenTests` | the same subs at the end of a re-zone (DoneSendingPreloadCharacters). |
