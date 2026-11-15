# LoginQueueStatus 0xE0 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L11) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` / `World-<case>-B.hex` | `Packets/World/TravelGoldenTests` | the travel queue: a full landscape queues the player (Queued), a freed place is offered (Offered, with TeleportBase sub 5), then taken (Taken); what a player beside them gets meanwhile (`-B`). |
