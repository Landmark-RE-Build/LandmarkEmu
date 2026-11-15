# Mount 0xA1 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L10) and is kept with its files (named README.L10.md: a new family folder is not in tools/refactor/lanes.tsv yet, and the index test reads the owner of a plain README.md from that table).

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Characters/MountGoldenTests` | MountBase 0xA1 fed through the receive path: nothing is sent back (Landmark has no mounts); DismountRequest with flag 0 and 1, empty and over-long, and the other client subs. |
