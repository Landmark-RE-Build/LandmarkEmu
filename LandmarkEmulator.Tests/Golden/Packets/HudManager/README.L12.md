# HudManager 0xDC goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` | `Packets/Families/ServerNoticeGoldenTests` | what the player is sent for HudManagerBase requests fed through the receive path: radial menu requests for a world target nobody is, a chat tab and a friend, one with a trailing byte, a short one, another sub. |
