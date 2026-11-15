# Inspect 0x91 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L10) and is kept with its files (named README.L10.md: a new family folder is not in tools/refactor/lanes.tsv yet, and the index test reads the owner of a plain README.md from that table).

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Characters/InspectGoldenTests` | InspectBase 0x91 fed through the receive path: what the inspecting player is sent (StartInspect sub 1 {u64 character, u32 n, the blob}); another player with a bio and an equipped item, one with neither, the player themself, a guid that is no player here, StopInspect, short, over-long and empty requests, a sub the server does not handle. |
