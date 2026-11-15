# Trade 0x3E goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1b) and is kept with its files; it is named `README.L1b.md` (not `README.md`)
so the index test finds its lane by the name while tools/refactor/lanes.tsv does not list the new folder yet.

| Files | Test | What they record |
|---|---|---|
| `World-<case>-<A or B>.hex` | `Packets/Social/TradeGoldenTests` | Trades in process, fed through the receive path by two players on one landscape: a completed trade (an item and coins offered, both accept), a declined invitation, a cancel after the start, an invitation to someone not online here, a short reply, a short offer, an empty initiate, over-long bodies and an unknown sub. What the inviter (A) and the invited player (B) were sent. |
