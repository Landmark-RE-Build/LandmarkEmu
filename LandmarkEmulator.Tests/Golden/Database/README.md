# Database goldens

What the server's EF Core models describe today, recorded by `LandmarkEmulator.Tests/Database/ModelTests.cs` before
the database code is reorganised (docs/refactor-plan.md, Part 1: structure only). A structural step on the database
code (a shared base class, one configuration class per table, moving the world tables into their own context) must
leave every file here unchanged.

All of it is built offline: no test opens a database connection. The contexts are made through their production
constructors with the MySQL provider (Pomelo) and a fixed MariaDB 11.4 server version
(`Tests/Support/DatabaseOffline.cs`).

## Layout

One folder per context:

| Folder | Context | Database |
|---|---|---|
| `Auth/` | `AuthContext` | `lmemu_auth` |
| `Character/` | `CharacterContext` | `lmemu_character` |
| `Social/` | `SocialContext` | `lmemu_social` (the social service) |
| `CharacterOnWorldConnection/` | `CharacterContext` on a world's own database connection | `lmemu_world_*` |
| `World/` | `WorldContext` (the world tables, split out of `CharacterContext`) | `lmemu_world_*` |

In each folder:

- `<Entity>.txt` (for example `Auth/AccountModel.txt`): EF Core's long description of one entity,
  `IEntityType.ToDebugString(MetadataDebugStringOptions.LongDefault)` of the design-time model: table, every property
  with its CLR type, column name and type, nullability, default value or SQL and value generation, keys, foreign keys,
  navigations, indexes and annotations. EF Core's convention bookkeeping annotations (`...Convention:...`) are left out;
  they are model-building scratch state, not schema.
- `_Model.txt`: the model's own annotations and the list of entities with their tables.
- `_CreateScript.txt`: `Database.GenerateCreateScript()`, the SQL that creates the whole database from nothing.
- `_Migrations.txt`: the migration ids in the order EF Core applies them (`Database.GetMigrations()`).

`CharacterOnWorldConnection/` holds only `_Migrations.txt`: its model and create script are checked to equal the
character ones (`CharacterOnWorldConnection_HasTheCharacterModel`), so they are not stored twice. Its migration list is
separate because the world split changes which migrations run on a world connection.

`World/` was recorded when `WorldContext` was made (database split, docs/refactor-plan.md): its entity files are
proven equal to the same entities' `Character/` files and its create script to the world tables' part of
`Character/_CreateScript.txt` (`WorldContext_Entities_EqualTheCharacterContextOnes`,
`WorldContext_CreateScript_IsTheLegacyDdlOfTheWorldTables`), so it pins the world tables once they leave
`CharacterContext`. The split migration (`SplitWorldTables`, renames to `legacy_*`) then removed those nine entities
from `Character/` (its `_Model.txt` and `_CreateScript.txt` were re-recorded with that migration and lost exactly
their lines); the other 22 character entity files did not change.

The tests also check that the model has no pending changes against the latest migration's snapshot
(`HasPendingModelChanges()`), and that no `<Entity>.txt` is left for an entity the model no longer has.

## Re-recording

Only on a commit that has not changed product code, as its own tests-only commit; or in the same commit as a new
migration, where the diff then shows exactly what the migration changes:

```bash
GOLDEN_RECORD=1 TEST_FILTER=Database.ModelTests tools/refactor/buildq.sh test
git diff LandmarkEmulator.Tests/Golden/Database      # review
tools/refactor/buildq.sh test                        # a normal run must pass
```

Delete the file of a removed or renamed entity by hand (recording never deletes files).
