# LandmarkEmulator.Database.Character

**Library.** The EF Core model and migrations of the character database (`lmemu_character`): the characters and
everything that travels with them, shared by every world. Each world's own data is in
[Database.World](Project-Database-World) since the database split.

Back to [Code Documentation](Code-Documentation).

## Main files

| Path | What |
|---|---|
| `CharacterContext.cs` | The EF Core context: the character tables, their keys and indexes (no world table) |
| `CharacterDatabase.cs` | The queries and saves of the character data; the world server reaches it as `Db.Characters` |
| `Model/` | One class per table (`CharacterModel`, `CharacterItemModel`, `MailModel`, `GuildModel`, `TemplateModel`, `PlayerStudioProductModel` …) |
| `ISaveCharacter.cs` | Game objects that save themselves into a context |
| `Migrations/` | The schema history; applied at start by the login server and the worlds. `SplitWorldTables` and `GalleryCommentToWorld` renamed the tables that moved to the world database to `legacy_*` (nothing dropped); a world database made before the split got this chain up to `CharacterNpcFlag` and is adopted from there |

Tables and columns: [Database: Character](Database-Character).

To add a migration: `dotnet ef migrations add <Name> --project LandmarkEmulator.Database.Character --startup-project
LandmarkEmulator.AuthServer`. Keep the model, the migration and `Migrations/CharacterContextModelSnapshot.cs` in step
(a text column a migration makes NOT NULL needs `.IsRequired()` in the model).
