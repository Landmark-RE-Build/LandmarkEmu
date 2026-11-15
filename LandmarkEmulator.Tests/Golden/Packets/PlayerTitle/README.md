# PlayerTitle 0x94 (and PlayerUpdate 0x1C) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L4) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Use.hex`, `World-Request-<case>-A.hex` / `-B.hex` | `Packets/Progression/PlayerTitleGoldenTests` | using a title item (Add, sub 1); what the player (A) and an observer (B) are sent for RequestSelect (sub 4) fed through the receive path, with short, empty, over-long bodies, another sub and no sub byte. |
| `UpdateBody-None.hex` / `UpdateBody-Shown.hex` | the same | `Titles.UpdateMessage` written as a packet, the body the player manager sends a new viewer (the old byte member `Titles.UpdatePacket` is deleted). |
