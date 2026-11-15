# PlayerUpdate 0x26 (the L12 slice; files `L12-*`) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `L12-ZoneIn.hex` | `Packets/Families/ZoneInGoldenTests` | EffectTagCompositeEffectsEnable (0x1F) at the first ClientIsReady. |
