# PlayerUpdate 0x26 (the L11 slice; files `L11-*`) goldens

Recorded on the unchanged server code before the subs moved onto their new-form models (docs/packets/recipe.md, commit
A). A structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to lane L11 and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `L11-RemovePlayer.hex`, `L11-AddLightweightProp-<case>.hex`, `L11-LightweightToFullProp-<case>.hex` | `Packets/World/ZoningGoldenTests` | sub 0x1 RemovePlayer, sub 0x62 AddLightweightProp (defaults; every field set) and sub 0x63 LightweightToFullProp (the default disposition; neutral), each queued alone. |
| `L11-SafeEjectEnd.hex` | `Packets/World/ZoningGoldenTests` | sub 0x51 UpdateCharacterStateDelta that ends a launch (SafeEject.End: set 0, clear bit 26, time 0), to the launched player only. |
