# LandmarkEmulator.Database.World

The per-world database (`lmemu_world_<id>`): everything that belongs to one world and not to a character or an
account (claims, chests and their items, vendors, gallery entries, the world's definition tables ...). One database
per world, so several worlds can share one character database.

**References:** `LandmarkEmulator.Database` only. It must **not** reference `LandmarkEmulator.Definitions`
(Definitions references this project), and `LandmarkEmulator.Shared` never references it, so the project graph has no
cycle.

**Used by:** WorldServer (through the `Db.World` facade in `LandmarkEmulator.WorldServer/Database/`), Definitions,
Tests.

## Status

Database split (docs/refactor-plan.md, "Database split"):

- `Model/`, `Configurations/`: the nine world tables of the split (moved from `LandmarkEmulator.Database.Character`; names, tables and
  columns unchanged), one `IEntityTypeConfiguration<T>` per table.
- `WorldContext`, `WorldDatabase` (the world server's `Db.World`, `LandmarkEmulator.WorldServer/Database/Db.cs`):
  the only way to the world tables; the character context no longer has them (its migration `SplitWorldTables`
  renames them to `legacy_*` in the character database).
- `Migrations/20261113000000_WorldBaseline`: the legacy DDL of the nine tables (proven by `Tests/Database/ModelTests`).
- `Legacy/WorldAdoption.cs` (+ `MySqlWorldSchema`, `WorldAdoptionOptions`): at start, under the migration lock, a
  database made before the split is adopted (case A in place, case B moved from the database named by key, case C
  imported from a bare install's character database), never dropped; the decision table is tested offline
  (`Tests/Database/WorldAdoptionTests`). `ILegacyCharacterChain`: the pre-split character migrations on the world
  connection, supplied by the world server (this project cannot reference the character one).
- The world's definition tables (step S7, docs/refactor-plan.md "Static data"): `definition_kind`, `definition`,
  `definition_history` (`Model/Definition*Model.cs`, `Configurations/Definition*Configuration.cs`, migration
  `20261114090000_DefinitionTables`), and the repository the definition store reads and writes them through:
  `Definitions/IDefinitionRepository.cs` (no definition kind is known here) with its EF implementation
  `Definitions/WorldDefinitionRepository.cs`, reached as `WorldDatabase.Definitions`. They stay empty until the world
  runs with `Definitions:Source = Database`; `LandmarkEmulator.Definitions` (`Seeding/DefinitionSeeder`) fills them.
- `gallery_comment` (step DB9): moved here from the character database, because a comment is keyed by the world's own
  claim id (`Model/GalleryCommentModel.cs`, `Configurations/GalleryCommentConfiguration.cs`, migration
  `20261114100000_GalleryComment`; the character migration `GalleryCommentToWorld` renames its table to
  `legacy_gallery_comment`). A pre-split world database's empty copy is renamed to `legacy_gallery_comment` by the
  adoption (case A, `AdoptionNames.MovedTables`); the importing world (world 1) copies the character database's legacy
  rows once after its migrations (`WorldAdoption.MovedImports`, marker `<baseline>_LegacyImport_gallery_comment`).
- `WorldDatabaseAssembly.cs` marks the root namespace (`WorldDatabaseAssembly.Assembly` for tests).

Design-time factory for `dotnet ef`: `LandmarkEmulator.WorldServer/Design/WorldContextFactory.cs` (fixed MariaDB 11.4,
no database needed).

## What will live here

From the rework plan (docs/refactor-plan.md, "Database split"), filled in by the database track (DB2-DB13) and the
definitions database step (S7):

```
WorldContext.cs                the EF context: world tables only (no character DbSets)
WorldDatabase.cs               WorldDatabase : LandmarkDatabase<WorldContext> (migrations under GET_LOCK)
Model/                         the world models, names / tables / columns unchanged (ClaimModel -> claim ...),
                               plus the definition tables (definition_kind, definition, definition_history)
Configurations/                one IEntityTypeConfiguration<T> per table
Migrations/                    20261113000000_WorldBaseline, 20261114090000_DefinitionTables, ...
Legacy/WorldAdoption.cs        adopts a pre-split world database / imports a pre-split shared install
```

The **definitions repository interface** (how the definition store reads and writes the world's definition rows)
lives here too, with its EF implementation, so `Definitions` can use it without this project knowing the definition
kinds. Namespaces: `LandmarkEmulator.Database.World` and `LandmarkEmulator.Database.World.Model`.
