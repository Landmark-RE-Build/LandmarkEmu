# LandmarkEmulator.Database.World

**Library.** The EF Core model and migrations of each world's own database (`lmemu_world_<WORLD_ID>`): the world's
build sites, placed props, chests and their items, vendor stock, prop links and settings, Area Tool volumes, placed
designs, gallery comments and the world's definition tables. One database per world, so several worlds can share one
character database ([Database.Character](Project-Database-Character)), as on live Landmark.

Back to [Code Documentation](Code-Documentation).

## Main files

| Path | What |
|---|---|
| `WorldContext.cs` | The EF Core context: the world tables only, their keys and indexes |
| `WorldDatabase.cs` | The queries and saves of the world data; the world server reaches it as `Db.World` (`LandmarkEmulator.WorldServer/Database/Db.cs`). Its start-up migration runs under a database lock and adopts a database made before the database split |
| `Model/`, `Configurations/` | One class per table (`ClaimModel`, `WorldPropModel`, `ChestItemModel`, `GalleryCommentModel`, `DefinitionModel` …) and one `IEntityTypeConfiguration<T>` per table |
| `Definitions/` | `IDefinitionRepository` and its EF implementation: how the definition store (`LandmarkEmulator.Definitions`) reads and writes the world's definition rows with `Definitions:Source = Database` |
| `Legacy/` | `WorldAdoption` (what a world database made before the split becomes at start: adopted in place, moved over from the database named by `WORLD_KEY`, or imported from a bare install's character database; nothing is ever dropped), `MySqlWorldSchema`, `WorldAdoptionOptions` |
| `Migrations/` | The schema history, starting at `WorldBaseline` (the tables as the character migrations made them before the split); applied at start by the world server, after the auth and character migrations |

Tables and columns: [Database: World](Database-World).

The project references only [Database](Project-Database); `LandmarkEmulator.Definitions` uses it, never the other way
round.

To add a migration: `dotnet ef migrations add <Name> --project LandmarkEmulator.Database.World --startup-project
LandmarkEmulator.WorldServer --context WorldContext` (the design-time factory, `LandmarkEmulator.WorldServer/Design`,
uses a fixed MariaDB 11.4 version and needs no running database). Keep the model, the migration and
`Migrations/WorldContextModelSnapshot.cs` in step ([Database Migrations](Database-Migrations)).
