# ClientUpdate 0x29 (the L9 slice; files `L9-*`) goldens

Recorded on the unchanged server code before the Combat lane's ClientUpdate subs moved onto their new-form models
(docs/packets/recipe.md, commit A). A structural commit leaves every file here unchanged; `../../README.md` has the
format and how to re-record. This README belongs to lane L9 and lists its `L9-*` files.

| Files | Test | What they record |
|---|---|---|
| `L9-World-OwnStats.hex`, `L9-World-GearRefresh.hex` | `Packets/Combat/ClientUpdateCombatGoldenTests` | UpdateStat 6, the player's own stats (CharacterStats.SendOwn), and what a gear refresh sends (GearStats.Refresh). Hitpoints 1 and RespawnLocations are in `../PlayerUpdate/README.L9.md`. |
