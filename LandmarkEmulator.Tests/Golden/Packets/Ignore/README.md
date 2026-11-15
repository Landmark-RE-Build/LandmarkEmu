# Ignore 0x72 (W0.7, the second pilot family) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1a) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-List.hex`, `World-Request-<case>.hex` | `Packets/Families/IgnoreGoldenTests` | the world's list on entry (empty database); what the player is sent for an IgnoreRequest (Command 0x1E sub 0x20) fed through the receive path, per case. |
| `Social-Session.hex` / `Social-Full.hex` | the same | the social service end to end: the entry burst and every request outcome, each followed by a barrier line. |
