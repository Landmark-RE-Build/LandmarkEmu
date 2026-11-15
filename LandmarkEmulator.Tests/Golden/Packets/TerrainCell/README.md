# TerrainCell 0xEC goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L7) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Manifest.hex` | `Packets/Construction/TerrainCellGoldenTests` | ModifiedCellManifest (0xA) at zone-in and one ModifiedCellManifestUpdate (0xB). |
| `World-Veins.hex` | `Packets/Construction/TerrainCellGoldenTests` | DetectVeins (0x10) around the player and EndDetectVeins (0x11). |
| `World-Request-<case>.hex` | `Packets/Construction/TerrainCellGoldenTests` | what the sender is sent for ClientCellRequest (1) (no copy, a stale copy, two cells, none) and PendingRequestTimeout (2) fed through the receive path. |
