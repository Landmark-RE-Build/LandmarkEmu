# ClientPendingKickFromServer 0x65 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L12) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World.hex` | `Packets/Families/ServerNoticeGoldenTests` | `Kicks.SendPendingPacketTo` (30 s, 0 s, a negative count) and a timed `Kicks.Kick`'s first warning (the readable line and the 0x65). |
