# Activity 0xA0 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-ZoneIn.hex` | `Packets/Families/ZoneInGoldenTests` | ListOfActivities (sub 1), the captured empty list at the first ClientIsReady (`ZoneIn.ClientIsReady`), whole wire packets. |
| `World-Request-<case>.hex` | `Packets/Families/ZoneInGoldenTests` | what the player is sent for ActivityBase requests fed through the receive path: the list refresh (group 1 kind 4, with trailing bytes too), a join request (kind 2), a group byte alone, an empty body, another group. |
