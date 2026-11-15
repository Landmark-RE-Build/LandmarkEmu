# FirstTimeEvent 0x6D goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L4) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Trigger.hex`, `World-Request-<case>.hex` | `Packets/Progression/FirstTimeEventGoldenTests` | the world's sends of `FirstTimeEvents.Trigger` (ScriptPacket 5, StatePacket 2); what the player is sent for TriggerRequest (1), ClearRequest (3), EnablePacket (4) fed through the receive path, with short, empty, over-long bodies, an unknown sub and no sub byte. |
