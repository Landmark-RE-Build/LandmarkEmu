# Refactor plan: modules and shared helpers

Status (2026-11-15): steps 1, 2, 3 and 5 were done on the branch `local/refactor` (2026-10-29/30); step 4 (the big
files split by concern) was done on the branch `rewrite` in Phase 2 (see "Phase 2: structure" below), and the
conventions it set (part names, the main-file rule, the size guard) are in "Partial files and the size guard" and
"The split classes". Nothing changes behaviour, and every step kept `dotnet test LandmarkEmulator.sln` at 0 failed,
0 skipped. `CONTRIBUTING.md` describes the code as it is on the branch `rewrite` at the end of Part 1 (the docs step of
Phase 5: where things are, how a request flows, adding things), and `Network/Handlers/README.md` lists every handled
family, generated from the attributes (step H8, "Handlers" below).

Result on `local/refactor`: C# lines 193,367 → 187,831 (world server 108,164 → 105,243), from 4,062 per-file `using`
lines, about 1,100 lines of repeated code replaced by the helpers below, and 126 one-statement members / blocks
written shorter.

**On the branch `rewrite`** (the server rework, Part 1: structure only), `local/refactor` is merged with the newer
`client-0.695` commits (merge `d79f46c5`, `client-0.695` up to `3978b95b`), and the code those commits added follows
the same rules (the "M1" catch-up, one commit each):

- **Modules:** the new files sit in their modules (`BuildingDelete`, `BuildingSelectionBox` in `Construction`; the
  `Gathering.Health` / `Gathering.Stream` partials in `Production`; the three new `EnvServer.Core` files in
  `LandmarkEmulator.EnvServer.Terrain`), done in the merge. `ContentTables.cs` moved into the new module
  `Game/Content` (`fb954985`); `Geometry.cs` stays at the `Game/` root as a shared helper.
- **Global usings:** the pass of step 3 (a) over the new code (`0b331931`), now a committed tool
  (`tools/refactor/global_usings.py`). The merge check found one place where the `global using System;` of step 3 (a)
  changed what the compiler picks: in the `Unlocks.Clear` EF Core query, `kinds.Contains(x)` bound to the span
  overload, which EF Core cannot translate. `a6cc6509` calls `Enumerable.Contains` by name again. So a usings pass is
  proven with a byte compare of the builds, not assumed.
- **Helpers:** the merge re-applied them where conflicts met new code (`GamePacketWriter`, `WorldConfig.Current`,
  `TerrainEdits.ToLocal`); `e86a9ed4` switched the last two new configuration reads to `WorldConfig.Current`. The new
  lines have no other site with the same shape (no hand-built packet buffer, no send-to-everyone loop, no private
  flat-distance copy, no whole three-axis local conversion), and no new one-statement member or single-statement
  block to write shorter.
- **Docs:** file paths in docs, comments and the compose files follow the module folders (`M1d`).
- **Guards and skeletons (M2, M4):** `Tests/Architecture/SourceSizeTests` fails on a guarded file over 1,500 lines
  (allow-list that only shrinks), and source-reading tests read by glob (`Repo.ReadAll`). The new projects
  `LandmarkEmulator.Protocol`, `LandmarkEmulator.Definitions` and `LandmarkEmulator.Database.World` exist as
  skeletons (marker type + `README.md` each; `Protocol` holds the `IZoneRecord` contract), with their reference rules
  checked by `Tests/Architecture/ProjectReferenceTests` (no cycle: `Shared` references none of them). The folders
  `Network/Handlers/<Module>/` (plus `Core/`) and `Game/Entities/` exist with a `README.md` each.
- **Safety nets (step 1a, before any golden is recorded):**
  - *Goldens:* `Tests/Support/Golden.cs` compares output with files under `LandmarkEmulator.Tests/Golden/<Area>/`
    (`Golden.Match` for bytes, `MatchPackets` for a sequence of whole wire packets, `MatchText` for text). Only
    `GOLDEN_RECORD=1` writes them; a normal run fails on a missing golden (`Golden/README.md`).
  - *The wire:* `FakeWorld.Feed(session, wire)` runs a client packet through the real receive path
    (`WorldSession.FromClient`), `Receive` also returns the queued answer, `Drain` flushes and returns the whole wire
    packets the client would get; `ZoneWire` builds client packets. `Feed` fails a test when the server would drop
    the packet or a handler threw (the server only logs that), so a test cannot pass for the wrong reason.
  - *Test seams (P0a):* private state that tests used to reach by reflection with a string name is reached through
    internal `*ForTests` accessors in `<Class>.TestSeams.cs` partial files (WorldSession and the static tables later
    steps replace). A step that moves such a field re-points the accessor; the tests break at compile time, not at
    run time. `Tests/Architecture/TestSeamTests` keeps game code off them. IlCompare: only the accessors were added.
  - The tests of client input that called handler methods directly feed wire bytes instead.
- **Determinism (step 1a-det, before any golden is recorded):** a golden can only match if the server's output is
  the same on every run and in any test order. Four seams make it so; in production each one does exactly what the
  code did before (IlCompare: every changed method differs only by the call it now routes through):
  - *Clock:* `Shared/GameClock.cs` is the one time source of the game and network code (`UtcNow`, `Now`,
    `UtcNowOffset`, `TickCount64`, `TickCount`, `GetTimestamp()`, `Delay(...)`; `ServerClock.Milliseconds` reads it
    too). With no test source installed it returns what `DateTime.UtcNow`, `Environment.TickCount64`,
    `Stopwatch.GetTimestamp`, `Task.Delay` ... return. Tests install `Tests/Support/ManualClock.cs`: a fixed start
    that moves only when the test advances it; timers (`GameClock.Delay`) fall due inside `Advance`, in due order,
    and under `Determinism.Inline` their `ContinueWith` continuations run on the test thread too.
    Left on the real clock on purpose: log lines and log throttles (Pathing, VoxelOwnership, the admin monitor log,
    the world tick's failure log), report / telemetry / debug-dump files (Reports, Telemetry, BuildingClipboard), the
    shutdown wait and the watchdog (real-time waits paired with `Thread.Sleep`), the web page and relogin-save
    timeouts, durations measured with a `Stopwatch` for a log line (MovementTiming, Building, Outposts, Graveyards,
    TerrainLod, GameTableManager, TextManager, Gathering's census), the world thread's own tick timing
    (`ThreadManager`) and the position-save interval of `WorldSession` (a database write, nothing sent). Routed
    although they only measure: the admin monitor's per-system and whole-tick times (WorldServer `HostedService`'s
    tick, `AdminMonitor`) and `TerrainLod`'s per-copy build time (`Shared/GameClock.cs` lists them).
  - *Random numbers:* `Shared/GameRandom.cs` (`GameRandom.Shared`) replaces `Random.Shared` and the classes' own
    `new Random()`; in production it is `Random.Shared`. Tests seed it (`Tests/Support/SeededRandom.cs`). Not routed:
    security randomness on `RandomNumberGenerator` (store sign-in token, admin web session, CSRF key, SRP, the
    gateway's `RandomProvider`), the backend session `Guid`, and generators already seeded from stable values
    (`new Random(StableHash.Combine(...))`: trees, plants, camps, graveyards, outpost slots, daily goals).
  - *Run-time statics:* every module that keeps game state in static fields has an internal `ResetForTests()` in a
    `<Class>.TestReset.cs` partial file beside them (only `field.Clear();` and `field = <its initialiser>;`):
    state per session, character or entity, pending timers and work queues, throttle timers, id counters (transient
    ids, prop / pet / area guids, group / trade / invite / encounter / projectile ids, terrain transactions, the remote
    services' clock-seeded counters). `Tests/Support/WorldReset.cs` calls them all; `Tests/Architecture/TestResetTests`
    checks the files and that none is missed. Not reset: tables from the client's files or the database and their
    caches, settings, the world-preparation data that must stay consistent with its `loaded` flags (stamped
    outposts, graveyards and Pioneer slabs, caverns, warp crystals, pathing tiles, loot chest sites, world NPC
    instances, guild membership index), the terrain stores, and the watchdog / shutdown state.
  - *`FakeWorld.Reset()`:* every `FakeWorld` runs it when it is made: system clock and `Random.Shared` (or, with
    `new FakeWorld(deterministic: true)`, a `ManualClock` and `GameRandom` seeded with `FakeWorld.DefaultSeed`), then
    `WorldReset.ResetAll()`, then the item guid counters. `FakeWorld.Advance(ms)` moves a deterministic world's clock.
  - *Proof:* `Tests/Framework/DeterminismTests.cs` runs a scene (two players in the world, walking, chat, clock syncs,
    `/random`, 24 ticks of the world systems) twice, and again after leaving a mess behind, and compares every byte
    both clients were sent; it also checks that every static collection is back to its size after a reset (reflection
    over all static fields, so a new static nobody listed shows up).
  - *Test order:* `TEST_ORDER=reverse` makes the console runner (`Tests/Framework/TestRunner.cs`) run everything in
    reverse; `TEST_FILTER=a;b` adds name filters. The whole suite passes both ways
    (`TEST_ORDER=reverse tools/refactor/buildq.sh test`). Every golden is recorded forward and checked reverse (or the
    other way round) before it is frozen (`Golden/README.md`).
- **Sub sweep and handler table (step 1b-sweep):** the goldens that prove a step left the server's handling of client
  packets alone.
  - *Inputs:* `Tests/Data/client-subs-695.tsv` lists every zone family and sub-opcode number the 0.695 client knows
    (numbers only, from the research trace's coverage table and the client id tables), with the sub width the server
    reads; `Tests/Support/SweepCatalog.cs` reads it.
  - *Sub sweep* (`Tests/Handlers/SubSweepGoldenTests.cs`, `Golden/Sweep/<base>-<name>.txt`): every family x every
    sub (u8 families the server reads: all 256) x the bodies empty, 1 / 2 / 4 / 7 zero bytes, 64 zero bytes, 64 x 0xFF
    and the bodies the other tests feed (`Support/SweepFixtures.cs`), plus one packet with the base only (no sub bytes)
    per family with a sub-opcode (Phase 5 core step 5), each in a fresh deterministic world with the sender and an observer in
    range (`Support/SweepRecorder.cs`). Recorded: both clients' packets byte for byte, `OpcodeStats` "unanswered"
    entries, exceptions by type, log events per level (not their text), closed connections. Each family runs twice
    and the second pass is recorded (first-use table loads settle in the first); the stand-ins `FakeWorld.Reset()`
    leaves alone are pinned per case (`Support/SweepEnvironment.cs`), and answers queued behind thread-pool work
    are waited for before the drain. About 159,500 cases (154,806 plain, 4,663 admin), about 40 seconds.
  - *Handler table* (`Tests/Handlers/HandlerTableGoldenTests.cs`, `Golden/Handlers/0x<base>-<Family>[-<lane>].txt`):
    every zone attribute of the world server (models and handlers), keyed by its family, sub and direction, with its
    legacy opcode, properties and declaring member; one file per family, and a file per lane for the subs of a family
    that another lane owns (`Golden/Handlers/README.md`; until the pre-Phase-4 fixups one shared `HandlerTable.txt`). A
    step that moves handlers re-records it; the reviewed diff shows only moves, never a lost opcode.

The tools of the rework (build queue, usings pass, file → module map, the IL comparison that proves a step changed no
method, the partial-file splitter for step 4) are in `tools/refactor/` (`tools/refactor/README.md`).

## Why

- `LandmarkEmulator.WorldServer/Game/` holds 183 files side by side; nothing shows which belong together.
- 139 of them are static classes with their state in static fields, several of 2,000-4,000 lines (`Creatures.cs`
  4,063, `DevCommands.cs` 2,650, `Props.cs` 2,529, `StoryTools.cs` 2,497, `Claims.cs` 2,353, `InstancedGames.cs`
  2,234).
- The same few patterns are written out again and again (counted in WorldServer):
  - 177 × `var output = new List<byte>(); var writer = new GamePacketWriter(output); ... output.ToArray()`, and 16
    private `Build(sub, write)` helpers doing the same per class;
  - 41 × "send this to everyone on the landscape" loops over `PlayerManager.InZone`;
  - 84 × `ConfigurationManager<WorldServerConfiguration>.Instance.Config` (often with its own null check);
  - 48 × local ↔ global coordinate conversions written by hand around `TerrainStore.ZoneOrigin`;
  - 34 × "attach a model, set fields, MarkModified" partial saves;
  - several copies of small geometry helpers (flat distance, box tests).
- All 22 files of `LandmarkEmulator.EnvServer.Core` still declare `namespace LandmarkEmulator.WorldServer.Game.Terrain`.

## Steps (each one its own commit, tests green after each)

1. **Namespaces that match the project:** `EnvServer.Core` → `LandmarkEmulator.EnvServer.Terrain`.
2. **Modules:** move every `Game/*.cs` into its module folder and namespace (table below). Module names never
   repeat a class name (a namespace `Props` next to the class `Props` would break every `Props.X` call). One
   `GlobalUsings.cs` per project makes every module visible, so code inside the modules needs no extra `using` lines.
3. **Shared helpers**, each module switched to them (done; one commit per helper, `Refactor 3/5 (a)` to `(n)`):
   - global usings: a namespace three or more files of a project import is in its `GlobalUsings.cs` (4,062 lines);
     checked by building without PDBs: every assembly byte-identical;
   - `GamePacketWriter()` with its own buffer, `ToArray()`, `Count`, and `GamePacketWriter.Build(write)` (186 sites;
     the per-class `Build(sub, body)` / `Send(session, sub, body)` helpers are one expression each);
   - `sessions.EnqueueToAll(opcode, body)` for loops sending one built body to a set of sessions (56 loops);
   - `WorldConfig.Current` for the world configuration (85 reads, eight private aliases);
   - `CharacterDatabase.SaveFields` / `SaveWorldFields` for attach-a-stub partial saves (23), and the inventory's
     `SaveCount` / `SaveDelete` / `SaveItem` (21);
   - `ServerHost.Run<HostedService>` for the seven server processes' host set-up;
   - `MessageHandlers` (`Factory`, `Methods`, `Compile`, `Run`) for the four message managers and the four sessions'
     handler calls;
   - `TerrainEdits.ToLocal` (33 conversions), `Geometry.Flat` (five private copies), `log.Try` (eight wrappers),
     and per-module helpers (`Achievements.AppendRecords`, `Creatures.NearestLiving`, `Claims.OwnedBy` /
     `Overlaps`, `TerrainEdits.Locate` reused);
   - one-statement methods as `=>` members (86) and no braces around a single one-line statement (40), the style
     the rest of the code uses; checked by a Release build without PDBs: every assembly byte-identical.
   Left as they are on purpose: the local → global copies that multiply in double (`ToGlobal` multiplies in float),
   loops whose filters differ (range, re-zone, streams on hold), and failure messages built by interpolation (they
   would be built on every call).
4. **Big files split by concern** into partial files in their module (for example `Creatures.Spawning.cs`,
   `Creatures.Ai.cs`, `Creatures.Network.cs`), keeping each part's comments with its code. Done on `rewrite` (Phase 2,
   steps M3.1-M3.9): the eight files over 1,900 lines and the next nine over 1,200; "Phase 2: structure" below says
   which part holds what.
5. **Docs:** (done) file paths in `docs/`, `CONTRIBUTING.md`, the wiki, the tools and code comments follow the module
   folders; `CONTRIBUTING.md` lists the modules and the shared helpers. On `rewrite` (step M5, Phase 5) it also lists
   the partial-file vocabulary and the folders the rework added (`Game/Entities`, `Database/`, the Protocol and
   Definitions projects).

Not in this refactor (bigger, later): turning the static modules into instance services with interfaces, and
moving the reverse-engineering detail from code comments into `docs/`.

## The modules

Existing folders keep their names and namespaces: `Combat`, `Inventory`, `Npc`, `Social`, `Terrain`, `WorldChannel`.
Files and lines are what step 2 moved in (counted 2026-10-29); "+ n" are the files the later `client-0.695` commits
added there (see the status above).

| Module | What | Files | Lines | Systems (and their partial files) |
|---|---|---|---|---|
| `Game/Operations` | Admins, dev commands, server settings, monitoring, restarts and shutdown | 28 | 8,689 | Admin, AdminCommands, AdminMonitor, AdminMonitorPage, AdminSessions, Broadcasts, DevCommands, DynamicCommands, IconExport, ItemAudit, Kicks, LoginQueue, Reports, RestartSchedule, ServerClock, ServerHeartbeat, ServerSettings, ServerSettingsPage, ServiceStatuses, Shutdown, Telemetry, Watchdog |
| `Game/Sessions` | Who is online and where: the player list, positions, sight | 5 | 1,524 | Afk, Pacing, PlayerManager, PlayerPositions, Sight |
| `Game/ClientUi` | Talking to the client UI: system messages, client Lua, right-click menus, web pages | 5 | 1,290 | ClientFixes, ClientLua, RightClickMenus, SystemMessages, WebPages |
| `Game/Construction` | Voxel building: tools, copy / paste, designs, palettes, digging | 14 + 2 | 5,153 | BuildModeHolster, Building, BuildingClipboard, BuildingDelete, BuildingOffGridPaste, BuildingSelectionBox, DesignItems, DesignMaterials, ModelFootprints, Palettes, SiteDesigns, TemplateInstances, Templates, VoxelDestruction, WorldEditing |
| `Game/Fixtures` | Props and everything placed: chests, movers, platforms, fireworks, prop settings | 14 | 6,466 | Chests, Fireworks, LootChests, PropAnimations, PropEffects, PropLimits, PropSettings, Props |
| `Game/Sites` | Build sites: claims, permissions, upkeep, contents, Pioneer sites | 7 | 3,842 | ClaimInventory, Claims, Pioneer, SiteContents, SiteScreenshots, SiteUpkeep |
| `Game/World` | The landscapes: Spire, outposts, caves, graveyards, travel and teleports, world clock | 24 | 11,436 | CavernArrivalGuard, Caves, CrossWorld, Graveyards, LandmarksOfLandmark, Landscapes, OutpostSites, Outposts, Pathing, ProceduralPlacement, RuinSlots, SafeEject, Spire, Teleport, TeleportRequests, Travel, TravelQueue, WarpNetwork, WorldClock |
| `Game/Npc` | Creatures, their weapons, pets, world NPCs, creature loot | 5 | 5,435 | CreatureWeapons, Creatures, LootPinatas, Pets, RareDrops |
| `Game/Combat` | Abilities, health, buffs, projectiles, weapons, encounters, stats | 15 | 5,979 | Abilities, BootAbilities, Buffs, CharacterStats, DeadBodies, DefaultCalculatedStats, Encounters, Grief, Health, HeroicMovement, HitEffects, MovementEffects, Projectiles, StatNames, WeaponAttacks |
| `Game/Items` | Items outside the bag code: uses, consumables, vaults, unlocks, salvage, wear | 10 | 2,784 | Consumables, Durability, InventoryFilters, ItemUses, OverflowExpiry, RewardChests, Salvaging, Unlockers, Unlocks, Vaults |
| `Game/Production` | Gathering and crafting: nodes, recipes, stations | 6 + 2 | 2,842 | BarrenRecipes, Crafting, CraftingStations, Gathering (+ Health, Stream), RecipeBook |
| `Game/Progression` | Goals and rewards: achievements, daily goals, titles, first-time events, membership | 10 | 4,323 | Achievements, DailyGoals, Entitlements, FirstTimeEvents, Membership, Titles |
| `Game/Characters` | The character itself: looks, emotes, preferences, inspect, deletion | 10 | 2,257 | ArtTints, Barbershop, CharacterDeletion, CharacterResources, EmoteHolster, Emotes, Inspect, Portraits, Preferences, TemporaryAppearance |
| `Game/Social` | Chat, friends, groups, guilds, mail, trades | 15 | 6,162 | Chat, ChatBubbleColor, ChatRooms, FriendPositions, Friends, Groups, Guilds, Ignores, Mail, PublicChannels, RandomRoll, ShowcaseFollow, TargetNotOnline, Trades, Who |
| `Game/Economy` | Store, commerce, vendors, gallery, contests, ratings | 7 | 3,571 | Commerce, Contests, Gallery, Ratings, Store, StoreBundles, Vendors |
| `Game/Games` | Site games and story tools | 8 | 7,791 | AreaDefinitions, InstancedGames, StoryTools |
| `Game/Content` | Tunable content tables: loot and rates as JSON (baked defaults plus host overrides) | 0 + 1 | — | ContentTables (moved from the `Game/` root on `rewrite`) |

## The server rework (Part 1, branch `rewrite`)

Part 1 changes the structure only: every step keeps the packets, timing defaults and randomness the server had, and is
proven by the tests (never fewer, 0 failed, 0 skipped) and by `tools/refactor/IlCompare`. The rules the code and its
comments refer to:

### Project references

- `LandmarkEmulator.Protocol` references `LandmarkEmulator.Shared` only: packet models never see a database model, game
  code, `Gateway` or a server, so the world server, the services, the parser and the tests can all use them.
- `LandmarkEmulator.Database.World` references `LandmarkEmulator.Database` only, and never `Definitions` (the
  definitions repository interface lives in `Database.World`, and `Definitions` uses it).
- `LandmarkEmulator.Definitions` references at most `Shared`, `Protocol` and `Database.World`.
- `Shared` reaches none of the three, directly or through another project, and the solution's project graph has no
  cycle. (An early draft had `Shared` → `Database.World` → `Definitions` → `Shared`.)
- `LandmarkEmulator.Gateway` references `Protocol` (step W3.8) for the zone packets the gateway tunnels itself (its
  system lines, its command list, the CharacterSelectSessionResponse 0xF7 relog answer of `GatewayServer`'s
  `GatewayClient`); `GatewayServer` reaches it through `Gateway` and has no reference of its own.

`Tests/Architecture/ProjectReferenceTests` checks these rules on the `.csproj` files.

### Packet models (`LandmarkEmulator.Protocol`)

One model class per client packet (body only, `Read` and `Write` mirror images), the attribute and registry that map a
class to its family, sub and direction, the nested records several packets share, and the IO helpers. Unknown fields
keep their place and are named by what is known (`UnknownNN`, a `Tail` with a pointer to the open lead); short-body
tolerance is explicit, never a silent catch; the XML docs carry the reverse-engineering notes. A nested record
implements `IZoneRecord` (`Protocol/Zone/IZoneRecord.cs` has the binding contract: no opcode of its own, read / write
mirror images, plain data only, a public parameterless constructor so generic readers can create it). The contract
was written first so the definition codecs and the packet models can be built in parallel.

Whether the models reproduce live bytes is the parser's `conformance` verb (step W3.7,
`LandmarkEmulator.Parser/ZoneConformance.cs`): each captured zone packet is decoded the parser's way, written again by
its model and compared. `Packets/ConformanceGoldenTests` runs it over `LandmarkEmulator.Tests/Data/PacketDumps` and
pins the report (`Golden/Conformance/`); by hand it also reads `.pcap` / `.pcapng` captures, both directions. A
mismatch it finds is a lead, never fixed in Part 1.

The packet catalog [`docs/packets/`](packets/README.md) is generated by the parser's `catalog` verb
(`LandmarkEmulator.Parser/ZoneCatalog.cs`, the Phase 5 docs step): from the registry and the models' XML docs, one page
per family with a model (`0x<base>-<Family>.md`: the family's header, then each model's sub, direction, class, source
file, layout line and notes) and an index of every family. The models' docs name the client functions each layout was
read from; the pages leave those references out. `Packets/PacketCatalogTests` checks the committed pages against the
generator, so the commit that adds, moves, retires or re-documents a model regenerates them
(`dotnet run --project LandmarkEmulator.Parser -- catalog` from the repository root; `--check` only compares).

The legacy forms (step W3.5, the enum cleanup): a handler is a bare `[ZoneMessageHandler]` only, since the legacy
`[ZoneMessageHandler(opcode)]` constructor had no user left and was removed
(`OpcodeCodecTests.TheHandlerAttribute_HasOnlyTheBareForm`). The legacy `[ZoneMessage(opcode)]` form stays for three readers (`InitializationParametersLegacyRead` and the two
`ReferenceData*LegacyRead`): moving them would change well-formed sweep rows. `ZoneMessageOpcode` keeps every value:
the codec's `GetOpcode` matches incoming bytes against the whole enum, so a value no code names still decides which
receive path, log line and stats key a packet gets (and names it in the parser), and removing or renaming one is a
behaviour change, not a cleanup.

### Static data (`LandmarkEmulator.Definitions`)

The server's static game data as JSON definitions under `data/definitions/`, the typed kinds they load into (found by
their `[DefinitionKind]` attribute, no central list), the definition store the systems read, its two sources (the
files, or the world database with the server owner's edits), seeding and schema upgrades, and typed readers of the
client's own tables. The project's `README.md` lists the planned files.

- **S1-S2:** the library skeleton, and the wire codecs of the definitions the client receives in
  `Protocol/Zone/Records/Definitions/` (items 0x4B with the captured-block cache, goals, PropBase and the tint
  palette, the ReferenceData bodies).
- **S3 (converter):** the kinds of those records (`Definitions/Kinds/`), and the parser verb
  `defs export / build / verify / schema`: export turns the replayed dumps (`Resources/PacketDumps`) into
  `data/definitions/**` (the captured lists, `items/captured.lz4.bin` with the captured LZ4 blocks, `manifest.json`);
  build turns the files back into the dumps' bytes; verify checks the manifest, every record's codec and JSON round
  trip, and both ways against the dumps; schema writes `data/schemas/<kind>.schema.json`. `Build(Export(dump))` is the
  dump byte for byte (`Tests/Definitions/CapturedDefinitionsTests`). The server does not read the files until S5.
- **S4 (server-made records):** the items `ItemDefinitionBuilder` makes and the goals of `Achievements.Add*` as JSON
  (`items/server|fireworks|cosmetics|barren-recipes.json`, `achievements/dailies|tiers|tutorial|npc-quests.json`,
  after the captured file in the manifest's order). Until S5 deletes the builders they are the builders' output,
  re-recorded with `GOLDEN_RECORD=1`; from the JSON alone the 0x4B login list (one packet and cut at 100), its
  `RelogTag` and the goal template equal the S0 goldens (`Tests/Definitions/ServerMadeDefinitionsTests`).
- **S5 (the servers read the files):** a tests-only commit first re-recorded the goal goldens and the server-made goal
  files in the start-up's load order (the item definitions before the goals: the goal tiers' and tutorial goals'
  reward entries name their items with each item's icon and name text, which S0 and S4 had recorded with the item
  table empty). Then the switch: the setting `Definitions` (`Path`, empty = `data/definitions` beside the program;
  `Source`, `Files`, the only source until the world's definition tables exist) in `WorldServer.json` and
  `AuthServer.json`; both servers' project files copy `data/definitions/**` into their build and publish output (and
  `.dockerignore` keeps the folder in the image's build context); `DefinitionStore` (Definitions) loads every kind at
  the world's start-up, each kind on first use elsewhere (the auth server; the test runner, which reads the copy next
  to its assembly), and keeps values made once from the sets; the world reads it through `Game/Content/Defs.cs`.
  `ItemDefinitionManager.Load(items, blocks)`, `Achievements.Load(goals)` (with the NPC quest goals' text lookup kept:
  `ApplyNpcQuestTexts`), `Props.LoadDefinitions(props)`, the tint palette, the zone-in's PropBase list, the login's
  reference data and the admin page's category names read the definitions; the PropBase list and the reference data
  are made once instead of read from a capture per login. The item builder and the goal builders are gone (their
  records are data; the item ids the code hands out are `Game/Inventory/ServerItemIds.cs`, and the builder's
  static-table golden went with it), `Shared.Game.ItemAppearances` moved to `LandmarkEmulator.Definitions` and reads
  the item definitions, and the replayed captures are test data (`LandmarkEmulator.Tests/Data/PacketDumps`,
  `Support/PacketDumps.cs`; the parser's dump defaults point there). The S0 goldens (bytes, `RelogTag`, goal offsets),
  the login and SendSelf goldens are unchanged; `Tests/Definitions/DefinitionStoreTests` checks the settings, the
  build and publish layout, the bodies against the captures, the NPC quest text lookup and the character-select looks.
- **Sign-off of the two definitions golden changes** (Phase 3D review H-1 and M-1, accepted at the pre-Phase-4
  fixups; no golden changed with it):
  - *Re-recorded:* `Golden/Definitions/Achievements/Template.hex` and `Records.txt` in `17b6c7c3` (tests only, on
    unchanged product code; the plan named no such change to a Phase 1 golden). Accepted: the start-up loads the item
    definitions before the goals (`HostedService`: `ItemDefinitionManager.Load` before `Achievements.Load`), and the
    goal tiers and the advanced tutorial goals name their reward items with each item's icon and name text, leaving
    out an item without a definition. The 34 reward items the re-record added are what a running server sends, so they
    belong in the golden; S0 and S4 had recorded the goals with the item table empty.
  - *Deleted:* `Golden/Definitions/Tables/Inventory/ItemDefinitionBuilder.Items.txt` (the reflection dump of the
    builder's 79 item specs) went with the builder in the S5 product commit `fe88bece`, not in a tests-only commit.
    Accepted: the login item-definition list goldens (`Golden/Definitions/ItemDefinitions/LoginList.hex`,
    `ParsedDefinitions.txt` with all 2,964 records, `RelogTag.txt`, `LoginList-DefaultChunks.txt`), unchanged since
    step 1b-static, hold the records those specs made byte for byte, so the data stays pinned.
- **S6 inside the lanes** (pre-Phase-4 fixups, Phase 3D review M-4): `Game/Content/Defs` is a partial class. The main
  file is Track D's; each lane that moves hard-coded tables to definitions in step S6 adds its kinds' `Defs.X` members
  to its own part, `Game/Content/Defs.<Lane>.cs` (L3 to L11 have one; `lane_check.py` lets a lane add only its own).
  A lane cannot write `data/definitions/manifest.json` (core: every kind shares it), so it names a kind it adds in its
  own pending list, `data/definitions/pending/<Lane>.txt` (one kind id per line). The manifest check
  (`FileDefinitionSource.Verify`, used by `defs verify` and the definition tests) accepts a listed kind the manifest
  lacks, and `CapturedDefinitionsTests` leaves the listed kinds out of its kind list; loading never needed the
  manifest for a new kind (path order). Phase 5 regenerates the manifest once and deletes the lists: a kind both
  listed and in the manifest is reported (`data/definitions/README.md`). Phase 5 core step 4 did so: the manifest has
  all 53 kinds (the 43 the lanes and Track D listed, baseline `2026-11-14.1`) and `pending/` is gone; a kind added
  after it goes on a lane's list again until the core regenerates the manifest.

- **S0 / S6 for the lanes' remaining tables** (Phase 4 core-unblock): a lane lists a table in its own part of the S0
  list, `Tests/Definitions/StaticTableGoldenTests.<Lane>.cs`, records its golden in a tests-only commit A, then moves
  it in one S6 commit (tools/refactor/README.md, "Files named for a lane"). The S0 goldens' first line now gives the
  table's shape (`shape: list` / `shape: dictionary, key: <type>, comparer: <comparer>`), not its C# type, so a move
  into a kind of another element type compares the values. Which of the tables wave A listed are data (they move)
  and which stay in code (the rule: a table of game content moves; a table whose entries name server code paths, or
  that is built from named constants the code also tests one by one, stays):

  | Table | Lane | Decision |
  |---|---|---|
  | `ItemUses.siftedBags`, `ItemUses.expansions` | L5 | data: move (item ids and their tiers / storage steps) |
  | `Consumables.cooldowns`, `ores`, `gems`, `Drinks`, `veinSeers` | L5 | data: move |
  | `Consumables.effects` | L5 | code: stays (ability id to an effect delegate; the S0 dump would show only delegate types) |
  | `Unlockers.tintGroupItem`, `tintGroupTints` | L5 | data: move (the server's copy of two client tables it cannot read from the game data folder) |
  | `Vaults.vaultProps` | L5 | data: move |
  | `RewardChests.chestProps` | L5 | code: stays (built from the six chest prop constants the loot code branches on) |
  | `Crafting.UiStations`, `CraftingStations.propOverrides` | L5 | data: move |
  | `Gathering.treeKinds`, `plantKinds` (with the fallbacks), `CharmedTools`, `SpeedBurstTools` | L5 | data: move |
  | `Props.textProps` | L3 | code: stays (built from the StoryTools prop constants) |
  | `Props.platformPacks`, `platformParts`, `platformDocks` | L3 | data: move (PlacementPacks / prop ids) |
  | `Templates.StarterCastle` | L7 | data: moved (`data/definitions/construction/starter-castle-pieces.json`) |
  | `Store.MarketplaceProducts` | L8 | data: moved (`data/definitions/economy/marketplace-products.json`) |
  | `StoryTools.kindsById` | L6 | code: stays (built from the event and action constants `StoryTools.Execution` branches on, like `Props.textProps`) |

- **S10 inside the lanes** (Phase 4 core-unblock): a lane's synthetic client-table fixtures go in its own
  `LandmarkEmulator.Tests/Data/ClientTables/<Lane>/` (the test project copies the folder), its row types next to the
  caller or in `LandmarkEmulator.Definitions/ClientTables/<Lane>/`. The tables of `GameTableManager` that many files
  read have one shared facade, `GameTables` (`Definitions/ClientTables/GameTables.cs`: `PropDefs`, `Recipes`, the
  recipe components and maps, the crafting stations and their recipe mappings, `InventoryDefinitions`,
  `ComponentsOf`), with the old loader's members and its parse (`Tests/Definitions/Library/GameTablesTests`, also
  checked once by hand on the 0.695 files); lanes move their callers onto it. `GameTableManager` goes when the last
  caller has moved (Phase 5); until then a facade table is null wherever `GameTableManager`'s is (not loaded: tests,
  tools), so a moved caller behaves as before (Phase 4 core step 2). `BlackList` (BlackListEntries.txt, keyed by row)
  joined in core step 2; `ProfileDefinitions` and `ActionSlotDefinitions` are not in the facade yet: no lane asked for
  them.

  S10 exceptions, client files that stay with a reader of their own because they are no `^` text table:

  | File | Reader | Why it stays |
  |---|---|---|
  | the cave-placement `.cpa` files | `LootChests.AddSites` (L3) | a binary format (records of positions), not a header-and-rows text table; `ClientTable<T>` cannot read it |

- **Decided at Phase 4 core step 3** (the orchestrator's decisions on the wave C lanes' open questions):
  - **The world NPCs stay in `Resources/Npcs/*.json`** (`Game/Npc/WorldNpcs.Defs.cs`, L10) in Part 1: the `npc reload`
    dev command re-reads that folder while the server runs, which the definition store (loaded once, `data/definitions/`)
    does not do yet. No S0 golden and no S6 move for them in Part 1; Part 2 moves them with a reload of the store.
  - **The LootChests `.cpa` reader stays its own reader** (the S10 exception above): it is a binary file, not a client
    text table.
  - **Fotomat 0x98 stays a u8 family** in `ZoneFamilies` although the client reads an i16 sub: widening it would change
    well-formed rows of the 0x0098 sweep golden, so its models carry the sub's high byte as their first field
    (`SubHigh`; docs/packets/recipe.md, "Sub widths", which also has the rule for every declared width).

- **S11 (docs and the export rules):** `docs/definitions/` explains the definitions (where the data lives, how to
  change or add a kind, the provenance marks, the rules) and has one page per kind with every field, generated from
  the manifest, each file's `meta`, the schemas and the C# kinds' doc comments by `tools/definitions_docs.py` (`--check`
  reports a stale page; `Tests/Definitions/DefinitionDocsTests` checks that every kind has its page and index row).
  The no-client-text lint (`Tests/Architecture/DefinitionTextTests`, "The ratchets") reads every definition file;
  the text kept today is on its allow-list with a reason. The repository's side of the public export rules:
  `Tests/Definitions/DefinitionExportTests` checks that `data/definitions` and `data/schemas` hold only what may be
  published (definition JSON, the manifest, the captured item blocks, one schema per kind; never a client file); the
  export script itself (outside the repository) is changed only at push time.

### Database split (`LandmarkEmulator.Database.World`)

One database per world (`lmemu_world_<id>`) for everything that belongs to a world and not to a character or an
account (claims, chests, vendors, gallery entries, the world's definition tables), so several worlds can share one
character database. Table and column names stay as they are; a pre-split database is adopted, not rebuilt. The
project's `README.md` lists the planned files.

How the split runs (which database a world uses, the adoption of a database made before the split, the per-world id
ranges) is in `docs/docker.md`, "How the world split works (code)"; the tables are on the wiki's Database pages
(`tools/wiki_reference.py` writes them from the model snapshots) and the conventions on its Database Style page.

### Handlers (`Network/Handlers/<Module>/`)

The flat `*Handler.cs` files moved, family by family, into one folder per game module (the folder names of `Game/`),
plus `Core/` for groups that belong to no single module (zone-in, client state, telemetry); there is no "Misc"
handler, and since step W3.8 no flat file is left. Per module: one `public static class <Family>Handler` per packet family it owns (big families split by
concern), one method per client message named after the message, taking its typed model from `Protocol`. Handlers
stay thin: they branch only on the message's own fields, call exactly one system method in `Game/<Module>/` and may
send the direct reply; no loops over players, no database access, no packet reader, no raw byte arrays.

Every handler class, whatever its folder, is in the one namespace `LandmarkEmulator.WorldServer.Network.Handlers`, so
moving a handler file between folders changes no compiled code (and the handler-table golden lists the class by that
namespace). The cross-module family Command 0x1E and the zone-in and client-state groups are in `Core/`; a sub of a
cross-module family that another module owns has its handler in a part file of the family's class in that module's
folder (PlayerUpdate 0x26's class is the Characters module's since the pre-Phase-4 ownership moves below). In the core chain (H2, H3a, H4 and the W0.7 pilots) the handler-table golden (then one file,
`Golden/Handlers/HandlerTable.txt`) was re-recorded right after each handler step, in a tests-only `GOLDEN_RECORD`
commit of its own that lists every changed line, so on the step's own commit that one golden test failed (the five
commits are listed in `tools/refactor/known-red-commits.txt`, which the Phase 6 per-commit check reads). Since the
pre-Phase-4 fixups a step records its families' handler-table files in the same commit, and every commit is green;
the diff shows only the declaring types and the lines that changed. A handler step never changes the sub-sweep
golden; a family move in the lanes may change it in malformed-input rows only, approved and listed in the commit
message (docs/packets/recipe.md, the opening rule and "Sub widths").

- **H2** (the handlers in game files): 13 game files carried 14 `[ZoneMessageHandler]` methods. Each attribute moved
  to a one-line forwarder of the same name, `Network/Handlers/<Module>/<Family>Handler.cs` (the module of the game
  file), which calls the game method with the same arguments; the game method kept its body and documentation:
  `Progression/AchievementHandler` (Achievement 0x92), `Characters/CharacterCustomizationHandler` (0x11C) and
  `InspectHandler` (0x91), `Combat/HeroicMovementHandler` (0x105), `Construction/ToolHandler` (0x117),
  `PaletteHandler` (0xF5) and `MarketplaceImageHandler` (0x107), `Economy/ClaimVendorHandler` (0x112),
  `Fixtures/UpdatePropInteractionStateHandler` (0xFD), `Games/InstancedGameHandler` (0x10D) and
  `GameScriptingHandler` (0x111), `Operations/ProceduralDataMonitorHandler` (0x109), `BugSubmissionHandler` (0x55)
  and `ClaimReportSubmissionHandler` (0x56).
- **H3a** (the catch-all files split): `MiscHandler` (39 handlers and their helpers), `InteractionHandler` (16)
  and `PlayerHandler` (9) are gone. Every member moved unchanged, with its documentation, into the class of its family
  (`<ZoneBase name>Handler`) in the folder of the module that owns the family, or into a phase group in `Core/`:
  - `Core/`: `ZoneInHandler` (GameTimeSync with `LastClientTime`, ClientIsReady with the re-zone end and its
    arrival holds, ClientFinishedLoading, Synchronization), `ClientStateHandler` (ClientLog, KeepAlive, ClientMetrics,
    SetLocale, ClientInitializationDetails, PreferencePacket), `PlayerUpdateHandler` (all of `PlayerHandler`, plus
    the PlayerUpdate subs BindingCustomization, Loading, SetPlayerBio and InteractionInfoRequest),
    `PlayerUpdateManagedPositionHandler` (0xC7) and `CommandHandler` (0x1E, still one switch, with `UseItem`);
  - `Combat/`: `AbilityHandler` (every Ability 0x27 handler, the captured caster-info bodies with their static
    constructor, `CapturedCasterInfo`, `SendTravelCasterInfo`, `WeaponAttackInfo`), `EncounterHandler`, `TargetHandler`;
  - `Social/`: `MailHandler`, `FriendHandler`, `GroupsHandler`, `NotificationsHandler`, `GuildHandler`, `TradeHandler`;
  - `ClientUi/`: `UiHandler`, `HudManagerHandler`, `ClientPcDataHandler`; `World/`: `TeleportHandler`,
    `WarpNetworkHandler`, `ZoneSafeTeleportHandler`;
  - `Economy/`: `RatingHandler`, `FotomatHandler`, `AddClientPortraitCrcHandler`, `InGamePurchaseHandler`,
    `ClientInGamePurchaseHandler` (0xD0); `Characters/MountHandler`; `Progression/`: `FirstTimeEventHandler`,
    `PlayerTitleHandler`; `Npc/`: `CorrectNpcHeightsHandler`, `LootPinataHandler`; `Construction/`:
    `VoxelConstructionHandler`, `TemplateHandler`; `Fixtures/ChestHandler`.

  Each class has its own logger, so log lines name the new class. The callers of the moved helpers name the new
  class (`AbilityHandler.WeaponAttackInfo`, `AbilityHandler.SendFriendTeleportCasterInfo`,
  `ZoneInHandler.LastClientTime`). The raw-packet ratchet counts the moved sites under the module group of their
  new folder (`WorldServer/Combat`, `ClientUi`, `Economy`, and `WorldServer/Core` for `Core/`) instead of
  `WorldServer/Network`: 46 sites moved, every kind's total unchanged. The proof is `tools/refactor/il_moves.py`: with the old and new handler classes
  taken as one type, every method of the world server is identical, and the per-class members a split multiplies
  (each class's static constructor, its type shape, the closure caches) are checked by hand. The other flat handler
  files (`ActionBarHandler`, `ActivityHandler`, `AreaDefinitionHandler`, `CharacterSelectHandler`, `ChatHandler`,
  `ClaimsHandler`, `CombatHandler`, `CraftingHandler`, `InventoryHandler`, `PropHandler`, `TerrainHandler`,
  `VoiceHandler`) are not part of the split and stay where they are for now. (H3a's state, kept as history: by Phase 5
  all of them but L12's `ActivityHandler` and `CharacterSelectHandler` had moved into `Network/Handlers/<Module>/`,
  `CombatHandler` to `Network/Handlers/Combat/` in Phase 4 core step 3; `CharacterSelectHandler`, the last, went to
  `Network/Handlers/Sessions/` in step W3.8, so `Tests/Architecture/handler-locations.txt` lists no flat file now.)
- **H3b** (game logic out of the handlers): the bodies that are game rules moved, statement for statement, into the
  system of the module that owns them; the handler keeps its attribute, name and parameters and calls the system in
  one line. A system takes the session and the message model as the handler did (a model parameter the body never
  read is dropped); the module lanes give it typed values when they convert the family.
  - `Game/Sessions/ZoneIn.cs`: `ClientIsReady` (the initial world after SendSelf, or the end of a re-zone with its
    Spire / prop arrival holds, `FinishZoneIn`, `HoldZoneIn`) and `ClientFinishedLoading`; `Game/Sessions/ClientClock.cs`:
    GameTimeSync and `LastClientTime`.
  - `Game/Combat/CasterInfo.cs`: the captured caster-info bodies with their static constructor, `CapturedCasterInfo`,
    `SendTravelCasterInfo`, `SendFriendTeleportCasterInfo`, `WeaponAttackInfo` and the answer to CasterInfoRequest
    (`Answer`); `Game/Combat/Targeting.cs`: the Target 0xB5 slots (`Handle`).
  - `Game/Inventory/ItemTransfers.cs`: TransferItem's moves (`Transfer`), `Equip` / `Unequip` (game code called them on
    `InventoryHandler` before), `IsRightClickEquip`; `Game/Inventory/ItemTooltips.cs` gains the tooltip requests
    (`Answer`). The TransferItem reply and the chest routing stay in the handler until the family gets its models.
  - `Game/Fixtures/Interactions.cs`: Command 0x1E InteractRequest's chain (`Interact`, its `break`s now `return`s) and
    the dialog answer of Prop 0xED sub 0x1D (`DialogResponse`); `Props.PlaceFromPalette` (Prop 0xED PlacePropById).

  The proof: `tools/refactor/il_moves.py --rename` pairs each moved body with its new home (every one identical,
  the forwarders and the classes' shapes listed), and for the three cut-out case bodies the statement stream of the
  old switch equals the new switch with the system method's stream put in at its call. The raw-packet ratchet moves
  the zone-in sites from `WorldServer/Core` to `WorldServer/Sessions` and the tooltip ones from `WorldServer/Network`
  to `WorldServer/Inventory`; no golden changes (the handler table names the handler methods, which stay).
- **H4** (the raw intercepts become registered pre-dispatch handlers): `WorldSession.Receive` no longer tests packets
  inline. A public static method marked `[ZonePreDispatch(stage)]` (`Protocol/Zone/ZonePreDispatchAttribute.cs`) is bound
  by the zone dispatcher, one per stage (start-up refuses a second, or a wrong signature), and the receive path asks
  each stage at its old place, in the old order: `PositionUpdateChannel` (`Core/MovementHandler`, the movement frame to
  `Player.ApplyMovement`, B10), `BeforeOpcode` after the packet is counted as received (`Construction/WorldEditingHandler`,
  the 0x10C build cursor fast path), the new-form models and the legacy codec, `UnknownOpcode` (the same WorldEditing
  test once more, then the unanswered count), and `BeforeModel` at the top of the legacy model lookup
  (`Core/TelemetryHandler`: the telemetry opcodes go to the world channel's sink; CommerceSessionRequest is answered
  with the model `CommerceSessionResponse`, `{false, ""}`, the five bytes that were written by hand). Phase 4 core step 3 moved
  the `BeforeModel` question from the legacy model lookup to right after `BeforeOpcode`, ahead of the new-form
  dispatcher (no telemetry family had a new-form model, so the same packets reach it in the same order), so the
  telemetry families can get models (docs/packets/recipe.md, "Telemetry families"). The sub-sweep and
  movement goldens and the `OpcodeStats` counts in the sweep are unchanged; the handler table lists the four
  pre-dispatch methods (no opcode, so at its end) and the new model, re-recorded in the tests-only commit after the
  step; `Tests/Packets/ZonePreDispatchTests` pins the four registrations, the stage calls and the start-up checks.
- **Pre-Phase-4 ownership moves** (Phase 3D review M-7): a handler that sat in another lane's file moved, unchanged,
  into a file of the lane that owns its packet (`tools/refactor/packet-owners.tsv`), so every lane converts its
  families in its own files. A cross-module family's class is split into part files by module:
  `Core/PlayerUpdateHandler.cs` became `Characters/PlayerUpdateHandler.cs` (the family's lane, L10), with
  `Combat/PlayerUpdateHandler.Combat.cs` (Respawn 0x3B, L9) and `Fixtures/PlayerUpdateHandler.Fixtures.cs` (SetEnabled
  0x73, L3); `Core/CommandHandler.Social.cs` became `Social/CommandHandler.Social.cs` (IgnoreRequest, L1a). The
  PreferencePacket 0x03 handler left `Core/ClientStateHandler` for `Characters/PreferencePacketHandler` (L10). The
  Command switch's ConfirmFriendResponse case (sub 0x14) cannot move unchanged, so that sub is the Command lane's (L13)
  now. Only the PreferencePacket line of the handler table changed (its declaring type, re-recorded in the same commit);
  the part files keep their class, so the PlayerUpdate and Command lines are unchanged. `Network/Handlers/Core/` is
  L12's since, except `CommandHandler*` (L13).
- **H8** (the handler docs, Phase 5): `Network/Handlers/README.md` explains where a handler lives, the receive path
  step by step and how to write one, and ends with the family list: one row per zone family a handler takes (its sub
  width from `ZoneFamilies.cs`, the handler classes with the module folders of their methods, the number of message
  handlers, the family fallback), the pre-dispatch stages and the counts of `Tests/Architecture/client-coverage.txt`
  (the client packets known and not answered, step H7b). The list and the `Handler` column of the zone family table in
  `docs/protocol.md` 1.3 are generated from the attributes by `Tests/Handlers/HandlerReadmeTests` and rewritten by the
  same `GOLDEN_RECORD=1` run that records the handler-table golden; a normal run fails when either differs from the
  code (the 1.3 sub widths are checked against `ZoneFamilies.cs` too). `CONTRIBUTING.md` "Where things are", "How a
  request flows" and "Adding things" describe the code as the rework left it.

### The Player entity (`Game/Entities/`)

The player's state moves from `WorldSession` into a `Player` type, next to the entity interfaces and helpers that
creatures, pets and placed props share (guid ranges, transient ids, removing entities from clients, the remote frame
offset). `Player.cs` holds the constructor, session, identity and every initialised field; the rest is split by
concern (`Player.Movement.cs`, `Player.Zoning.cs`, `Player.Items.cs`, ...). Game systems take a `Player` (or another
entity) and typed values, never a `WorldSession`. `Game/Entities/README.md` lists the planned files.

Step P1a added the shared parts: the entity interfaces (`IEntity.cs`, implemented from P2 on), `EntityGuids` (every
guid range with the mask its system tests it with; the systems' `GuidBase` constants are now defined as these values,
so the compiled code is the same), `TransientIds` (the one transient-id counter, moved out of `PlayerManager`),
`EntityPackets.Remove` and `WorldFrame` (the remote frame offset). `InstancedGames`' private participant class is
called `Participant`, so the name `Player` is free for the entity.

Step P1b (approved by the user) dropped the two dump reads every new `WorldSession` made in its constructor:
`Resources/PacketDumps/SendSelf.bin` (655 KB, read into a field only commented-out code used) and
`TerrainCellManifest.bin` (1.4 MB, a property nothing read), about 2 MB read and held per connection. The only
observable change: a missing dump file no longer breaks a connect. The files stay in the tree (the tests read
`SendSelf.bin`, the parser's terrain packer writes both; step S5 moved all the captures to the tests' data,
`LandmarkEmulator.Tests/Data/PacketDumps`).

Step P2 added the `Player` itself as a facade: `WorldSession.Player` is made by the session's constructor (after every
initialiser) and never replaced; `Player.cs` and `Player.<Concern>.cs` forward every public / internal member of the
session that game code, handlers or tests use (generated by `tools/refactor/player_facade.py` from the member list
`tools/refactor/player_facade.txt`, which also names the members that stay on the session alone, with the reason). A
Player and its session converted to each other implicitly until step P6, so the systems could switch in any order.
Nothing called the facade yet. The raw-packet ratchet does not count the facade's two raw pass-throughs (`EnqueueMessage(opcode,
bytes)`, `SendRaw`): their callers are the raw sites. Both pass-throughs and the session members they forward to are
internal since step W3.6 (the raw send API is closed; see "The ratchets").

From step P3 on, the real code moved into the Player, one concern per step, and `WorldSession` kept a one-line
forwarder for each moved member (`Network/WorldSession.Forwarders.cs`, grouped by step, deleted in step P6), so every
caller compiled unchanged until the module sweeps switched them. Moved bodies stay as they were: where one hands the
session to a game system it passed `this` (the implicit conversion, until step P6), where the compiler needs the
session itself (`==`, generic inference) it says `Session`. State the session's not yet moved code still needs (the login, SendSelf, the periodic
save) is `internal` on the Player until the step that moves that code; `tools/refactor/player_facade.txt` lists each
such member under `[player-only]` with the step that ends it. The proof for each step is an IL compare "modulo the
Session hop" (`tools/refactor/il_hop.py` over two IlCompare dumps): every moved body equals the old one once the
`Session` / `Player` steps and the two type names are taken out.

- **P3a** (identity, appearance, profile): the character record (`Player.Character`, over the old `currentCharacter`
  field), `PlayerGuid`, `CharacterName`, `CharacterId`; `WorldSession.Appearance.cs` and `WorldSession.Profile.cs`
  moved whole into `Player.Appearance.cs` / `Player.Profile.cs`; the appearance snapshot `modelInfo` (an initialised
  field, now in `Player.cs`); and the two position fields the lightweight spawn reads (`lastPosition`, `lastRotation`,
  in `Player.Movement.cs`).
- **P3b** (position and movement, `Player.Movement.cs`): `Position`, `Facing`, `MovementState`, the velocity and the
  newest full movement body, and the movement receive path. The PositionUpdate branch of `WorldSession.Receive` is
  `Player.ApplyMovement(data)` now, called from the same place, with the same statements in the same order (the
  systems that follow movement, the re-attach re-zone, `PlayerManager.Enter`, `RelayMovement` last; B10). Its
  movement timing log moved with it; the moved code logs under the session's logger name, as before.
- **P3c** (zoning, B9): `WorldSession.Zoning.cs` moved whole into `Player.Zoning.cs` (the landscape, `SetZone`, the
  re-zone handshake and its flags, `SetPosition` and the arrival, the stream holds with their one `Interlocked`
  field and every reader of it), with the re-attach re-zone and the transfer arrival from `WorldSession.Character.cs`;
  `SaveForWorldMove` is in `Player.Persistence.cs`. The session's `OnReattach` and `Flush` (step P3f) still set and
  run the re-attach state through `Player`.
- **P3d** (items): `WorldSession.Items.cs` moved whole into `Player.Items.cs` (the inventory, the hidden and withheld
  recipe sets, giving and taking items, `SendItem`, the coins and `SendCurrencies`; its raw bytes are untouched, the
  packet lanes convert them), and the learned recipes (an initialised property) into `Player.cs`. The setters of
  `Inventory` and `LearnedRecipes` are internal on both sides until step P3f moves the login that sets them. The raw
  packet ratchet counts the moved sites under `WorldServer/Entities` now (the same number, moved from
  `WorldServer/Network`).
- **P3e** (action bars, client flags): `WorldSession.ActionBar.cs` moved whole into `Player.ActionBar.cs` (the bars'
  constants, the server's copy of the client's bars, slot changes, `PlaceOnActionBar`, `ForgetActionSlots`,
  `BuildHotbars`; `WorldSession.ActionSlot*` forward the constants), and the client flags into `Player.Client.cs`
  (`WorldReady`, `LoadingScreenDown`, `BuildHudReset`, `MotdSent`, `FreeBuildAtLogin`, `CurrentTarget`). The
  initialised ones (`ReadySent`, `FullNpcs`, `CastKeySeed`, `TransientId`, `TargetSlots`) and the bars' lock are in
  `Player.cs` in today's relative order. The session makes its Player at the end of its constructor, so the cast key
  seed and the transient id are still drawn as the session is made, in the same order, with no other draw between.
- **P3f** (lifecycle, persistence, SendSelf; B11): `Player.Load(model)` is the one load list of the login and the
  re-attach (the record, unlocks, inventory, learned recipes, achievements, world NPCs, preferences, inventory
  filters, in that order). `WorldSession.OnCharacterLogin` stays the gateway's entry point and runs, in today's order:
  `Player.Load`, the placement (`Landscapes.LeaveClosedEventIsland`, `Pioneer.LeaveOldLand`, `Pioneer.Settle`),
  `WorldEntry.SendLoginPackets` (`Game/Sessions/WorldEntry.cs`: SendZoneDetails, InitializationParameters,
  ClientGameSettings, the three reference data packets, SkillBase, moved verbatim with the `ZoneDetails` capture;
  `WorldSession.ZoneDetails` read it there until step P6), `ItemDefinitionManager.SendLoginList`,
  `Player.BuildSendToSelfPacket`, `PlayerManager.ReplaceOlderSessions`. The re-attach moved into `Player.OnReattach` (`Player.Lifecycle.cs`; the
  session's `OnReattach` forwards), so the re-attach state is private again. `MarkOnline`, the played time and the
  periodic position save are in `Player.Persistence.cs` (all on `Db.Characters`), SendSelf in `Player.SelfPacket.cs`.
  `Flush` calls `Player.TickBeforeSend()` (the re-attach re-zone when due) after the events and
  `Player.TickAfterSend()` (the periodic save) after the sends; `LinkClosed` calls `Player.LeftWorld()` (position, then
  played time) after `PlayerManager.Leave`. `Tests/Rules/WorldEntryTests` pins the queued opcode order. What stays
  internal on the Player afterwards: what the session calls (`Load`, the two ticks, `LeftWorld`, `ApplyMovement`) and
  what its test seams reach.

Step P4 (wave 0 of the type swap) gives every API that takes or returns a **collection** of players (or a delegate
over one) a Player-typed form, because the implicit conversions cover single values only: a `List<WorldSession>` is
never a `List<Player>`. Only the APIs that code of another lane, the core or the tests calls get one; an API used only
inside its own lane is swept together with its callers. Two forms of one-line forwarder, both marked in the code:

- `// TWIN (P5)`: a Player-typed forwarder next to the API, which keeps its code (game modules). When a twin can be
  an overload it has the API's name (`Groups.MembersOf(Player)`, `HitEffects.PlayOn(..., IEnumerable<Player>)`,
  `DynamicCommands.Register(..., Action<Player, string>)`); when only the result's type differs it has its own name,
  listed in `tools/refactor/player_sweep.txt` until step P6 renamed them back: `PlayerManager.InZonePlayers` /
  `OnHomePlayers` / `SnapshotPlayers` / `FindPlayer`, `Buffs.WithTogglePlayers`, `Props.ViewersOfPlayers`,
  `Creatures.ViewersOfGuidPlayers`. The class's own sweep (P5, `tools/refactor/player_sweep.py`) makes the API
  Player-typed (under the twin's name, if it has one) and mirrors the twin into the API's bridge.
- `// BRIDGE (P6)`: the old session-typed form forwarding to the Player form, which holds the code. `Network/` is never
  swept by a lane, so its two collection APIs take this form at once: `SessionGroups.EnqueueToAll` / `SendToAll` over
  players, and `ZoneSessions.AllPlayers` (with `All` as its bridge). Step P6 deletes every bridge and renames the twins
  back.

The conversions were `Game/Entities/PlayerBridges.cs` (deleted in step P6; `AsPlayers` / `AsSessions` lazy, so a
source was enumerated as
often as the API enumerates it; `ToPlayers` / `ToSessions` copy, for list and read-only collection types; nulls stay
null). A delegate overload makes an untyped lambda or a method group ambiguous, so the existing callers of
`DynamicCommands.Register` and the `RemoteGroups` constructor now name the delegate type: `Membership` and
`RemoteSocialService` cast their own method (the same delegate, the same IL; it is swept with them), and
`DynamicCommands`' static constructor registers through explicitly typed lambdas, which also compile whichever of
`Emotes` / `Who` is swept first (for /who the lambda now wraps `Who.Run`: one call more, the same command). A cast of
another module's method group would break as soon as that module is swept first. The raw-entry ratchet counts a
Player parameter as it counts a session (kinds `session-bytes` / `session-sub`), so a swept entry point stays in its
kind.
`Tests/Rules/PlayerTwinTests` checked that each Player form answered what its session form answered, that every twin
and bridge was a one-line forwarder and that the sweep's tables matched the code.

Step P6 removed the migration scaffolding, in this order, each commit green:

- the tests (by test file group) and then the handlers and `Network/` stopped leaning on it: a game system gets
  `session.Player`, a moved member is read on the Player, a Player handed to a session-typed `Network/` API is
  `player.Session` (`MovementFanout.Queue`, `GatewayLink`, `ZoneSessions.ReplacementOf(...)?.Player`), and the tests
  get the player from `FakeWorld.Player(guid, name, items)` (or `FakeWorld.Session(...).Player`; the session is still
  what `FakeWorld.Feed` / `Drain` / `Outgoing` take);
- then every `// BRIDGE (P6)` overload, `Game/Entities/PlayerBridges.cs`, `Network/WorldSession.Forwarders.cs`, the
  session's two copied statics (`RemoteFrameOffset`, `ZoneDetails`: read at `WorldFrame.RemoteOffset` and
  `WorldEntry.ZoneDetails`) and the two implicit conversions went (`tools/refactor/player_facade.txt` lists the moved
  members under `[player-only]`);
- the twins took their methods' names back (`PlayerManager.InZone` / `OnHome` / `Snapshot` / `FindByGuid`,
  `Buffs.WithToggle`, `Props.ViewersOf`, `Creatures.ViewersOfGuid`, `ZoneSessions.All`, now Player-typed; the sweep's
  `[twins]` table is empty);
- `PlayerManager.AllocateTransientId` (a forwarder to `TransientIds.Next` since step P1a) went.

`Tests/Architecture/GameNamesNoWorldSessionTests` keeps it that way: no file under `LandmarkEmulator.WorldServer/Game/`
names `WorldSession` in code, except the lines of `Tests/Architecture/game-worldsession-allowlist.txt` (one block per
lane, exact counts, only shrinks; today `Game/Entities/Player.cs` alone, for the Player's `Session`). The handlers keep
`WorldSession` as their first parameter (the transport) and hand the game `session.Player`.

### Partial files and the size guard

A class that holds several concerns is split into partial files named `<Class>.<Concern>.cs` in its module folder.
The concern is a PascalCase noun from a small shared vocabulary (`Network`, `Persistence`, `Queries`, `Ai`,
`Spawning`, `Movement`, ...), so the same concern has the same name in every module. Every field or auto-property with
an initialiser, the static constructor and the instance constructors stay in the main file (`<Class>.cs`) in their
order: the compiler runs initialisers in file order across partial files. `tools/refactor/SplitPartial` does the
mechanical part and refuses unsafe moves. `Tests/Architecture/SourceSizeTests` fails on a guarded file over 1,500
lines (an allow-list of older long files that only shrinks), and source-reading tests read a class through all of its
files (`Repo.ReadAll`), so they keep working after a split.

### Member order of reflection-read types

Some types are read by reflection in declaration order, so moving one of their fields or properties changes behaviour
although no method changes: `GameTable<T>` maps table columns through `GetFields()` / `GetProperties()`, the settings
page walks `WorldServerConfiguration`'s properties, `System.Text.Json` writes properties in order, and EF Core builds
its model and new migrations in entity property order. `SplitPartial` therefore moves fields and properties only when
its map lists them (`allowFieldMoves`), and such types are compared with member order counted
(`IlCompare` without `--ignore-order`, or `--keep-order <type>`).

### Compiler-generated names in IL comparisons

Roslyn numbers lambdas, closures, state machines, local functions and delegate caches by the ordinal of the method
that contains them (`<M>b__12_0`, `<>c__DisplayClass12_0`, `<M>d__12`). Moving a member to another partial file
changes those ordinals although the code is the same, so a raw comparison of two builds would report hundreds of
false differences. `IlCompare` replaces each ordinal by the owning method (`<M>b__@M_0`), found from the IL, and lists
any ordinal it cannot assign under Warnings (`tools/refactor/README.md`).

## Phase 1 safety nets

Phase 1 of the rework recorded what the unchanged server does, so every later structural step can prove it changed
nothing. All of it is tests only, except the test seams of step 1a (clock, random numbers, `ResetForTests`, the
`*ForTests` accessors; the golden harnesses reach the private game state they read or set through such accessors too,
in `<Class>.TestSeams.cs` files, never by reflection on a member name, except for a private nested type no internal
member can expose: `TerrainHeights.Grid`, built by reflection for the world-tick scenes' stand-in height grid) and
`GameClock.FromLocalTime` (SendSelf's creation date, a local time, is read as UTC under a test clock so the golden is
the same on every machine; in production it is `new DateTimeOffset(local)` as before).

**What exists** (all under `LandmarkEmulator.Tests/Golden/`, read from the source tree by `Support/Golden.cs`; each
folder has a `README.md`; about 580 files, 18 MB):

| Folder | Test | What it pins |
|---|---|---|
| `Sweep/` | `Handlers/SubSweepGoldenTests` | Every client packet family × sub × a set of bodies: what both clients were sent, unanswered counters, exceptions, log levels, closed connections (step 1b-sweep above). |
| `Handlers/` | `Handlers/HandlerTableGoldenTests` | Every zone model and handler attribute, keyed by family, sub and direction, one file per family (and per lane slice of a family whose subs belong to several lanes). |
| `Player/` | `Rules/PlayerLoginGoldenTests`, `PlayerGoldenTests`, `PlayerMovementGoldenTests` | The login burst step by step, SendSelf per fixture character, the per-player packet builders, items, coins and action bars, stream holds, a movement replay (`Support/PlayerGoldenWorld.cs`, with an empty read-only database stand-in, `Support/PlayerGoldenDatabase.cs`). |
| `Definitions/` | `Definitions/DefinitionGoldenTests`, `StaticTableGoldenTests` | The login item-definition list and its chunks, the achievement template, reference data bodies, and 27 hard-coded tables as JSON lines (`Support/DefinitionsDump.cs`). |
| `Database/` | `Database/ModelTests` | Per EF context (Auth, Character, Social, Character on a world connection): one file per entity, the model, the create script, the migration list; plus "no pending model changes" (`Support/DatabaseOffline.cs`, no server needed). |
| `Ticks/` | `Ticks/WorldTickGoldenTests` | Six scenes driven tick by tick through the server's world tick (`Support/TicksWorld.cs`, `TicksScene.cs`): streaming, creatures, trees, re-zone, the flush order. |
| `DevCommands/` | `Rules/DevCommandGoldenTests` | Every dev command, bare and with representative arguments, run by an admin with a second player in range: replies, the dev commands' log lines, exceptions, both clients' packets, closed connections (`Support/DevCommandRecorder.cs`; lines that would touch files, background world writes or other threads' timing are listed as skipped). |
| `Harness/` | `Harness/GoldenHarnessTests` | The golden format itself. |
| `Packets/` | `Packets/ModelMappingGoldenTests`, `Packets/Families/<Family>GoldenTests` | (Phase 3, W0.3) the caster-info replies with movement effects and the item tooltip bodies, recorded before their models stopped calling game code; (W0.7 on) per family, the whole wire packets of its send sites and requests, recorded in its commit A (`Packets/<Family>/`, `docs/packets/recipe.md`). |
| `Parser/` | `Packets/ParserGoldenTests` | (Phase 3, W0.6) the capture parser's decoding of every `Resources/PacketDumps` file (since S5 `LandmarkEmulator.Tests/Data/PacketDumps`), recorded before it moved onto the registry. |
| `Conformance/` | `Packets/ConformanceGoldenTests` | (Phase 5, W3.7) the parser's `conformance` report of the same dumps: each decoded, written again by its model and compared with the capture; the packets not written back exactly. |

Beside them: `Database/QueryTranslationTests` translates the EF queries that use local collections offline (and an IL
scan fails on any span-bound expression tree), and `Tests/Architecture/*` guards the project references, file sizes,
test seams and resets.

**Running.** A normal `tools/refactor/buildq.sh test` compares every golden and never writes one (a missing golden
fails). The order must not matter: `TEST_ORDER=reverse tools/refactor/buildq.sh test` runs every class, test and data
row in reverse and must pass too. A golden that only fails in one order points at a test that leaves process-wide
state behind (a table, a cache, a connected service): fix that test or pin the state in the golden's world
(`Support/SweepEnvironment.cs`, `PlayerGoldenWorld.Caches`), never re-record to hide it.

**Re-recording.** Only on a commit that has not changed product code, and in a dedicated tests-only commit:

```bash
GOLDEN_RECORD=1 tools/refactor/buildq.sh test                 # or TEST_FILTER=<test class> for one area
git status --short LandmarkEmulator.Tests/Golden              # review every changed file
tools/refactor/buildq.sh test                                 # passes without recording
TEST_ORDER=reverse tools/refactor/buildq.sh test              # and in reverse
```

A structural step that makes a golden differ changed behaviour: fix the step, do not re-record. A whole
`GOLDEN_RECORD=1` run on a clean tree must leave `git status` clean; that is the check that every recording is stable
across the whole merged suite.

## Phase 2: structure

Phase 2 split the long classes into partial files by concern (steps M3.1-M3.9) and set the ratchets that keep raw
packet code from growing again (R0). No behaviour changed: every split commit was proven with `tools/refactor/IlCompare`
(member order ignored: 0 method bodies changed, `.cctor` / `.ctor`, attributes, properties and resources unchanged; the
only difference counted with member order is the split class's own member list), the tests (never fewer, 0 failed,
0 skipped) and every Phase 1 golden unchanged. The DevCommands step is the one exception that changed IL by design:
its 247-case `switch` became twelve group methods, and only `Run` changed (`tools/refactor/README.md`,
`split_devcommands.py`).

### The split classes: which part holds what

A part file is `<Class>.<Concern>.cs` next to the main file, in the same module folder and namespace, and starts with a
short comment saying what it holds. The main file `<Class>.cs` keeps the class comment, every field and auto-property
with an initialiser (the compiler runs initialisers in file order across the parts), the constructors, and usually
the nested types and the tick entry (`Update`). A member whose comment sat above the wrong member stayed where its
comment is, so a few members a map would have moved are still in the main file (`Claims.HandleRequest`,
`StoryTools.Handle`, `TerrainEdits.Compare`, `WeaponCombat.KeywordsOf`).

Concern names shared by every module (a system-specific noun is used where none fits):

| Concern | Holds |
|---|---|
| `Network` | building and sending packets: the code packet models replace later |
| `Queries` | read-only lookups |
| `Persistence` | database load and save |
| `Permissions` | who may do what |
| `Lifecycle` | things coming and going: create, delete, a player entering or leaving |
| `Placement` | putting something into the world |
| `Streaming` | what each client is sent as players move (interest ranges) |
| `Requests` | a family's request router (the sub switch) |
| `Settings` | values an owner or player edits |
| `Rules` | rule tables and the helpers that apply them |
| `Definitions` | kinds and definitions |
| `Dev` | dev-command helpers |
| `Story` | story-tool hooks |
| `TestReset`, `TestSeams` | the Phase 1 test seams (`ResetForTests`, `*ForTests` accessors); game code never calls them |

| Class (folder) | Parts beside the main file |
|---|---|
| `TerrainEdits` (`EnvServer.Core/Terrain`) | main: keys, cell / layer lookup, the store's state, the dirty set with its private `MarkDirty` / `ClearDirty`, `Flush` and the idle short-list (`CompactIdle`, `SpillIdle`), which stay private and together; `Loading` start-up load and one-time repairs; `Healing` regrowth and permanent cells; `Shapes` dig sphere and server-made surfaces; `Destruction` box reverts and temporary destruction on build sites; `Diffs` the client's edit diffs (check, apply, commit); `Cells` voxel and layer reads / writes, `ToLocal` / `ToGlobal`, `Locate`; `Versions` layer versions, `CellsUpdate`, the zone-in manifest |
| `TerrainLod` (`EnvServer.Core/Terrain`) | `Refresh` building the coarse copies; `Octree` cell addressing between levels; `VoxelFarm` the client's LOD mesher port |
| `Claims` (`Game/Sites`) | `Placement`; `Upkeep`; `Lifecycle` abandon, delete, relocate; `Settings` tags, time, music, name, welcome text; `Permissions`; `StartingLocation`; `Adventure` Edit / Play Mode; `Network` ClaimsBase packets; `Queries` |
| `Props` (`Game/Fixtures`) | `Queries`; `Text` sign / book text; `Placement`; `Create` the prop entity, duplicate, moves; `Permissions`; `Edit` tints, on / off, the owner's name; `Removal` pick up, recycle, despawn, stow / return; `Cost`; `Persistence`; `Network`; older parts `ClaimItems`, `MenuName`, `Movers`, `Platforms`, `PlayModeVisibility`, `Stream` |
| `InstancedGames` (`Game/Games`) | `Rules`; `Queries`; `Rounds`; `Players` the request handler, join / leave, teams; `Scoring`; `ControlPoints`; `Respawn`; `Network`; `Hud`; `Scoreboard`; older parts `Editor`, `Finder`, `Monitor`, `Queue`, `Rework` |
| `StoryTools` (`Game/Games`) | `Kinds` what a prop can do in Links; `Links` stored Links; `PropState`; `PlayMode`; `Execution` events and the action switch; `Spawns`; `Clicks`; `Timers` the tick and its dev commands; `Network` ObjectScripting replies |
| `Creatures` (`Game/Npc`) | `Definitions`; `Caverns`; `Ai`; `Navigation`; `Combat` creature attacks and hit tests; `Lifecycle` death, loot, respawn; `Streaming`; `Spawning`; `Fungus`; `Healers`; `Siege`; `Factions`; `Network`; `Story` story-tool creatures; `Dev`; `Queries` |
| `WorldSession` (`Network`) | split along the lines the `Player` entity takes over: main identity, initialised fields, constructor; `Network` packet traffic, `EnqueueMessage`, `Flush`; `Zoning` re-zones and arrivals; `Character` login, character record, position; `Items`; `Appearance`; `ActionBar`; `Profile`; `SelfPacket` the `SendSelfToClient` builder. Steps P3a-P3f moved the player's parts whole into `Game/Entities/Player.<Concern>.cs` ("The Player entity" above); the session keeps its main file, `Network`, `Character` (the login) and `TestSeams` |
| `DevCommands` (`Game/Operations`) | main `Run` (line parsing, `@Name`, usage check, client-code targets, the error catch), `RunGroups` and `Outcome`; one `Run<Group>` per wiki group: `Character`, `Items`, `Travel`, `Building`, `Terrain`, `World`, `Social`, `Commerce`, `Combat`, `Games`, `Server`, `Debug`; older parts `Usage`, `ClientCode` |
| `Outposts` (`Game/World`) | `Placement` stamping the ruins; `Garrisons`; `Streaming` the tick and prop streaming; `Interaction` Lost Chest and Lost Crystal; `Trips`; `Landscapes` outposts on every landscape with caves; `Worker` the background stamper; older part `Rotation` |
| `Pathing` (`Game/World`) | `Tiles` the walkable grid; `Lines` straight walks; `Paths` the queue and A*; `Sites` build-site grids; `Monitor` |
| `Guilds` (`Game/Social`), `GuildService` (`SocialServer`) | the same parts in both: `Queries`, `Lifecycle`, `Chat`, `Requests`, `Membership`, `Ranks`, `Settings`, `Network`, `News` |
| `Commerce` (`Game/Economy`) | `Requests` the InGamePurchase entry points; `Wallet`; `Products`; `AccountStore`; `Market`; `Sales`; `Review`; `Network` |
| `Achievements` (`Game/Progression`) | `Template`; `Progress`; `Network`; `Tracker`; `Hooks` what systems report; older parts `NpcQuests`, `Tiers`, `Triggers`, `Tutorial` |
| `WeaponCombat` (`Game/Combat`) | `Weapons` the kits; `Desperado`; `Swings`; `ChargedAttacks`; `Channels`; `Dev`; `Rules`; `Defence`; `CasterInfo`; older part `Targeters` |
| `Abilities` (`Game/Combat`) | `Casts`; `Network`; `Travel`; `Weapons`; `Stats`; `Harvesting` |

The split maps (`tools/refactor/split-maps/<Class>.json`) list every member that moved and each part's full header.

### Finding a member

- **Where it is now:** `git grep -n "MemberName" -- "LandmarkEmulator.WorldServer/Game/Sites/Claims*.cs"` (the
  class's files by glob), or `grep -n '"MemberName"' tools/refactor/split-maps/*.json` for the part it moved to. A
  member that no map lists is still in the main file (or in a part that existed before the split).
- **Its history:** a part file is new in its split commit, so `git log --follow` on it starts there. Follow the main
  file instead (`git log --follow -- <Class>.cs`; that also crosses the module moves of step 2, which were renames),
  search the class's files for a text (`git log -S"MemberName" -- "<folder>/<Class>*.cs"`), or blame with moved lines
  traced (`git blame -C -C -- <Class>.<Concern>.cs` names the commit that last changed each line before the move).
  A whole-file move (such as `WorldSession.Zoning.cs` to the `Player` later) is a rename: `git log --follow` works.

### The ratchets

The counts and lists in `LandmarkEmulator.Tests/Architecture/` may only go down. A step that turns code into models lowers
them; nobody raises them.

| Ratchet | Test | Baseline | What it counts |
|---|---|---|---|
| File size | `SourceSizeTests` | the allow-list in the test | files over 1,500 lines under `WorldServer/Game`, `WorldServer/Network`, `EnvServer.Core` and `Protocol/Zone` (since W0.3). Phase 2 took the list from 12 files to 1 (`SendSelfToClient.cs`, now `Protocol/Zone/Messages/SendSelfToClient/`, 3,166 lines); no entry was added or raised. Since step H7b a ceiling is its file's length (`AllowListedCeilings_AreTheFilesLengths`) |
| Raw packet sites | `RawPacketSitesTests` | `raw-packet-sites.txt` | packet bytes built, sent or read by hand outside the message models (the login / gateway projects' `Network/Message/Model/`, `LandmarkEmulator.Protocol`), in code only (comments and strings skipped): `new GamePacketWriter`, `GamePacketWriter.Build`, `new GamePacketReader`, `EnqueueMessage` / `EnqueueToAll` with an opcode and bytes, `SendRaw`, `BitConverter.To*` (not `ToString`) and `GetBytes`, `BinaryPrimitives`, `Convert.FromHexString`, and (since Phase 4 core step 3, kind `zonewire-encode`, under `WorldServer/Game/` only: the services tunnel whole packets with it on purpose) `ZoneWire.Encode`. Every project that handles game packets is scanned; the others are listed in the test with the reason |
| Raw packet sites, each with its category | `RawPacketSitesTests` | `raw-packet-allowlist.txt` | since step W3.6 the sites that stay raw on purpose, since step H7b every raw site left: one line per (file, kind) with its exact count, the file's lane and a reason (`format`: a file-format reader or writer; `codec`: codec infrastructure, the packet readers and writers, the protocol frames, the internal message primitives, the parser, the sign-in cryptography's hex; `transport`: the internal link and the protocol session's socket send; `tunnel`: packets the social, commerce and group services built, handed on; `relay`: WorldEditing 0x10C relayed as the client sent it; `dev`: the DevCommands packet tools; `decision`: raw for now by an open decision the line names). They are not counted in `raw-packet-sites.txt`, which has no count line since H7b; the list only shrinks |
| Raw game entry points | `RawEntryPointsTests` | `raw-entry-points.txt` | public or internal methods in the `Game` namespaces (by reflection) that take a `GamePacketReader`, a `WorldSession` and a byte buffer, a byte buffer named `body`, or a `WorldSession` and a `sub` |
| Raw game entry points, each with its category | `RawEntryPointsTests` | `raw-entry-allowlist.txt` | since step H7b every raw entry point left, one method a line (`<lane> <Type.Method> <kind> <reason>: <text>`, the reasons of the raw-site list): 18 at H7b. `raw-entry-points.txt` has no count line; the list only shrinks |
| Client coverage | `ClientCoverageTests` | `client-coverage.txt` | since step H7b: every packet the 0.695 client sends (the C>S and both rows of `Tests/Data/client-subs-695.tsv`) that the server does not answer, one line per (family, sub) with its owner lane and what the receive path does with it (`nohandler`, `fallback`, `legacy`, `unread`): 179 of 500 at H7b. Answered: a pre-dispatch stage takes it, or a handler takes its client model. The list only shrinks: a packet that gets a handler takes its line off |
| Definition text | `DefinitionTextTests` | `definition-text-allowlist.txt` | since step S11: the text the definition files under `data/definitions` keep, one line per (file, key) with its exact count, the file's lane and a reason (`client-text`: a copy of the client's text the server compares with or logs; `capture`: the live server's own text in a replayed capture; `server`: text the server writes, shows or sends; `key`: the entry's key, naming a client table row or model): an entry or envelope property named `name` / `description` or ending in `Name` / `Description`, with a non-empty string. 11 lines at S11 (docs/definitions/README.md, "No client text"). The list only shrinks; new text gets a text id |

Counts are kept per group, one block per group in the baseline file (`<group> <kind> <count>`). Both ratchets count
per lane (below, "The lanes"; `core` is one group too): the raw packet sites since step W0.8 (until then a world-server
module was one group, `WorldServer/<Module>`, and every other project one group) by the lane of the site's file in
`tools/refactor/lanes.tsv`, the raw game entry points since step H7a by the lane of the method's source file, which
the test reads from the PDB. Baseline at R0: 1,241 raw packet sites (`new-writer` 171, `writer-build` 47,
`new-reader` 118, `enqueue-raw` 341, `enqueue-all-raw` 54, `send-raw` 10, `bitconverter-read` 278,
`bitconverter-bytes` 74, `binary-primitives` 121, `hex-body` 27) and 138 raw entry points (`reader` 1,
`session-bytes` 128, `body-bytes` 3, `session-sub` 6). `BitConverter` and `BinaryPrimitives` are also counted where
they read a file format or a hash in a scanned project; those lines fall when their code moves (the IO primitives of
`Shared` go to `Protocol`).

- **The scan's own checks** (Phase 4 core-unblock): `TheScan_FindsTheKnownRawSites` no longer needs a total floor or
  a site of every kind. It checks that the scan reads the solution's sources (over 500 files), that every kind the
  allow-list still names is found (a lane that converts the last site of a kind removes its line, and the kind may
  then be 0), and `TheScan_FindsOneSiteOfEachKindInASample` checks every pattern on a sample with one site of each
  kind. In the entry-point ratchet a `ReadOnlyMemory<byte>` parameter named `source` (a model's `Source`, passed
  along unread to log or forward) is not `session-bytes`; any other byte buffer is
  (`RawEntryPointsTests.ASignature_CountsUnderItsKind`).
- **The raw send API is closed** (step W3.6): `WorldSession.EnqueueMessage(ZoneMessageOpcode, byte[])`, `SendRaw(byte[])`
  and their `Player` pass-throughs are internal, and the send kinds (`enqueue-raw`, `enqueue-all-raw`, `send-raw`, and
  `raw-message`: `new RawZoneMessage`, the one public way left to send bytes) have no line in `raw-packet-sites.txt`.
  `TheRawSendApi_IsClosed` checks both; every raw send left is on `raw-packet-allowlist.txt`
  (`TheAllowList_IsWhatTheCodeHas`: exact counts; `TheAllowList_IsWellFormed`: kind, reason, lane, one block per lane).
- **A count rose:** the test fails and lists the group's sites. New code builds and reads packets through a model.
- **A site moved** inside its group (another file or class of the same module): nothing to do.
- **A site moved to another group** (for example a reply built in a flat handler moving into its module): lower the
  old group's line and raise the new group's line by the same amount, in the same commit; the kind's total must not
  rise. This is the only time a line goes up, and the commit says so.
- **A count fell** (a baseline line until step H7b; since then an allow-list line, below): the test fails until the
  baseline is lowered in the same commit. Edit the line (a line whose count
  reaches 0 goes), or let the tests write it and review the diff:

  ```bash
  RATCHET_LOWER=1 TEST_FILTER=Raw tools/refactor/buildq.sh test
  git diff LandmarkEmulator.Tests/Architecture/*.txt
  ```

  `RATCHET_LOWER=1` only ever lowers a count (and writes a missing file from the code); a rise still fails. For the
  size ratchet, lower the file's ceiling in `SourceSizeTests.AllowList`, or remove the entry once the file is within
  the limit (the test says which).

Since step H7b every raw site and raw entry point left is on its allow-list with a category and a reason, so the
count left is explained line by line; `EveryRawSite_IsOnTheAllowList` and `EveryRawEntry_IsOnTheAllowList` keep the
two baselines without a count line. A site or method that goes takes its line off (or lowers its count) in the same
commit; one that moves to another file or lane moves its line. `TheAllowList_IsWellFormed` and
`TheAllowList_IsWhatTheCodeHas` of both tests check the reason, the lane, one block per lane and the exact counts.

`HandlerLocationTests` (step H7a) keeps the handlers where B14 puts them: every zone handler attribute
(`[ZoneMessageHandler]`, `[ZonePreDispatch]`, `[ZoneSubMap]`, `[ZoneSubFallback]`, `[ZoneFamily]`) is in the namespace
`LandmarkEmulator.WorldServer.Network.Handlers` and never in game code, the handlers the dispatchers bind are public
static, every file under `Network/Handlers/` declares that one namespace, and a handler's file is
`Network/Handlers/<Module or Core>/<Class>.cs`. The twelve flat handler files that are older than the module folders
are listed in `handler-locations.txt`, one block per lane; the list may only shrink (a lane that moves its file into
its module folder, a `git mv` with no compiled change, takes the line off in the same commit). The list is empty
since step W3.8 and closed since H7b (`TheAllowList_IsEmpty`).

### The lanes

The module work after the core chain runs in parallel lanes, and every file has one owner, so no two lanes edit the
same file or the same line of a shared list. Step W0.8 committed the full file list, `tools/refactor/lanes.tsv`: one
row per tracked file, product and test files, with the lane that owns it (`core` for the files no lane edits), plus
the folders where each lane may add files; and `tools/refactor/packet-owners.tsv`: one owner lane per zone
`(base, sub, direction)`. `tools/refactor/lane_check.py` checks a lane branch against them (`tools/refactor/README.md`
has the rules); `Tests/Architecture/Lanes.cs` reads the file list for the ratchets. The world server's game folders
follow this table (the rules the list was first written from):

| Lane | Owns |
|---|---|
| L1a Social I | `Social/` Groups (with `RemoteGroups`, `IGroupService`), Friends, FriendPositions, Ignores |
| L1b Social II | the rest of `Social/`; `WorldChannel/` except the commerce files; the flat `ChatHandler`, `VoiceHandler` |
| L2 Sites | `Sites/`, `Operations/Reports`; `ClaimsHandler` |
| L3 Fixtures | `Fixtures/`, `Npc/LootPinatas`; `PropHandler` |
| L4 Progression | `Progression/` |
| L5 Items and production | `Items/`, `Production/`, `Inventory/`; `ActionBarHandler`, `CraftingHandler`, `InventoryHandler` |
| L6 Games | `Games/`; `AreaDefinitionHandler` |
| L7 Construction | `Construction/`, `Terrain/`; `TerrainHandler` |
| L8 Economy | `Economy/` (without `Gallery`), `Characters/Portraits`, `WorldChannel/` `ICommerceService`, `LocalCommerceService`, `RemoteCommerceService` |
| L9 Combat | `Combat/`; `CombatHandler` |
| L10 Npc and characters | `Npc/` (without `LootPinatas`), `Characters/` (without `Portraits`), `Sessions/Afk` |
| L11 World | `World/` |
| L12 Operations and client | `Operations/` (without `Reports`), `ClientUi/`, `Sessions/` (without `Afk`), `Network/Handlers/Core/` except `CommandHandler`; `CharacterSelectHandler`, `ActivityHandler` (the 0xA0 family, from L4 at the Phase 4 core-unblock) |
| L13 Command 0x1E | `Network/Handlers/Core/CommandHandler*` |
| TrackD | `Content/`, `Economy/Gallery` (the definitions database, the content tables, gallery comments) |
| 3D | `Entities/` (the Player and the session belong to the core chain, never to a lane) |
| Shared | the `Game/` root helpers |

All folders are below `LandmarkEmulator.WorldServer/Game/` unless they start with `Network/`. A handler file in
`Network/Handlers/<Module>/` belongs to the owner of the family it handles (`FriendHandler` L1a, `LootPinataHandler` L3,
`PlayerUpdateHandler` L10), a part file of a cross-module family to the lane of its module folder
(`Social/CommandHandler.Social.cs` L1a, `Combat/PlayerUpdateHandler.Combat.cs` L9); `Core/` is L12's, except
`Core/CommandHandler*` (L13).

Track D runs alone, after every lane has merged. Its steps need core files (S7 = DB10: `WorldServer/HostedService.cs`,
`Definitions/DefinitionsConfig.cs`, `DefinitionStore.cs`, the world context, migrations and snapshot; DB9 and D1: the
gallery-comment and Player Studio product files of `Database.Character`, the adoption; their tests, the database
goldens and the generated wiki pages). `tools/refactor/lane-exceptions.tsv` lends exactly those to Track D, one row
per file or folder with its reason, and `lane_check.py` refuses them to every other lane. Two things Track D's steps
touch stay with their lanes, because the lanes finish first: `Game/Economy/Commerce.Market.cs` (L8, the D1 listing
filter) and `Game/Operations/ServerSettings.Table.cs` (L12, the Definitions setting's text); the orchestrator moves
their rows to Track D after L8 / L12 merge if D1 or S7 needs them. The `defs reload` aliases in `DevCommands` are
step L13's (Phase 5). Phase 4 core step 3 added L13's block to `lane-exceptions.tsv`: the 35 files outside
`CommandHandler.cs` that read or send Command 0x1E subs or that the Command handler calls with raw bytes (other lanes'
files too: L13 runs alone with Track D, so `lane_check.py` lets it be lent them). Both lanes merged in Phase 5 run A,
and Phase 5 core step 4 removed both blocks and emptied `LENDS_LANE_FILES`: no path is lent any more, so every file
is its `lanes.tsv` lane's again (the file keeps its header, so a later step can borrow again). The sites where two
lanes meet (one lane calls, sends or pins another's member) are converted in wave D, three sub-waves that merge one
after the other: D1 providers add typed members and keep the old ones for their callers, D2 callers switch, D3 deletes
what is left and retires the legacy requests (`docs/packets/recipe.md`, "Wave D"). In the "3D" and "Shared" rows the
lane is `core` since W0.8. The other projects: the SocialServer's friend, group, ignore and presence services and its
`ClientPackets` are L1a's, chat, guild and mail L1b's, matchmaking L6's; the WorldChannel brokers go with their
families (trade L1b, rating L8, encounters L9, the sinks and the logout L12); the CommerceServer's services L8; the
service messages in `LandmarkEmulator.Internal` with their families; everything else there is `core`. Test files go
with the game classes they use most, the family golden folders and sweep files with the family's owner, the static
table goldens with their module, the handler-table files with the lane their name gives (the family's, or the lane
of a slice), the dev-command goldens with L12 (and, since Phase 5 core step 4, the admin sub sweep of Command 0x1E,
`Golden/Sweep/Admin/0x001E-CommandBase.txt`: the admin commands live in L12's `Operations` files since L13 merged; the
plain Command sweep stays L13's, the Admin 0x1F sweep core's), the core chain's own tests and goldens (Player,
login, ticks, database, parser, the protocol core) with `core`.

## Phase 3, track 3B: the protocol project

Steps W0.3-W0.6 (with H1) put the zone protocol into `LandmarkEmulator.Protocol` and built the machinery the module
lanes move their families onto. Until the pilot families (W0.7, below) no family used the new forms: every client
packet went through the legacy codec and message table, and every Phase 1 golden is unchanged.

- **W0.3 (moves):** the models (`Protocol/Zone/Messages/<Family>/`, one flat namespace
  `LandmarkEmulator.Protocol.Zone.Messages`; the legacy carriers `SubRequest8/16/32` and `InformationalMessage` in
  `Messages/Raw/`, deleted in Phase 5 core step 5 once no family used them), the shared records (`Zone/Records/`), `ZoneMessageOpcode`, the two attributes (without the old
  `ClientProtocol` filter, which the protocol project cannot see), `ZonePacket` and the opcode codec
  (`ZoneOpcodeCodec`, formerly `WorldSession.GetOpcode` / `GetOpcodeBytes`). Before the move, the five models that
  called game code were taken apart (W0.3a): the game module maps its state into plain model data
  (`CharacterStats.Records`, `MovementEffects.Effect` as a `ClientExecutedEffect`, `Game/Inventory/ItemTooltips.Of`).
- **W0.4 + H1 (registry and dispatcher):** `ZoneBase` and `Subs/<Family>Sub.cs`, generated by
  `tools/refactor/zone_subs.py` from the committed `Tests/Data/client-subs-695.tsv` and `packet_ids_695.tsv`;
  `ZoneFamilies.cs`, the only place for a family's sub width, header extras and stats name (since step W3.4 also
  for the opcode codec: PlayerUpdate's entry, `WidensEnumSub`, is what makes the codec write and read a PlayerUpdate
  enum value as the u32-sub header; `OpcodeCodecTests` checks all its enum values against it both ways);
  `[ZoneMessage(ZoneBase, sub, Direction)]` beside the legacy `[ZoneMessage(opcode)]`; bare `[ZoneMessageHandler]`
  (bound by the model's type); `[ZoneFamily]`, `[ZoneSubMap]`, `[ZoneSubFallback]`, `SubMessage`;
  `ZoneMessageRegistry` (one table per direction, plus the legacy tables `ZoneMessageManager` uses);
  `ZoneDispatcher<TSession>`, which `WorldSession.Receive` asks first: a family without new-form models or a
  `[ZoneFamily]` class goes on to the legacy path unchanged. `Tests/Packets/ZoneRegistryTests` lists the two families
  whose enum values hold fewer sub bytes than the family (TerrainCell, AreaDefinition: 2 of 4), and every base of a
  legacy value that has no family entry, with its reason (server-to-server or not a 0.695 client value).
  Thirteen server-to-client families neither client table lists (ZoneDoneSendingInitialData 0x11, Grief 0xC0 and,
  since the Phase 5 Bases step, eleven more such as ClientServerShuttingDown 0x4C and AdminGuild 0x84) are added by
  `zone_subs.py` (`EXTRA_FAMILIES`), outside the sweep table, with the widths the 0.695 client's own readers take.
- **W0.5 (helpers and send API):** `Protocol/IO/PacketIO.cs` (explicit widths, checked list counts, records, lenient
  `TryRead…`), `ZoneMessage` (`Truncated`, `Source`), `ZonePacket.Of` (serialize once), `session.Send`,
  `sessions.SendToAll`, `RawZoneMessage`, `ZoneWire.Encode`.
- **W0.6 (parser):** `LandmarkEmulator.Parser/ZoneDecoding.cs` decodes through the registry by direction; the parser no
  longer uses the world's message table for zone packets. Its verbs are one table (`Parser.Verbs.cs`), where the
  definitions verbs of step S3 go.
- **W0.7 (the pilot families, in the core chain):** ShowSystemMessage 0x69 (S→C, no sub) and Ignore 0x72 (S→C, u8 sub,
  with its request Command 0x1E sub 0x20, the first client packet the new-form dispatcher takes) moved onto their models
  end to end, in the world and the social service. `docs/packets/recipe.md` is the per-family
  recipe every lane repeats, with these commits as the worked example: commit A records the family's send-site goldens
  (`Golden/Packets/<Family>/`, tests only), commit B adds the models and handlers and deletes the hand-written layouts
  (the handler-table golden failed on it, and only it), commit B' re-recorded the handler table (tests only); since the
  pre-Phase-4 fixups commit B records the family's handler-table files itself (`tools/refactor/known-red-commits.txt`
  lists the pilots' two B commits). What it
  added to the core so the lanes need not: a new-form packet keeps its legacy opcode as its name (`ZonePacket.Opcode`,
  for the send path's checks and logs); `DispatchNewForm` logs the legacy path's debug line, so the sweep's log counts
  stay; a packet shorter than its family's header stays on the legacy path while the family has no `[ZoneFamily]`
  class (so a family that moves in part, Command 0x1E, keeps every other sub exactly where it was);
  `ZoneMessage.TryRead<T>` for a service that reads a forwarded body; `SocialHub.SendTo(character, model)`; and in the
  tests `FakeWorld.Feed` and `Outgoing` know the new forms (`Outgoing` shows a moved packet as the legacy send queued
  it). The one accepted difference: with the social service remote, an IgnoreRequest body that does not read is
  dropped by the zone instead of by the service (the client gets nothing either way).
- **W0.8 (the lane tables, in the core chain):** `tools/refactor/lanes.tsv`, `packet-owners.tsv` and `lane_check.py`
  (with `--self-test`), written first by `tools/refactor/lane_owners.py` (above, "The lanes"). The packet owners
  come from the lane table above, then from the code that names each sub (the opcode enum value, the generated sub
  constants, the models and their users, sub constants and case labels of a single-family file, comments naming
  `<Family> 0xNN`): a sub another lane's system sends or reads is that lane's (Claims 0x41 SubmitContestEntry L8,
  0x61 UpdatePropLimits L3; the PlayerUpdate prop subs L3, the revive subs L9), Command 0x1E is L13's except
  ConfirmFriend 0x13 / 0x14 and IgnoreRequest 0x20 (L1a). `raw-packet-sites.txt` is grouped by lane since this step
  (the totals per kind did not change); `Lanes.cs` reads the list instead of its folder rules.

## Working on top of it

The refactor moves almost every file, so a branch made before it will conflict on merge. Moves are kept apart from
content changes (step 2 only moves files and changes `namespace` lines), so `git merge` with rename detection
(`-X find-renames`) carries most older changes over by itself.
