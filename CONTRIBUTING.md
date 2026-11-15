# Contributing to LandmarkEmu

A map of the code for people who want to fix or add something. For running a server see the README; for how the
client talks to the server see `docs/` (start with `docs/README.md`).

## Build and test

Needs the **.NET 10 SDK**.

```
dotnet build LandmarkEmulator.sln
dotnet test LandmarkEmulator.sln
```

Every change should keep the test run at **0 failed, 0 skipped**. Most tests are in `LandmarkEmulator.Tests/Rules`
(game rules, using the in-memory `Support/FakeWorld`) and `LandmarkEmulator.Tests/Packets` (byte layouts, many
checked against captures of the live game in `LandmarkEmulator.Tests/Data/PacketDumps`). The goldens under
`LandmarkEmulator.Tests/Golden` pin what the server sends today, byte for byte (`Golden/README.md`): a change that makes
one differ changed behaviour, so it is either a mistake or a deliberate fix that records the golden again
(`GOLDEN_RECORD=1`) in its own commit.

`LandmarkEmulator.Tests/Architecture` holds the rules about the code's shape, each with an allow-list that may only
shrink (`docs/refactor-plan.md`, "The ratchets"):

- a `.cs` file under `LandmarkEmulator.WorldServer/Game`, `Network`, `LandmarkEmulator.EnvServer.Core` or
  `LandmarkEmulator.Protocol/Zone` may not be longer than 1,500 lines (`SourceSizeTests`; the one longer file, the
  `SendSelfToClient.cs` model, is listed at its length): split a growing class into partial files by concern instead;
- packet bytes built, sent or read by hand outside the message models (`RawPacketSitesTests`), and game methods that
  take packet bytes (`RawEntryPointsTests`): every site left is on `raw-packet-allowlist.txt` / `raw-entry-allowlist.txt`
  with its reason (a file format, codec infrastructure, a service tunnel or relay, a dev tool, an open decision), so a
  new one fails;
- handlers only in `Network/Handlers/` (`HandlerLocationTests`), game code never names `WorldSession`
  (`GameNamesNoWorldSessionTests`), project references without cycles (`ProjectReferenceTests`), and every client packet
  the server does not answer listed in `client-coverage.txt` (`ClientCoverageTests`).

## Where things are

Almost all game code is in **`LandmarkEmulator.WorldServer`** (about 104,000 lines). The packet models it reads and
sends are in **`LandmarkEmulator.Protocol`**, shared with the services and the capture parser; the static game data is
in **`LandmarkEmulator.Definitions`** (the code) and `data/definitions/` (the JSON). The other projects are listed in the
README's "For developers" table. Every project has a `GlobalUsings.cs`: a namespace that three or more of its files
need is imported there once, so a file's own `using` lines name only what is special to it
(`tools/refactor/global_usings.py --check` finds a file that differs).

| Folder (`LandmarkEmulator.WorldServer/` unless named) | What is in it |
|---|---|
| `Network/` | The connection: `WorldSession` (one per client connection: the receive path in `WorldSession.Network.cs`, the outgoing queue, the character login in `WorldSession.Character.cs`), the gateway link, movement fan-out, `SessionGroups` (one packet to many players), `OpcodeStats` |
| `Network/Handlers/<Module>/` | The entry points: one `<Family>Handler` class per client packet family, one method per message, in the folder of the module that owns the family (`Core/` for the cross-module ones). Its `README.md` explains the receive path and lists every family with its handler |
| `Network/Message/` | `ZoneMessageManager`: the message registry and dispatcher of the world server, built from the attributes at start-up |
| `LandmarkEmulator.Protocol/Zone/` | `ZoneBase` (the family bases), `ZoneFamilies.cs` (each family's sub width, the one place it is declared), `Subs/` (the sub-opcode numbers per family), `Messages/<Family>/` (one model class per packet: `Read` for what the client sends, `Write` for what the server sends), `Records/` (records several models share), the dispatcher and the codec. `ZoneMessageOpcode` is the older opcode enum the codec still names packets by |
| `Game/<Module>/` | The game systems, one static class per system, grouped by module (namespace `LandmarkEmulator.WorldServer.Game.<Module>`). Large systems are split into partial files by concern (`Claims.Placement.cs`, `Creatures.Ai.cs`, ...; see "Partial files" below) |
| `Game/Entities` | The `Player` (the player's state and code: position and zoning, items, appearance, action bar, profile, persistence, the SendSelf packet; split into `Player.<Concern>.cs`), the entity interfaces creatures, pets and props share, guid ranges and transient ids (`README.md` there) |
| `Game/Operations` | Admins, dev commands, server settings, monitoring, restarts and shutdown |
| `Game/Sessions` | Who is online and where: the player list (`PlayerManager`), positions, sight, the login burst (`WorldEntry`) and zone-in (`ZoneIn`) |
| `Game/ClientUi` | Talking to the client UI: system messages, client Lua, right-click menus, web pages |
| `Game/Construction` | Voxel building: tools, copy / paste, designs, palettes, digging |
| `Game/Fixtures` | Props and everything placed: chests, movers, platforms, fireworks, prop settings |
| `Game/Sites` | Build sites: claims, permissions, upkeep, contents, Pioneer sites |
| `Game/World` | The landscapes: Spire, outposts, caves, graveyards, travel and teleports, world clock |
| `Game/Npc` | Creatures, their weapons, pets, world NPCs, creature loot |
| `Game/Combat` | Abilities, health, buffs, projectiles, weapons, encounters, stats |
| `Game/Items`, `Game/Inventory` | Items: uses, consumables, vaults, unlocks, salvage, wear; the bag itself and item definitions |
| `Game/Production` | Gathering and crafting: nodes, recipes, stations |
| `Game/Progression` | Goals and rewards: achievements, daily goals, titles, first-time events, membership |
| `Game/Characters` | The character itself: looks, emotes, preferences, inspect, deletion |
| `Game/Social` | Chat, friends, groups, guilds, mail, trades (and the social-service client) |
| `Game/Economy` | Store, commerce, vendors, gallery, contests, ratings |
| `Game/Games` | Site games and story tools |
| `Game/Content` | Tunable content tables (`ContentTables`: loot and rates as JSON, baked defaults plus host overrides) and `Defs`, the systems' one way to the static definitions (`Defs.<Kind>`) |
| `Game/Terrain`, `Game/WorldChannel` | The world's side of the Environment Server and of the world-channel / commerce services |
| `Database/` | `Db`: the three databases, `Db.Auth` (accounts), `Db.Characters` (characters and what travels with them, shared by every world) and `Db.World` (this world's build sites, props and other world data) |
| `Storage/` | Small database helpers (`DbExtensions`) |
| `Resources/` | Data shipped with the server (web pages, NPC definitions, baked content defaults) |
| `HostedService.cs` | Start-up order and the world tick (what runs every frame) |
| `WorldServerConfiguration.cs` | Every setting (`WorldServer.json` / Docker environment) |

The module names are the same in `Game/<Module>/` and `Network/Handlers/<Module>/`, so one system's code is found under
the same name in both; `tools/refactor/module_map.json` maps every file to its module.

### Partial files

A class that holds several concerns is split into partial files next to its main file: `<Class>.cs` plus
`<Class>.<Concern>.cs`, same folder, same namespace. Each part starts with a comment saying what it holds.

- **The main file** keeps the class comment, every field and auto-property with an initialiser (the compiler runs
  initialisers in file order across the parts, so they never move), the constructors, and usually the nested types
  and the tick entry (`Update`). A new part has no initialised field.
- **The concern names** are the same in every module: `Network` (building and sending packets), `Queries` (read-only
  lookups), `Persistence` (database load and save), `Permissions` (who may do what), `Lifecycle` (create, delete, a
  player entering or leaving), `Placement`, `Streaming` (what each client is sent as players move), `Requests` (a
  family's requests), `Settings`, `Rules`, `Definitions`, `Dev` (dev-command helpers), `Story` (story-tool hooks).
  Where none fits, the part is named after its system (`Creatures.Siege.cs`, `InstancedGames.Scoreboard.cs`).
  `TestReset` and `TestSeams` parts are for tests only (`ResetForTests`, `*ForTests` accessors; game code never calls
  them).
- **Finding a member:** grep the class's files by glob (`git grep -n "Name" -- "Game/Sites/Claims*.cs"`), or look it up
  in the split maps (`tools/refactor/split-maps/<Class>.json`). For its history, follow the main file
  (`git log --follow -- Claims.cs`) or blame the part with moved lines traced (`git blame -C -C -- Claims.Placement.cs`).

`docs/refactor-plan.md` ("Phase 2: structure") lists every split class with what each of its parts holds.

The terrain store itself (voxel edits, heals, veins, ownership) is **`LandmarkEmulator.EnvServer.Core`**; the world
talks to it only through `IEnvironmentServer` (`Game/Terrain/EnvironmentServer.cs`), so it can run in-process or as
its own service.

### Finding the code for a feature

1. Find the packet: `docs/protocol.md` gives the family, base opcode and sub-opcode (its 1.3 table also names the
   family's handler class); `Protocol/Zone/Subs/<Family>Sub.cs` has the sub's name.
2. The family's handler: the family list in `Network/Handlers/README.md` names its class and module folder; the
   handler-table golden (`LandmarkEmulator.Tests/Golden/Handlers/0x<base>-<Family>.txt`) names the method of each sub.
3. The handler calls one method of the game system that does the work, in `Game/<Module>/`.
4. `docs/gameplay.md` describes each system in words, with the file it lives in.

## How a request flows

```
client ─UDP─> Gateway (LandmarkEmulator.Gateway / GatewayServer)
           ─> WorldSession.Receive (Network/WorldSession.Network.cs)
                 pre-dispatch stages first: movement, the build cursor, telemetry (taken before any model is read)
           ─> ZoneDispatcher: the family header (ZoneFamilies.cs), the client model of (family, sub), model.Read
           ─> Network/Handlers/<Module>/<Family>Handler.<Message>(session, model)
                 (a sub without a model: the family's [ZoneSubFallback], with the bytes as a SubMessage)
           ─> Game/<Module>/<System>.Method(session.Player, typed values) does the work
           ─> player.Send(model) answers that player; players.SendToAll(model) everyone in sight or on the landscape
```

`Network/Handlers/README.md` gives the receive path step by step. Services in their own process (social, commerce, world
channel, Environment Server) are reached through `LandmarkEmulator.Internal` messages; each has a `Local...`
(in-process) and a `Remote...` implementation behind one interface, so a world works with or without them.

## Adding things

- **A packet the client sends:** docs/packets/recipe.md is the step-by-step recipe. In short: a model in
  `LandmarkEmulator.Protocol/Zone/Messages/<Family>/` (namespace `LandmarkEmulator.Protocol.Zone.Messages`,
  `[ZoneMessage(ZoneBase.X, XSub.Y, Direction.ToServer)]`, `Read` reading the body after the sub), its row in
  `tools/refactor/packet-owners.tsv`, a `[ZoneMessageHandler]` method in the family's class in `Network/Handlers/`, and
  the logic in `Game/` taking a `Player` and typed values. Add a layout test in `Tests/Packets/`, take the packet off
  `Tests/Architecture/client-coverage.txt`, and record the handler-table golden and the handler family list
  (`GOLDEN_RECORD=1`). Reading a body by hand outside a model, or a new game method that takes the bytes, fails the
  raw-site ratchets.
- **A packet the server sends:** a model in `LandmarkEmulator.Protocol/Zone/Messages/<Family>/` (`Write`, direction
  `ToClient`), sent with `player.Send(model)` or `players.SendToAll(model)` (`Network/SessionGroups.cs`, which
  serializes it once for every receiver). Check the field order against the client's reader (the docs name it) and add
  a test that reads it back the client's way: many client readers drop a packet that has a byte too many or too few.
  Game code does not send hand-built bytes: the raw send API is internal, and the few byte sends left (dev tools,
  service tunnels, the build-cursor relay) each have their line on `raw-packet-allowlist.txt`; bytes that must go out
  as given are a `RawZoneMessage`, which needs a line of its own.
- **Static data** (items, goals, tables the client does not send): a definition kind in `LandmarkEmulator.Definitions`,
  its JSON in `data/definitions/` (`data/definitions/README.md`), read by the systems through `Defs`
  (docs/refactor-plan.md, "Static data"). `docs/definitions/README.md` explains each kind and how a new kind is added
  (its entry type, its JSON file, its schema and manifest row, its `Defs` member and its generated page).
- **A setting:** `WorldServerConfiguration`, `Game/Operations/ServerSettings.Table.cs`, `docker/world/docker-compose.yml`,
  `.env.example`, `WorldServer.example.json` and `docs/docker.md`, then run `python tools/wiki_reference.py`.
  Gameplay settings default to what the live game did.
- **Work on the world tick:** anything that changes game state later (timers, delayed effects) runs from the tick
  (`HostedService`, e.g. `Abilities.Later`), not from `Task.Run` / `Task.Delay` continuations: the game classes are
  not written for two threads at once.
- **Terrain:** always go through `IEnvironmentServer`; inside `EnvServer.Core` mark changed cells with
  `MarkDirty` / `ClearDirty`.

## Conventions

- Comments explain *why* and cite the client function or capture a rule comes from (`FUN_14xxxxxxx`, see
  `docs/README.md` "Conventions"). Keep them when you move code.
- `[P]` proven from the client or a capture, `[I]` inferred: say which when you add a rule.
- No game files, client code or decompiled code in the repository.
- Game code takes a `Player` (or another entity) and typed values, never a `WorldSession`, a packet body or a sub
  number; a handler hands it `session.Player`.
- Time and randomness come from `GameClock` and `GameRandom` (`LandmarkEmulator.Shared`), so the tests can run the
  world on a fixed clock and seed; a state change that waits uses `GameClock.Delay` or the tick.

## Shared helpers

Use these instead of writing the pattern out again (each replaced many hand-written copies, `docs/refactor-plan.md`):

| Need | Use |
|---|---|
| A packet | a model (`LandmarkEmulator.Protocol`); inside a model's `Write`, `GamePacketWriter` |
| The same packet to many players | `players.SendToAll(model)` (`Network/SessionGroups.cs`) |
| A world setting | `WorldConfig.Current` |
| Saving some fields of a row | `Db.Characters.SaveFields(new XModel { Id = id }, m => m.Field = value, nameof(XModel.Field))` (`Db.World.SaveFields` for world data; `LandmarkEmulator.Database/LandmarkDatabase.cs`) |
| Global decimetres ↔ local metres | `TerrainEdits.ToLocal(x, y, z)` / `TerrainEdits.ToGlobal(local)` |
| Distance on the ground plane | `Geometry.Flat(a, b)` (`Game/Geometry.cs`) |
| The time, a delay, a random number | `GameClock.UtcNow`, `GameClock.Delay(...)`, `GameRandom.Shared` (`LandmarkEmulator.Shared`) |
| Run something, log a failure | `log.Try(action, "What failed.")` (`Shared/LogExtensions.cs`) |
| A new server process | `ServerHost.Run<HostedService>(Title, log)` (`Shared/ServerHost.cs`) |

## Where things are documented and where data lives

- **Packets:** `docs/packets/` has a generated page per packet family (its models, their layouts and notes; the index is
  `docs/packets/README.md`) and the recipe for adding or converting a packet (`docs/packets/recipe.md`).
- **Static data:** the definitions are JSON files in `data/definitions/<kind>/` (checked against `data/schemas/`), with a
  generated page per kind in `docs/definitions/` (`docs/definitions/README.md`, which also says how a kind is added).
  With `Definitions:Source = Database` (the default is `Files`) a world keeps its own edits in its world database, as
  patches on the shipped files.
- **Player and world data:** the databases (`lmemu_auth`, `lmemu_character`, `lmemu_world_<WORLD_ID>`,
  `lmemu_social`; the wiki's database pages, `wiki/Database-World.md` for the world database); the world's own files (outposts, landmarks, the Spire, contests) stay files under
  its world folder, keyed by `WORLD_KEY`.

The module layout and the server rework that made it are described in `docs/refactor-plan.md`; the tools the rework
uses (build queue, IL comparison, partial-file splitter, the checks above) are in `tools/refactor/` (`README.md` there).
