# Packet goldens

Bodies of packet models, and per converted family the whole wire packets of its send sites, recorded on the unchanged
server code before the code moved (docs/refactor-plan.md, "Packet models"; the per-family recipe in
docs/packets/recipe.md). A structural commit must leave every file here unchanged; see `../README.md` for the format
and for how to re-record.

## One folder per family, self-describing

Each family has its own folder, `<Family>/`, named after the family (`ZoneBase`), and the folder describes itself: a
`README.md` inside it lists its files, the test that records them and what they record. The folder and its README
belong to the lane that owns the family (`tools/refactor/lanes.tsv`), so a lane adds a family folder and its README in
its commit A without touching this file. A folder that several lanes share (a cross-module family such as
`PlayerUpdate/` or `Claims/`) holds one `README.<lane>.md` per lane, beside that lane's `<lane>-*` files.
`Harness/GoldenFolderTests` checks that every folder here has its README.

## The index: one part per lane

The folders are indexed in one file per lane beside this one, `README.<lane>.md` (Phase 4 core step 2), so a lane
indexes a new folder in its own part, in the same commit A, and never edits this file:

| Part | Lane |
|---|---|
| [`README.L1a.md`](README.L1a.md) | L1a Social I |
| [`README.L2.md`](README.L2.md) | L2 Sites |
| [`README.L3.md`](README.L3.md) | L3 Fixtures |
| [`README.L4.md`](README.L4.md) | L4 Progression |
| [`README.L5.md`](README.L5.md) | L5 Items and production |
| [`README.L6.md`](README.L6.md) | L6 Games |
| [`README.L7.md`](README.L7.md) | L7 Construction |
| [`README.L8.md`](README.L8.md) | L8 Economy |
| [`README.L9.md`](README.L9.md) | L9 Combat |
| [`README.L12.md`](README.L12.md) | L12 Operations and client |

A lane without a part creates `README.<lane>.md` with the header of an existing one. Each row is
``| [`<Folder>/`](<Folder>/README.md) | <what it holds> |``, for a shared folder linking the lane's
`README.<lane>.md` there. `Harness/GoldenFolderTests.ThePacketIndex_ListsEveryFolderReadmeInItsLanesPart` checks that
every folder README has exactly one row, in the part of the lane that owns it, and that every row links a README that
exists; `tools/refactor/lane_check.py` lets only the lane named in a `README.<lane>.md` add or change it. This table of
parts is the core's; it gains a row when a new lane's part appears (the test does not need it).

The core tests' goldens sit in the folders of their families (`Ability/CasterInfo-*` and `Inventory/ItemTooltip-*`,
from `Packets/ModelMappingGoldenTests`), described in those folders' READMEs.
