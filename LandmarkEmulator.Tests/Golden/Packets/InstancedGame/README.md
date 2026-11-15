# InstancedGame 0x10D goldens

Recorded on the unchanged server code before the family moved onto its new-form models (docs/packets/recipe.md, commit
A). A structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L6) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Send-<case>.hex` | `Packets/Games/InstancedGameGoldenTests` | what the two players of a hand-made two-team game are sent by each server-to-client builder of the site games (called directly: a real game needs a placed Game Table and the client's Ig* tables): membership and queue requests (sub 8), state (6), removal (0x14), matchmaking (0x1A), the admin monitor (2, with lines and empty), the end of an observation (0x16 with 6 and 0x14), team members (0x15), the scoreboard (3), kill, point and capture events (7), the HUD (9), control point states and interactions (0x12 / 0x13), the editor's recipe (4, without and with a game) and the configuration (0xE). |
