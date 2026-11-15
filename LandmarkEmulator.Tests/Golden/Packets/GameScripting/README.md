# GameScripting 0x111 goldens

Recorded on the unchanged server code before the family moved onto its new-form models (docs/packets/recipe.md, commit
A). A structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L6) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Games/GameScriptingGoldenTests` | what the player is sent for each ObjectScripting request (subs 0x0C-0x16: linkable props, events, actions, both with the defaults, add / list / remove / remove all / restore defaults / potential / replace a Link) fed through the receive path, so every reply sub (1-11) is recorded; with props with and without a kind, refused and duplicate Links, short, empty and over-long bodies, a reply sub sent by the client, an unknown sub and a packet without a sub. |
