# LandmarkEmulator.Definitions

The server's static game data as data instead of code: the JSON definitions under `data/definitions/` (items,
achievements, props, loot, NPCs, creatures, economy, world and character tables), the typed C# kinds they load into,
the definition store the game systems read (`Defs.X`), its two sources (the files, or the world database with the
server owner's edits), first-start seeding and schema upgrades, and the typed readers of the client's own tables.

**References:** `LandmarkEmulator.Shared`, `LandmarkEmulator.Protocol` (the wire records of definitions, such as the
0x4B item record, live in `Protocol/Zone/Records/Definitions/`) and `LandmarkEmulator.Database.World` (the
definitions repository interface). `Shared` never references this project.

**Used by:** WorldServer, AuthServer (character-select item appearances read the baseline files), Parser, Tests.

## Status

- **S1 (skeleton):** the kind attribute and registry (`DefinitionKindAttribute`, `DefinitionKinds`), the file envelope
  (`DefinitionFile`), the one JSON setup (`DefinitionJson`, `Json/`), sets (`DefinitionSet<T>`), the folder source
  (`Sources/FileDefinitionSource`), the manifest (`DefinitionManifest`) and the `ClientTable<T>` core.
- **S3 (converter):** the kinds of the definitions the server sends today (`Kinds/`: `items`, `achievements`,
  `prop-base`, `prop-tint-groups`, `prop-tints`, `item-categories`, `item-category-groups`,
  `item-category-group-links`, `item-classes`, `profile-definitions`), their packet bodies (`Captures/DefinitionPackets`),
  export and build between the replayed dumps and `data/definitions` (`Captures/CapturedDumps`, with the captured LZ4
  blocks in `Captures/ItemBlockCacheFile`), the checks of `defs verify` (`Captures/DefinitionChecks`) and the generated
  schemas (`Schemas/DefinitionSchemas`). The parser's `defs export / build / verify / schema` verb runs them
  (`LandmarkEmulator.Parser/Parser.Definitions.cs`); `data/definitions/README.md` describes the files.
- **S4 (server-made records):** the items and goals the server builds from captured templates as JSON
  (`data/definitions/items/{server,fireworks,cosmetics,barren-recipes}.json`,
  `achievements/{dailies,tiers,tutorial,npc-quests}.json`, in the manifest's wire order); `DefinitionPackets` makes
  the S0 golden login list (one packet and cut at 100), its relogin tag and the goal template from them.
- **S5 (the servers read the files):** the `Definitions` settings (`DefinitionsConfig`: `Path`, empty = the
  `data/definitions` folder the world's and the login server's project files copy beside the program; `Source`,
  `Files`), the store (`DefinitionStore`: one snapshot per process, every kind loaded at the world's start-up, each kind
  on first use otherwise, plus values made once from the sets such as packet bodies) and the character-select looks
  (`ItemAppearances`, moved here from `LandmarkEmulator.Shared`). The world server reads the store through its
  `Game/Content/Defs.cs`; the item and goal builders are gone (the server-made records are data now) and the replayed
  captures are test data (`LandmarkEmulator.Tests/Data/PacketDumps`).

- **S7 (the world's definition tables):** `Definitions:Source = Database` (`DefinitionsConfig`; the default stays
  `Files`) makes the world read its definitions from its database's tables (`definition_kind`, `definition`,
  `definition_history` in `LandmarkEmulator.Database.World`, through `IDefinitionRepository`): `DefinitionStore.Load`
  first runs `Seeding/DefinitionSeeder` (the first start copies every kind of the files; a later start with other files
  merges them three-way, replacing only the shipped baseline of a row, never the owner's RFC 7386 patch, flagging a
  conflict instead of resolving it; `Seeding/JsonMergePatch`), with the schema upgraders of `Upgrades/` run on the stored
  baselines and patches first, then reads the effective documents (`Sources/DatabaseDefinitionSource`,
  `Seeding/DefinitionDocuments`). The login server always reads the files.

- **S8 (the loot tables):** `Kinds/Content/LootTables.cs` (`loot-creature-kills`, `loot-kill-extras`,
  `loot-cavern-resources`, `loot-chests`, `loot-lost-crystal`; files `data/definitions/loot/`, in the manifest since
  Phase 5 core step 4, which emptied and deleted the pending lists): the world's `ContentTables` reads its baked tables from them (`Defs.Loot*`),
  a server owner's content override file still replacing its table. With the database source, the first seed takes
  the override files in as the owner's patches (`IDefinitionImport`, `Seeding/DefinitionImports.cs`; the world's
  `ContentTables.OverrideImport`) and renames the folder `content.imported`.

## What will live here

From the rework plan (docs/refactor-plan.md, "Static data"), filled in by the static-data track (S1-S11):

```
DefinitionKindAttribute.cs     [DefinitionKind("items", Schema = 1, Key = nameof(Id), Order = OrderMode.File)]
IDefinition.cs                 interface IDefinition { string Key { get; } }
DefinitionFile.cs              the JSON envelope: kind, schema version, meta, entries
DefinitionSet<T>.cs            an immutable snapshot: ordered list, key index, hash
DefinitionStore.cs             Current<T>(), Load / Open (S5); Reload(), Changed later; source = Files | Database
DefinitionJson.cs              the one serializer setup (camelCase, enums by name, invariant, ordered)
Sources/                       FileDefinitionSource (data/definitions + overlay), DatabaseDefinitionSource
Seeding/                       DefinitionSeeder (first start + upgrade merge), JsonMergePatch (RFC 7386)
Upgrades/                      IDefinitionUpgrader: schema vN -> vN+1 on JSON documents
Kinds/<Module>/<Kind>.cs       the record types of each kind
ClientTables/ClientTable<T>.cs typed reader of the client's own tables (header-named columns)
```

Kinds are found by their `[DefinitionKind]` attribute, so there is no central list to edit.
