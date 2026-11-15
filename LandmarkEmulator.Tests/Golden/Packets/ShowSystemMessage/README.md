# ShowSystemMessage 0x69 (W0.7, the first pilot family) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World.hex` | `Packets/Families/ShowSystemMessageGoldenTests` | every layout branch of the world's sends (`SystemMessages.Show` / `ShowKey`, `Chat.System`), whole wire packets. |
| `Social.hex` | the same | the social service's copy (`ClientPackets.SystemMessage` / `SystemLine`). |
