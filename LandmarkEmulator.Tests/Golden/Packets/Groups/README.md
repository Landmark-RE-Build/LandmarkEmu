# Groups 0x2B goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1a) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<player>.hex` | `Packets/Families/GroupsGoldenTests` | the world's in-process groups for four players, every request fed through the receive path. |
| `World-Forwarded.txt` | the same | with the social service remote: what the world forwards (sub, body, member record) and what it keeps. |
| `Social-<character>.hex` | the same | the social service end to end (two world links), one file per character. |
