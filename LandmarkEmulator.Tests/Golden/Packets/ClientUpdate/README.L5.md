# ClientUpdate 0x29 (the L5 slice; files `L5-*`) goldens

Recorded on the unchanged server code before the model moved onto the new form (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L5) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `L5-<case>.hex` | `Packets/ClientUpdateItemDeleteGoldenTests` | ItemDelete (sub 4, u64 item guid) from each of its send sites: a whole stack deleted (Inventory 0x0B, Player.TakeFromStack), a stack used up (Player.TakeItem), a stack merged whole onto another (TransferItem 0x16), an overflow stack absorbed (0x1C) and an overflow stack expired (OverflowExpiry). |
