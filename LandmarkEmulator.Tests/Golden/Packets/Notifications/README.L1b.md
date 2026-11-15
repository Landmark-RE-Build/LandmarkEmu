# Notifications 0x01 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1b) and is kept with its files; it is named `README.L1b.md` (not `README.md`)
so the index test finds its lane by the name while tools/refactor/lanes.tsv does not list the new folder yet.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Social/NotificationsGoldenTests` | Notifications 0x01 fed through the receive path: ListNotifications (sub 1), AddNotification (2), UpdateNotification (3) full, over-long, short and empty, another sub, and a packet too short for its u32 sub. The packets the player was sent (none: the family is only logged). |
