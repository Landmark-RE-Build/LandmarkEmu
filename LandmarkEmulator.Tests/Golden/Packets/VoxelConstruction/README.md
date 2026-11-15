# VoxelConstruction 0xF4 goldens

Recorded on the unchanged server code before the family's packets moved onto their models (the server-to-client subs first, then the client's requests)
(docs/packets/recipe.md, commit A). A structural commit leaves every file here unchanged; `../../README.md` has the
format and how to re-record. This README belongs to the folder's lane (L7) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Observed.hex` | `Packets/Construction/VoxelConstructionGoldenTests` | ResponseObserved (0xA) to a viewer: a Stamp placement and a delete. |
| `World-UndoRefused.hex` | `Packets/Construction/VoxelConstructionGoldenTests` | Response (7) to a refused undo and redo (ClientUndoRedoRequest 3), with the UndoStackChange (ToolBase 0x117) after each. |
| `World-ApplyDiff-<case>.hex` | `Packets/Construction/VoxelConstructionGoldenTests` | what the builder is sent for an unreadable ApplyDiffRequest (1): empty, without its cell count, a cell whose blob does not unpack (Response Failed, the TerrainCell ClientCellUpdateResponse and the server's copy of the cell read so far). |
| `World-Ownership-<case>.hex` | `Packets/Construction/VoxelConstructionGoldenTests` | the Voxel Vision answers (OwnershipUpToDateResponse 0x16, OwnershipDataResponse 0x17) to ClientOwnershipRequest (4): no cell, one cell (two client versions), two cells, a short body. |
| `World-ClipboardData-<case>.hex` | `Packets/Construction/VoxelConstructionGoldenTests` | what the builder is sent for a Copy (ClientSelectionAreaRequest 2): the Response (7) and ClipboardData (6) of a box with no voxels, one block, two blocks (one of type 2). |
| `World-Request-ApplyDiff-<case>.hex` | `Packets/Construction/VoxelConstructionRequestGoldenTests` | what the builder is sent for an ApplyDiffRequest (1): a placed voxel outside any site (`NoSite`) and on the builder's own site (`Place`, `PlaceTrailer` with the brush aim, material and version trailer), an air voxel, a heal (mask only), two cells whose second blob does not unpack. |
| `World-Request-Selection-<case>.hex` | `Packets/Construction/VoxelConstructionRequestGoldenTests` | ClientSelectionAreaRequest (2) on the builder's site: a paste with no clipboard, a paste after a copy, a cut whose block list ends early. |
| `World-Request-OffGrid-<case>.hex` | `Packets/Construction/VoxelConstructionRequestGoldenTests` | OffGridPasteClientRequest (5) on the builder's site: an empty body, no clipboard, a trailing byte, an unknown design, a copy pasted with a zero transform and with the identity. |
