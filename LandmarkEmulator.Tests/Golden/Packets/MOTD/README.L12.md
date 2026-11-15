# MOTD 0x5A goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` | `Packets/Families/ServerNoticeGoldenTests` | `PlayerManager.SendMotd` twice in one login: the default subject and body, a subject alone, both empty (nothing sent). |
