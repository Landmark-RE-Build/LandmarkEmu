# WorldEditing 0x10C goldens

Recorded on the unchanged server code before the server's own packets of the family moved onto their models
(docs/packets/recipe.md, commit A). A structural commit leaves every file here unchanged; `../../README.md` has the
format and how to re-record. This README belongs to the folder's lane (L7) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Cursor.txt` | `Packets/Construction/WorldEditingGoldenTests` | what each player is sent of a builder's box cursor (sub 1): the relay to a viewer in range, the same cursor again, the server's Clear (sub 0) when the viewer walks away, the last cursor for a player who comes near, and the Clear when the builder leaves; each ahead of a packet queued in the same tick. |
| `World-PlayEffect.txt` | `Packets/Construction/WorldEditingGoldenTests` | PlayEffect (8) of a destroyed and a healed area for a player near it, one mid re-zone and one far away, the same effect within a second and a second later. |
