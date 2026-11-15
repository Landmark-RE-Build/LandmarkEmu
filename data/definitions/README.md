# data/definitions

The server's static game data as JSON (the baseline every world starts from; docs/refactor-plan.md, "Static data").
Since step S5 the servers read these files: the world server's and the login server's project files copy this folder to
`data/definitions` beside the program in the build and publish output, and the setting `Definitions:Path` (empty = that
folder) points elsewhere if needed; `Definitions:Source` is `Files`.
Each `*.json` here is one **definition file**: an envelope (`kind`, `schemaVersion`, `meta`, `envelope`, `entries`)
around the entries of one kind. The C# entry types and the reader are in `LandmarkEmulator.Definitions`; the wire
records of the kinds the client receives are in `LandmarkEmulator.Protocol/Zone/Records/Definitions/`. What every kind and
field means, with each file's provenance: `docs/definitions/` (one page per kind, written by `tools/definitions_docs.py`).

| Files | Kind | From |
|---|---|---|
| `items/captured.json` (+ `items/captured.lz4.bin`) | `items` | the dump `44-CommandBase` (the live login list) |
| `achievements/captured.json` | `achievements` | the dump `71-AchievementBase` |
| `props/prop-base.json` | `prop-base` | the dump `145-PropBase` |
| `props/prop-tint-groups.json`, `props/prop-tints.json` | `prop-tint-groups`, `prop-tints` | the dump `PropTints.bin` |
| `reference/item-categories.json`, `item-category-groups.json`, `item-category-group-links.json` | `item-categories`, `item-category-groups`, `item-category-group-links` | the dump `39-ReferenceDataItemCategoryDefinitions` |
| `reference/profiles.json` | `profile-definitions` | the dump `41-ReferenceDataProfileDefinitions` (one opaque entry until the record layout is traced) |
| `reference/item-classes.json` | `item-classes` | the server's own empty list (not a capture) |
| `items/server.json`, `fireworks.json`, `cosmetics.json`, `barren-recipes.json` | `items` | the items the server makes itself, as copies of captured template records (figurines, Parlor unlockers, Build Site Expansion, Thank You Token, trial keys; fireworks; outfits and titles; Barren recipes) |
| `achievements/dailies.json`, `tiers.json`, `tutorial.json`, `npc-quests.json` | `achievements` | the goals the server makes itself from captured records (dailies, goal tiers, advanced tutorial goals, NPC quests) |

The dumps are test data now, `LandmarkEmulator.Tests/Data/PacketDumps` (no server reads them). `manifest.json` lists every kind's files in order
(that order is the wire order: the captured file first, then the server-made ones in the order the server appends
them), its entry count and its content hash.

The server-made files are the data of those items and goals (until step S5 the server patched them out of captured
template records at start-up, and step S4 wrote these files from that output). Each file's `meta.provenance` says how
its records were made and how sure each part is; each item's note and template are in its file's `meta.entryNotes`.
`LandmarkEmulator.Tests/Definitions/ServerMadeDefinitionsTests.cs` checks that they hold the ids the server's code uses
and that they give the login list, its cut, its relogin tag and the goal template of the S0 goldens byte for byte. One
thing is applied at load: with the client's text file present, the NPC quest goals take the text ids of the live goal
whose objective text the server searches for (`Achievements.ApplyNpcQuestTexts`); the file holds goal 471's.

## Rules

- **Entry order is the wire order.** Nothing re-sorts a kind.
- **Text ids only, no client text**: item and goal records carry `nameId` / `descriptionId`, never a `name` or
  `description` key (a test checks the item and goal files). In every other file, a text value under a `name` /
  `description` / `...Name` / `...Description` key is refused unless it is on the allow-list of
  `LandmarkEmulator.Tests/Architecture/DefinitionTextTests.cs` with its reason (docs/definitions/README.md, "No client
  text").
- 64-bit integers are decimal strings, floats round-trip bit for bit, opaque bytes are `{"$bytes": "<base64>"}`.
- `items/captured.lz4.bin` holds the LZ4 blocks as the live server sent them (the captured entries back to back,
  `{u16 block length, u16 record length, block}`). An unchanged record goes out as its captured block; an edited or new
  one goes out as a literal-only block.
- The captured files are generated: change the dump or the codec and export again, never edit them by hand. The
  server-made files are edited by hand; run `defs verify --write-manifest` after a content change. A world's own edits
  belong in its definitions database, not here.

## New kinds during the rework (pending lists)

Every kind shares `manifest.json`, so the rework's module lanes (Phase 4, step S6) never write it. A lane that adds a
kind names it in its own list, `pending/<lane>.txt` (one kind id per line, blank lines and `#` comments skipped; the
lane adds only its own list, `tools/refactor/lane_check.py`). The manifest check (`defs verify`, the tests) accepts a
listed kind that the manifest does not have yet; loading needs no list (a kind the manifest lacks loads its files in
path order). Phase 5 regenerates the manifest once (`defs verify --write-manifest`) and deletes `pending/`; a kind
that is both listed and in the manifest is reported, so no list outlives that step. Phase 5 core step 4 did so (53
kinds, baseline `2026-11-14.1`); a lane that adds a kind after it creates its list again, and the core folds it in.

## Commands (from the repository root)

```bash
dotnet run --project LandmarkEmulator.Parser -- defs export            # dumps -> the captured files here
dotnet run --project LandmarkEmulator.Parser -- defs build --out <dir>   # these files -> the dumps' bytes
dotnet run --project LandmarkEmulator.Parser -- defs schema            # data/schemas/<kind>.schema.json
dotnet run --project LandmarkEmulator.Parser -- defs verify --dumps LandmarkEmulator.Tests/Data/PacketDumps --schemas data/schemas
dotnet run --project LandmarkEmulator.Parser -- defs verify --write-manifest   # after a content change
```

`defs verify` checks the manifest, loads every kind strictly, round-trips every record through its codec and JSON,
and, given the dumps, checks both ways: the export of the dumps is exactly these files, and their build is exactly the
dumps. The tests (`LandmarkEmulator.Tests/Definitions/CapturedDefinitionsTests.cs`) run the same checks.
