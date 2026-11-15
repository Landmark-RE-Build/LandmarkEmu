# Gathering (the L5 slice; files `L5-*`) goldens

What lane L5's gathering code sends in families other lanes own, recorded on the unchanged server code before the
sites moved onto those lanes' models (docs/packets/recipe.md, commit A). A structural commit leaves every file here
unchanged; `../../README.md` has the format and how to re-record. This README belongs to lane L5 and is kept with its
files.

| Files | Test | What they record |
|---|---|---|
| `L5-HarvestFail-<case>.hex` | `Packets/GatheringGoldenTests` | Ability 0x27 EffectEnd 0xD for a failed harvest (Game/Production/Gathering.HarvestFail): reasons 3, 2 and 7 (with a resource), and reason 1, whose body has no resource and no last u32. |
