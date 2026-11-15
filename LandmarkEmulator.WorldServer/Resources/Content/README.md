# Tunable content (AGENTS #22)

Server-authored loot / rate tables. Since rewrite step S8 the shipped defaults are definitions:
`data/definitions/loot/*.json` (kinds `loot-creature-kills`, `loot-kill-extras`, `loot-cavern-resources`,
`loot-chests`, `loot-lost-crystal`; `LandmarkEmulator.Definitions/Kinds/Content/LootTables.cs`), read by
`Game/Content/ContentTables.cs` through `Defs.Loot*`. This folder no longer holds them; the content files the world
shipped before are test data (`LandmarkEmulator.Tests/Definitions/Seeding/ContentLoot/`), proven to give the same tables.

**Live overrides** (edit without rebuilding the image):

`server-data/worlds/<WORLD_KEY>/content/` → container `/data/content/`

Precedence: definitions &lt; host override (a file replaces its whole table). On first start the world writes the
definitions' tables into an empty `/data/content/loot/` as content files (`cavern-resources.json`,
`cavern-treasure.json`, `creature-kills.json`, `lost-crystal.json`, `outpost-lost-chest.json`), without overwriting
host edits.

Reload in-game / admin console without a world restart:

- `loot reload`
- `content reload` (alias)

A bad or missing override keeps the previous good table and logs. Provenance stays in each definition file's
`meta`. Quiver / creature weapons stay out of loot.
