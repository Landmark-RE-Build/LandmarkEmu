# Ui 0x32 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` | `Packets/Families/ClientStateGoldenTests` | what the player is sent for UiBase requests fed through the receive path: UI events 0x1A, 12, 0x10 and one nobody counts, an event with a trailing byte, a short event, the sub alone, another sub. |
