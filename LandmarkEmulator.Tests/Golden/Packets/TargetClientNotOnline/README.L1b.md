# TargetClientNotOnline 0x1A goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1b) and is kept with its files; it is named `README.L1b.md` (not `README.md`)
so the index test finds its lane by the name while tools/refactor/lanes.tsv does not list the new folder yet.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` | `Packets/Social/TargetClientNotOnlineGoldenTests` | TargetNotOnline.Tell with the setting TargetNotOnlinePacket on (a name, a name over 31 bytes, no name and none in the database) and off (the system line). |
