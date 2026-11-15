# Voice 0xB9 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1b) and is kept with its files; it is named `README.L1b.md` (not `README.md`)
so the index test finds its lane by the name while tools/refactor/lanes.tsv does not list the new folder yet.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Social/VoiceGoldenTests` | Voice 0xB9 fed through the receive path: VoiceRequestCustomChannel (sub 6) with a room and a password, twice (one line per session), without a password, over-long, short, empty and with an unreadable string; another sub; the base alone. The packets the player was sent. |
