# AddClientPortraitCrc 0x75 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L8) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.txt` | `Packets/Economy/AddClientPortraitCrcGoldenTests` | AddClientPortraitCrc 0x75 {u32 crc} fed through the receive path (a full, an over-long, a short and an empty body): the packets the player is sent (none) and the checksums kept for the upload check. |
