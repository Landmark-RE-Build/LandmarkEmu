# ActionManager 0x9A goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L5) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `Request-<case>.hex` | `Packets/ActionManagerGoldenTests` | what the player is sent for each request fed through the receive path: SetSlot (2), ClearSlot (1), DefaultSlot (3), DefaultAllSlots (4), over-long and short bodies, an unknown sub. |
