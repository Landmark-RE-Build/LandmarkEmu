# ClientKickedFromServer 0x53 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World.hex` | `Packets/Families/ServerNoticeGoldenTests` | `Kicks.KickNow` with a short, an empty and an over-long message (cut to 127 bytes). |
