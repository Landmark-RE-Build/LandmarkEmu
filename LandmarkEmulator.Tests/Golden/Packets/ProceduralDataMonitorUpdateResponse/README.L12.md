# ProceduralDataMonitorUpdateResponse 0x10A goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` | `Packets/Families/ClientStateGoldenTests` | what the player is sent for two ProceduralDataMonitorUpdateRequest 0x109 packets fed through the receive path: from an admin (the admin monitor's page 28, answered once inside the interval), from an admin with a trailing byte, from a non-admin (refused). |
