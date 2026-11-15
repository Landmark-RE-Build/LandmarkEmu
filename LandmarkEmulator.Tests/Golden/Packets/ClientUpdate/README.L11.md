# ClientUpdate 0x29 (the L11 slice; files `L11-*`) goldens

Recorded on the unchanged server code before the sub moved onto its model (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to lane L11 and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `L11-TeleportToLocation-<case>.hex` | `Packets/World/ZoningGoldenTests` | sub 0xC TeleportToLocation of a short move (`Teleport.To`): the default facing, a facing with an ignored teleporter, snapped to the ground. |
