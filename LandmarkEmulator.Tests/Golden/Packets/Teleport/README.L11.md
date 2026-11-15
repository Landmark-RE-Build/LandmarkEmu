# TeleportBase 0xFC goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L11) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>-A.hex` / `-B.hex` | `Packets/World/TravelGoldenTests` | what the traveller (A) and a player beside them (B) are sent for the TeleportBase requests fed through the receive path (subs 2, 4, 6, 7, 8, 9, 0x0A, 0x0B, 0x0D, an unknown sub, short, over-long and empty bodies, no sub byte) and for the server's own sends (sub 1 ActivateTerminal, 3 Locations, 5 PostQueueNotify, 0x0C NextUndergroundOffer). |
