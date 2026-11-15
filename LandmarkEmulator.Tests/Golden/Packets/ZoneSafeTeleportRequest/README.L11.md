# ZoneSafeTeleportRequest 0x7C goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L11) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` / `World-<case>-B.hex` | `Packets/World/TravelGoldenTests` | the safe-point request (an empty and an over-long body) fed through the receive path; what a player beside them gets (`-B`). |
