# tools/refactor

Tools of the server rework ("Rewrite Part 1": structure only, no behaviour change). They are committed so every
step can be re-run after a sync merge. Each tool's own header has the full detail; this page says what each one is
for and how to run it. No tool here needs a machine-specific path: everything is relative to the repository or set
through an environment variable.

## buildq.sh

The single build / test queue. Only one `dotnet build` or test run uses the PC at a time, across all worktrees and
agents; everyone else waits inside the script.

```bash
tools/refactor/buildq.sh build                       # Release, no PDBs, deterministic (byte-comparable output)
tools/refactor/buildq.sh build --artifacts ../out/M1b  # the same into its own folder (dotnet --artifacts-path)
tools/refactor/buildq.sh debug                       # plain Debug build of LandmarkEmulator.sln
tools/refactor/buildq.sh test                        # Debug build of the tests + the console test runner
tools/refactor/buildq.sh all                         # debug, then test, in one queue slot
tools/refactor/buildq.sh tool IlCompare --self-test  # Release build of a tool here, then run it (exit code passed through)
tools/refactor/buildq.sh tool SplitPartial map.json --dry-run
tools/refactor/buildq.sh selftest                    # the lock handling's own checks (no lock taken, no dotnet)
```

- **Queue:** a lock directory made with `mkdir` (atomic). Its `owner` file records name, a unique token, pid, Windows
  pid, worktree, command and start time. A run removes the lock at the end **only if the owner file still carries its
  own token** (if the lock was taken over meanwhile, it belongs to someone else now and is left alone, with a warning).
  The token is made before the `mkdir` and the owner file written right after it; a run stopped in between (owner file
  missing, or without its token line yet) still removes its own lock on the way out.
- **Fairness** (Phase 4 core step 2): a waiting run takes a ticket in `<lock>.queue/` (named by arrival time, holding
  its pid) and tries the lock only while no older ticket of a live run is there, so waiters are served in arrival order
  whatever their poll interval. A ticket of a run that is gone is removed by the next waiter; one whose own ticket
  vanished takes a new one. The lock and its take-over rules are unchanged (a run of an older copy of the script, with
  no ticket, still queues safely, without the order).
- **Stale locks:** a lock is taken over only when its owner pid is gone **and** it is older than 2 hours
  (`LMEMU_BUILDQ_STALE`, seconds). The take-over renames the directory aside first (atomic, so two waiting runs cannot
  both take it), then checks the owner again: only the very owner that was judged stale (same token; same text for a
  hand-made lock without one) is deleted. A fresh lock that replaced it in between is moved back untouched; if even
  that is impossible (a third run created the lock meanwhile), it is left aside under `<lock>.stale.*`, never deleted,
  and a loud warning names it.
- **Exports:** a copy without `.git` (an export folder) does not sit next to the worktrees, so its default lock would
  be a private one. The script warns loudly in that case unless `LMEMU_BUILDQ_LOCK` is set; set it to the shared lock.
- **`tool <IlCompare|SplitPartial> [args]`:** builds `tools/refactor/<tool>/<tool>.csproj` (Release, not part of the
  solution) inside the queue, runs it from the repository root with the arguments, shows its whole output and returns
  its exit code (2 when the tool itself does not build).
- **`selftest`:** simulates the edge cases on a scratch lock directory (under `LMEMU_TMP` when set) with dummy owner
  files: free queue, release of a lock that is no longer ours, stale take-over (with and without a token), young and
  live locks that must not be taken, the two take-over races (a fresh lock appears before the rename; a third one after
  it), an owner that changed before the take-over, a run stopped between its `mkdir` and the owner write (its lock is
  removed; one that carries another token is not), the tickets (an older live waiter keeps a free queue; a dead
  one's ticket is removed; a younger waiter does not block; a vanished ticket is taken again), and the export warning.
  Prints `N passed, 0 failed`.
- **Incremental builds** (Phase 4 core step 3): MSBuild does not run the compiler for a project that is up to date, so
  that project's warnings are missing from the count. After each build step the summary says so:
  `debug ok in 7s, 40 warning(s) (incremental: 2 of 26 projects compiled, ...)`, counted from the intermediate
  assemblies (`obj/<configuration>/`, or `<artifacts>/obj/<project>/release/`) written during the step. A "no new
  warnings" proof compares full counts: `buildq.sh build --artifacts <new folder>` compiles every project (47 warnings
  and 7 distinct code warnings at Phase 4 core step 3); without the note the count is complete.
- **Always** ends with `dotnet build-server shutdown`, then frees the queue, on success, failure or Ctrl+C. A run
  stopped while still waiting does not shut the servers down (they belong to the current holder).
- **Output:** the full log goes to the log folder. The terminal gets one line per step (ok / FAILED, seconds,
  distinct warnings, errors), the error lines, the runner's `Tests: N total, N passed, N failed, N skipped` line and
  every `[FAIL]` / `[SKIP]` line. Exit code 0 = everything passed, 1 = a build or test failed (`tool`: the tool's own
  exit code), 2 = usage error.
- **Environment:**

  | Variable | Default | Meaning |
  |---|---|---|
  | `LMEMU_BUILDQ_LOCK` | `<parent of the repo>/.buildq-lock` | the lock directory (shared by all worktrees next to each other) |
  | `LMEMU_BUILDQ_LOGS` | `<parent of the repo>/.buildq-logs` | logs, `<worktree folder>-<YYYYmmdd-HHMMSS>.log` |
  | `LMEMU_TMP` | unset (TEMP / TMP unchanged) | exported as `TEMP` and `TMP` (Windows form under Git Bash): keeps dotnet's temp files off a full system disk |
  | `LMEMU_BUILDQ_POLL` | `15` | seconds between lock checks while waiting |
  | `LMEMU_BUILDQ_STALE` | `7200` | age in seconds before a dead owner's lock may be taken over |
  | `LMEMU_BUILDQ_NAME` | worktree folder name | name written into the owner file |

- Works from Git Bash on Windows (uses `cygpath` there) and from bash on Linux.

## global_usings.py

The global-usings pass of the earlier refactor (`docs/refactor-plan.md` step 3 (a), commit `3edb5d5a`), as a tool.

The rule, per project:

1. Its `GlobalUsings.cs` holds every module namespace (WorldServer and Tests:
   `LandmarkEmulator.WorldServer.Game.<Folder>` for each module folder) and every namespace that 3 or more of the
   project's files import with a plain `using X;`, except a short exclusion list in the script (Tests keeps
   `LandmarkEmulator.WebAPI` per file: its `AccountRules` would clash with LandmarkLocal's; and, since step H7b,
   `Newtonsoft.Json`: its `JsonIgnore` would clash with System.Text.Json's).
2. A per-file `using X;` that is already global (in `GlobalUsings.cs`, the SDK's implicit usings, or a csproj
   `<Using Include>`) is removed; a using block that disappears takes its blank line with it.
3. Never touched: `using static`, aliases (unless `GlobalUsings.cs` has the very same alias), usings inside a
   namespace block or after a `#if`, and `using` statements in code. Files keep their BOM, line endings and bytes.

```bash
python tools/refactor/global_usings.py --check            # report; exit 1 if anything would change
python tools/refactor/global_usings.py --check --verbose  # ... with every file and using line
python tools/refactor/global_usings.py --apply            # make the changes
python tools/refactor/global_usings.py --check --project LandmarkEmulator.Tests   # one project (repeatable)
```

After `--apply`, prove nothing changed: `buildq.sh build --artifacts <new>` and compare every assembly byte for
byte with the previous step's build. Removing a duplicate using cannot change the program, but a new global
namespace can make a name ambiguous (build error) or bring in an extension method that wins overload resolution
(silent), so the byte compare is the check.

Checked against history: run on the tree before `3edb5d5a` (with the `GlobalUsings.cs` files that existed then),
`--apply` reproduces that commit's files exactly, apart from three hand edits of that commit (a header comment, a
redundant `global using System.IO;` in LaunchPad, which its implicit usings already give) and one per-file
duplicate of a csproj `<Using Include>` that the old pass left in `LaunchPad/Game.cs`. A second `--check` after
`--apply` reports nothing.

## module_map

`tools/refactor/module_map.json`: which module owns each `.cs` file under `LandmarkEmulator.WorldServer/Game` and
`LandmarkEmulator.WorldServer/Network`. Module = the folder under `Game/` (`Game` for the shared helpers at the
`Game/` root, such as `Geometry.cs`), `Network` for every file under `Network/`. Lane checks and split maps read it
instead of guessing ownership from paths.

```bash
python tools/refactor/module_map.py            # (re)write module_map.json from the tree
python tools/refactor/module_map.py --check    # exit 1 and list the files whose module changed
python tools/refactor/module_map.py --stdout   # print instead of writing
```

The JSON has `modules` (module -> file count) and `files` (repo-relative path -> module), sorted, LF line endings,
so a re-run on an unchanged tree changes nothing. Re-run it after any step that adds, moves or deletes files there
(e.g. `Game/Content` in M1).

## zone_subs.py

Generates the zone family bases and the sub-opcode constants of `LandmarkEmulator.Protocol` (step W0.4):
`Zone/ZoneBase.cs` (one `ZoneBase` member per family of `LandmarkEmulator.Tests/Data/client-subs-695.tsv`) and
`Zone/Subs/<Family>Sub.cs` (one `const uint` per sub of `LandmarkEmulator.Tests/Data/packet_ids_695.tsv`, the
client's packet-id tables). Names: the family from the server's enum name of its base (else the client's base name),
without `Base`; a sub from the client's packet name without its `c<Family>PacketId` prefix (and a `Group::`
prefix); a repeated name gets its number appended. The generated files are committed and never edited by hand; the
widths and stats names live in the hand-kept `Zone/ZoneFamilies.cs`. `Tests/Packets/ZoneRegistryTests` checks the
constants against the id table.

```bash
python tools/refactor/zone_subs.py           # write the files
python tools/refactor/zone_subs.py --check   # exit 1 and list the files that would change
```

## player_facade.py

Generates the `Player` facade of step P2 (`LandmarkEmulator.WorldServer/Game/Entities/Player.cs` and
`Player.<Section>.cs`) from the member list `tools/refactor/player_facade.txt`. The list names every public / internal
instance member of `WorldSession` once: under the Player file that forwards it (the file its real code moves to in
step P3), or under `[session-only]` with the reason it stays on the session (transport, gateway entry points, test
seams). Each forwarder copies the session member's signature from `Network/WorldSession*.cs` (access, type, parameters
with their defaults; a private setter left out) and forwards to `Session`. The script stops when the list misses a
session member, names one the session lacks, or names one twice. `Player.cs` also gets the class itself: `Session`, the
internal constructor (only `WorldSession`'s constructor makes a Player), the `IEntity` / `ISpawnable` members and the
two temporary implicit conversions (removed in step P6). `Tests/Rules/PlayerFacadeTests` checks the same rules by
reflection, reads the `[session-only]` list from the file, checks that the twins act on the player's own session, and
(since step P6) that neither type converts to the other.

```bash
python tools/refactor/player_facade.py           # write the files
python tools/refactor/player_facade.py --check   # exit 1 and list the files that would change
```

The generated files are the state of step P2. From step P3 on, the members' real code moved into them by hand (the
session forwarded each moved member back, in `Network/WorldSession.Forwarders.cs`, until step P6 deleted that file):
the script refuses to write (`Player.cs` no longer starts with its generated header), so it cannot overwrite moved code,
and `--check` prints "nothing to do" and exits 0 (Phase 6), so a script that runs every tool's check can include it.
The list stays for the test, with one more section from step P3a on: `[player-only]`, the Player's own members that
are no twins (its `Session`, `Guid`, `Kind`, what the session calls on its player, and since step P6 every member steps
P3a-P3f moved in, each line naming its step); the test allows exactly those. The twins left are the connection facts
and sending (`[Player]`) and `OnReattach` (`[Lifecycle]`).

## player_sweep.py

The Player sweep of step P5: the per-module type swap `WorldSession` -> `Player` in game code (written and
self-tested in step P4; the module lanes run it on their own files). Its tables are `tools/refactor/player_sweep.txt`:
`[twins]` (the Player twins with their own name, `PlayerManager.InZone` -> `InZonePlayers` and the others, and whether
the twin was still a forwarder or held the code already; empty since step P6, which renamed every twin back) and
`[statics]` (the new home of each static member `WorldSession` had, e.g. `RemoteFrameOffset` ->
`WorldFrame.RemoteOffset`). `Tests/Rules/PlayerTwinTests` checks the tables against the code. After step P6 the sweep
is for code merged in from the 0.695 branch (sync C): it swaps the types and the statics; the merged code then calls
the Player-typed APIs under their old names.

```bash
python tools/refactor/player_sweep.py --module Combat             # dry run: counts per file and the review list
python tools/refactor/player_sweep.py --module Combat --apply     # write the files (BOM and line endings kept)
python tools/refactor/player_sweep.py --check Game/Combat         # exit 1 when anything would still change
python tools/refactor/player_sweep.py --self-test                 # the rules on built-in samples: N passed, 0 failed
```

- **Changes, in code only** (comments, strings and character literals stay; the holes of interpolated strings are
  code; `cref="..."` in doc comments follows the code): `WorldSession` -> `Player` wherever the type is named
  (a namespace-qualified name loses its namespace); `WorldSession.<static>` -> its home; the calls of the renamed
  twins (qualified everywhere; in the twin's own class also the unqualified uses and the declaration).
- **Twins and bridges** (steps P4-P5; step P6 deleted every bridge and the `PlayerBridges` conversions, and none is
  left in the code): a `// TWIN (P5)` line was a Player-typed forwarder that step P4 put next to a collection API;
  the sweep of its own class mirrored it into the `// BRIDGE (P6)` of that API (types, the `PlayerBridges` conversions
  and a renamed twin's two names swap), while the API itself became Player-typed. A `// BRIDGE (P6)` line is never
  changed. A marker counts only after code on the same line.
- **Left alone and listed:** `new WorldSession(`, `typeof(WorldSession)`, `nameof(WorldSession...)`, a static without a
  home. **Listed for review** (in the changed files): `ReferenceEquals` / `Equals`, `object` on a line that names
  `Player`, a method group cast to a Player delegate (another module's method may still take a session: use an
  explicitly typed lambda), string interpolation of a Player variable.
- **Refused:** anything outside `LandmarkEmulator.WorldServer/Game/`, and `Game/Entities/` (the Player itself, swept by
  hand in step P6). Handlers keep `WorldSession` and hand the game `session.Player`.
- **The rest is compile-error driven:** build, fix what the compiler lists in the module's own files (a session-only
  member: `session.Session.X`; a session handed in from `Network/`: `x.Player`; a Player handed to a session-typed
  `Network/` API: `player.Session`), build again. Since step P6 there is no conversion between the two types, so
  `(Player)x` no longer compiles: name the hop.
- **After the build: the tests that reach the module by reflection.** The compiler does not see a test that names a
  private member as a string, and the sweep retypes exactly those members (a `List<WorldSession>` field, a
  `Dictionary<WorldSession, T>` key, a session parameter) to Player. Such a test breaks only when it runs, or not at
  all: a non-generic `IDictionary.Contains` / `Remove` probed with the other type just misses, and an
  `Assert.False(map.Contains(s))` keeps passing. The tests use helpers that work with both types (pre-Phase-4 step,
  `LandmarkEmulator.Tests/Support/FakeWorld.cs`): `PlayerManager.PlayersForTests` for the players list,
  `Private.Keyed(typeof(X), "field")` for a session- or Player-keyed dictionary or set (the key is converted to the
  collection's key type), `Private.Call` (converts a session argument to its Player and back) and `Private.As(type,
  value)` for a reflection setter. After a sweep check:
  1. the full test run passes (0 failed), not only the module's own tests: the reflection sits in other lanes' tests;
  2. `TestSeamTests.Tests_ReachSessionOrPlayerTypedPrivates_OnlyThroughTheSweepProofHelpers` passes: it fails on any
     `Private.Field(typeof(X), "f")` or `typeof(X).GetField / GetProperty / GetMethod("f")` whose member holds or takes
     a WorldSession or a Player, before and after the sweep alike;
  3. what that check cannot see is a nested type reached through a `Type` variable (`Private.Nested`, then
     `GetField("Session")`), a cast of a reflected value to a session type (`(WorldSession)x`, `List<WorldSession>`),
     and source-text tests that quote swept code (`Repo.ReadAll(...)` with `WorldSession` in the pattern): grep the
     tests for the module's class names next to `Private.Nested`, `GetValue`, `SetValue` and `Repo.Read`, and make
     them type-neutral (`Private.As`, `Private.Keyed`, a pattern without the type); a test file of another lane
     (`lanes.tsv`) is not the sweeping lane's to edit: report it to the orchestrator;
  4. no test was changed to pass by weakening it: a reflection hazard is fixed in the helper, not in the assertion.

## il_hop.py

The IL proof of the Player moves (steps P3a-P3f): compares two IlCompare dumps of the world server "modulo the
Session hop". A body that moved from `WorldSession` into the `Player` is the same code reaching the session's state
through `Session` (or the implicit conversion of `this`), and the session's code that has not moved yet reaches the
moved state through `Player`; IlCompare reports each such method as changed. The script normalises both dumps so
exactly those differences vanish: the two type names become one, the hop instructions (`get_Session`, `get_Player`,
`op_Implicit`) are dropped and branch targets / exception regions re-counted around them, `call` and `callvirt` of
the two types' members are the same, and with `--alias Prop=field` a property reads and writes as the field it wraps
(`Character=currentCharacter`). Method flags (access: moved state that is internal for a few steps) are listed apart.
Each base method is paired with the new method of the same normalised key: when both types have one (the moved body
and its forwarder), the one that matches is the body and the other is listed as a forwarder. Every other type must be
unchanged entry for entry.

```bash
tools/refactor/buildq.sh tool IlCompare <before>/LandmarkEmulator.WorldServer.dll --dump --report <before>.dump
tools/refactor/buildq.sh tool IlCompare <after>/LandmarkEmulator.WorldServer.dll --dump --report <after>.dump
python tools/refactor/il_hop.py <before>.dump <after>.dump --alias Character=currentCharacter --report hop.md
```

Exit code 0 when nothing differs but the hop (the report still lists the forwarders, the entries only on one side,
e.g. new forwarders and the type shapes, and the flag changes, for a reader to check), 1 when a method body or another
type differs, 2 on bad arguments.

## il_moves.py

The IL proof of the handler splits (step H3a, and any later step that splits or merges classes): compares two
IlCompare dumps of the world server "modulo the types that were split or merged". A method that moved from
`MiscHandler` into `ZoneInHandler` keeps its body, but IlCompare pairs methods by their declaring type, so it reports
the method as removed and added, and every caller of a moved member as changed. Each `--types` group (the old types
and the new ones, full names) becomes one placeholder in every header and operand of both dumps; entries are then
paired by their normalised header and every paired body must be identical. The report lists each move (old type ->
new type). The keys several entries share after the normalisation (the types' shapes, their member order, the static
and instance constructors with their field initialisers, the closure caches) cannot be paired one to one: they are
printed, both sides, for a reader to check (for H3a: the old `MiscHandler` static constructor equals the new
`AbilityHandler` one, the others only make the class's logger).

```bash
tools/refactor/buildq.sh tool IlCompare <before>/LandmarkEmulator.WorldServer.dll --dump --report <before>.dump
tools/refactor/buildq.sh tool IlCompare <after>/LandmarkEmulator.WorldServer.dll --dump --report <after>.dump
python tools/refactor/il_moves.py <before>.dump <after>.dump --types Ns.OldA,Ns.OldB,Ns.NewA,Ns.NewB --report moves.md
```

Exit code 0 when every paired body is identical and no key is on one side only (the shared keys are still listed for
review), 1 otherwise, 2 on bad arguments. A key on one side only that a split explains (a non-static class's default
instance constructor, gone with a `static class`) is named in the step's commit.

A body that moves into another class under another name or signature (step H3b: a handler's body into a game system,
the handler left as a one-line forwarder) is paired with `--rename OLD=NEW`: the literal text OLD becomes NEW
everywhere in the base dump (headers and operands, longest first, one pass) before the comparison, so the old body
meets its new home and the old callers meet the new calls (rename the closure classes and caches of a renamed method
too: `Type/<>c__DisplayClass@Old_0`, `Type/<>c::<>9__@Old_1`). For a renamed entry only the code is compared; its
`flags`, `param` and `attr` lines are listed apart (the handler attribute stays on the forwarder, an unused model
parameter may go). A key only in new that is the original header of a renamed entry is the forwarder left behind,
listed with its body. `--any-logger` makes every class's `log` field one name (the static constructors still show
each class's own `GetCurrentClassLogger()`), and `--review REGEX` lists the matching entries that differ or are new
(the classes' shapes and member order, a new class's static constructor) instead of failing on them:

```bash
python tools/refactor/il_moves.py <before>.dump <after>.dump --any-logger \
  --rename "Ns.Handlers.TargetHandler::HandleTarget(=Ns.Game.Combat.Targeting::Handle(" \
  --review '::<type>$' --review '::<order>$' --review '::\.cctor\(\)' --report moves.md
```

## split_devcommands.py

The M3.8 split of the dev commands: the one `switch` inside `DevCommands.Run`
(`LandmarkEmulator.WorldServer/Game/Operations/DevCommands.cs`) becomes one partial file per command group,
`DevCommands.<Group>.cs`, each with `private static Outcome Run<Group>(...)` and its own switch ending in
`default: return Outcome.NotMine;`. The groups and their order are the wiki's command pages (`tools/wiki_reference.py`
`GROUPS`, a command's group from `DEV_GROUP`; a command it does not name goes to Debug, as the wiki lists it). `Run`
keeps the line parsing, `@Name`, the usage check, the client-code targets and the `try` / `catch`, and calls
`RunGroups`, which asks the groups in that order; `NotMine` from all of them is the old default reply. SplitPartial
cannot do this (it moves whole members, and here the cases of one method move), so it has its own script.

```bash
python tools/refactor/split_devcommands.py --check   # the plan (groups, sections, rewritten continue lines); writes nothing
python tools/refactor/split_devcommands.py --apply   # writes the group files and the new DevCommands.cs
```

A case moves as text: 8 columns to the left, its comments with it, in source order inside its group. The only rewrite
is a `continue;` of the case itself (not inside a loop of the case), which becomes `return Outcome.SkipLine;` (Run then
skips the "Dev command run" log line, as `continue` did). The group methods' parameters carry the names of Run's
locals, so no body is renamed. It refuses when a group file exists, when one section's labels belong to two groups, or
when the switch is not where it expects it. A case that used a local an earlier case declared (the old switch's
sections shared one scope) would no longer compile; declare it in its own case (none did when the split was made).
Now that the split is done (no switch left, every group file there), `--check` prints "nothing to do" and exits 0
(Phase 6) and `--apply` refuses.

Proof of the split (M3.8): the dev-command golden (`LandmarkEmulator.Tests/Golden/DevCommands`, recorded on the
unchanged code) is unchanged, the wiki regenerates identical except its "generated from" file list, and IlCompare shows
only `Run` and the new members changed.

## Lane ownership: lanes.tsv, packet-owners.tsv, lane_check.py, lane_owners.py

The module lanes of Phase 4 work in parallel, so every file has exactly one owner and every zone packet one owner
lane (step W0.8, `docs/refactor-plan.md` "The lanes"). Lanes never edit the two tables; the orchestrator does.

- **`lanes.tsv`**: one row `<path>\t<lane>` per tracked file, product **and** test files (about 2,650 at W0.8). Lanes are
  `L1a` .. `L12`, `L13` (Command 0x1E, Phase 5), `TrackD`, and `core` for the files no lane edits: the shared protocol
  tables (`ZoneMessageOpcode.cs`, `ZoneFamilies.cs`, `ZoneBase.cs`, `Subs/`), `GlobalUsings.cs`, the `.sln` and
  csproj files, `WorldSession*.cs`, `Player*.cs` (and the rest of `Game/Entities`), `data/definitions/manifest.json`,
  the other projects' hosts, tools, docs and wiki. Rows ending in `/` are folder rules: the lanes (comma-separated,
  `*` = every lane) that may add new files there (the family folders `Protocol/Zone/Messages/<Family>/` and
  `Tests/Golden/Packets/<Family>/` of the lanes that own the family's rows, `Network/Handlers/<Module>/`, the S6
  definition folders, `docs/packets/`, `notes/`). The tests read the table too: `Tests/Architecture/Lanes.cs`, which
  the ratchets group by (`raw-packet-sites.txt`, `raw-packet-allowlist.txt`, `raw-entry-points.txt`,
  `raw-entry-allowlist.txt`, `client-coverage.txt` and `definition-text-allowlist.txt` have one block per lane, `core`
  included),
  with the same folder fallback for a file the table does not list yet: the same-stem sibling, else the folder's
  most common lane, else (a folder without listed files, Phase 4 core step 3) a folder row for exactly that folder
  naming one lane, else the parent folder's (`lane_check.py`'s `lane_of` has the same rule). So a brand-new family
  folder's `README.md` (`Golden/Packets/<Family>/`, `Protocol/Zone/Messages/<Family>/`) belongs to the lane its folder
  row names from the start, for `GoldenFolderTests` and the index parts, without a `README.<lane>.md` (the orchestrator
  adds the folder row before the lane starts; a row naming several lanes still falls back to the parent).
- **`packet-owners.tsv`**: one row per zone `(base, sub, direction)`: every row of the 0.695 sub table
  (`Tests/Data/client-subs-695.tsv`, "both" as two rows) plus the subs only the server names, and one family row
  (sub `*`) per family, with the owner and every product file that sends, reads or names it. The owner writes the
  model and the handler; another lane converts its own sites once the model exists, or the Phase 5 sweep W3.1 does.
  `core` = no Phase 4 lane (SendSelf, the login burst W3.2, movement W3.3, families the server never touches).
  `Tests/Architecture/LanesTests` fails when a new-form model's packet has no row **with the model's own direction**
  (`C>S` for `ToServer`, `S>C` for `ToClient`, `-` for a `Both` model only; since Phase 4 core step 3 a `-` row is no
  wildcard: the client tables' rows of unknown direction are `-` until a model fixes them, and the commit that adds a
  one-way model at such a sub sets the row's direction, in the main table by the orchestrator or in the lane's own
  `packet-owners.d` file when the row is the lane's). A sub both sides send with their own layouts has two rows, `C>S`
  and `S>C`, so a `ToServer` and a `ToClient` model can both sit there (Phase 5 core step 4: Ability 0x27 sub 0x1
  AbilityCastAttempt, L9; a `Both` model there would need a `-` row from the orchestrator). The same step set Command
  0x1E subs 0x430 GotoWapointRequest and 0x4EA SpawnProp to `C>S` in the main table (the client sends them; L13's
  duplicate rows left `packet-owners.d/L13.tsv`) and added Inventory 0x2D sub 0x18 `S>C` for L5 (sent at
  `Game/Sessions/ZoneIn.cs`; no `Tests/Data/server-subs/L5.tsv` row is needed, and one would be refused: the client's
  packet-id table does not list base 0x2D). Phase 5 core step 5 set 0x10 to `C>S`, 0xC3 sub 0x0 to `-` (a Both model),
  0xCB subs 0x2 / 0x3 to `S>C` and 0xDD sub 0x4 to `C>S`, folding the L10 / L12 rows in.
- **`packet-owners.d/<lane>.tsv`** (Phase 4 core-unblock): the rows a lane adds itself, same eight columns (copy the
  header of an existing file). The lane creates and edits its own file; nobody else may. Every reader of the main table
  reads these too (`lane_check.py`, `Tests/Architecture/PacketOwners.cs`, so `LanesTests` and the handler-table golden
  see them). Rules, checked by `lane_check.py` (on a lane branch whenever the lane has the file, and by coverage):
  - every row's owner is the file's lane, and no row is a family row (sub `*`; family rows stay in the main table);
  - the lane already owns a row of the row's base: in `packet-owners.tsv`, or in its own file at the merge base;
  - one owner per `(base, sub, direction)` across the main table and every lane file, and one lane per `(base, sub)`
    whatever the direction (the handler-table golden slices a family by `(base, sub)`);
  - every path in the `files` column is tracked at the branch head: a commit that deletes or moves a named file takes
    it out of (or renames it in) the column in the same commit.

  Use: add the row to `tools/refactor/packet-owners.d/<lane>.tsv` in the commit B that adds the model (or before it),
  run `python tools/refactor/lane_check.py --lane <lane> --base rewrite`, then `buildq.sh all`
  (`LanesTests.EveryNewFormModel_HasAnOwnerRow` must pass). The orchestrator never folds the rows into the main table
  during Phase 4; `--record` gives the lane file its `lanes.tsv` row at the merge like any added file.
- **`lane-exceptions.tsv`** (pre-Phase-4 fixups): `<lane>\t<path>\t<reason>` rows that lend core files to one lane.
  A file row lets the lane change, move or delete that tracked core file; a folder row (trailing `/`) lets it add
  files there (the folder need not exist yet). A lane that runs alone (`LENDS_LANE_FILES` in `lane_check.py`) may
  also be lent other lanes' files (Phase 4 core step 3). Every other lane is refused a lent path (reserved), even
  where `lanes.tsv` or a folder rule would let it add there. Coverage checks that a file row names a tracked file, a
  core file unless the row's lane is in `LENDS_LANE_FILES`. The orchestrator adds a block before the step that needs
  it and removes it after the step merges. Phase 5 core step 4 removed the last two: Track D's (39 rows: the
  definitions library's store and settings, the world and character contexts, migrations, snapshots and adoption, their
  tests and goldens, the generated wiki pages) and L13's (35 rows: every file outside `CommandHandler.cs` that read or
  sent Command 0x1E subs), and emptied `LENDS_LANE_FILES`. The file now holds only its header: **no path is lent, so
  every file is its `lanes.tsv` lane's again** (wave D lanes edit their own `Friends.cs`, `DevCommands.*`,
  `Emotes.cs` ... as usual).
- **`lane_check.py`**:

  ```bash
  python tools/refactor/lane_check.py                          # coverage + the per-lane table
  python tools/refactor/lane_check.py --stats [--markdown]     # only the per-lane table (as Markdown)
  python tools/refactor/lane_check.py --lane L5 --base rewrite # a lane branch: exit 1 and list every violation
  python tools/refactor/lane_check.py --lane L5 --base rewrite~1 --head rw/L5 --record [--write]  # after a merge
  python tools/refactor/lane_check.py --self-test              # 133 cases on a scratch repository (under LMEMU_TMP)
  ```

  - **The per-lane table** (`--stats`, also printed after the coverage check), for scheduling the lanes: per lane its
    product files (outside `LandmarkEmulator.Tests/`) and test files (inside), each with the C# share and the text
    lines; its `packet-owners.tsv` family rows, the families it owns any row of, and its sub rows; its raw sites (the
    sum of its block in `raw-packet-sites.txt` and `raw-packet-allowlist.txt`) and raw entries (its block in
    `raw-entry-points.txt` plus its lines in `raw-entry-allowlist.txt`; since step H7b every site and entry left is on
    the allow-lists); its `lane-exceptions.tsv` rows; and a total row.
  - **Coverage** (the default): every tracked file has exactly one row, no row names a missing file, every path is
    repository-relative, every lane name is known, every packet row is unique and has its family row, every lane's
    `packet-owners.d` file keeps its rules, every
    `handler-locations.txt` line names its file's lane. It passes on `rewrite`.
  - **A lane branch** (tables read at the merge base, so a branch cannot change them): every changed, deleted or
    moved-away file must be the lane's; every added or moved-to file must be in a folder the lane owns a file in (or
    a new folder below one), in a folder rule naming it, or be `notes/<lane>.md` / `Tests/Support/FakeWorld.<lane>.cs` /
    `WorldServer/Game/Content/Defs.<lane>.cs` (the lane's part of the `Defs` facade for its S6 kinds) /
    `data/definitions/pending/<lane>.txt` (its new definition kinds until Phase 5 regenerates the manifest); another
    lane's file of these names never;
    a core-kind file (`GlobalUsings.cs`, a csproj, `Subs/`, `WorldSession*`, `Player*`, `tools/refactor/`) never,
    except the paths named for the lane (`LANE_NAMED`: `tools/refactor/packet-owners.d/<lane>.tsv`,
    `Tests/Definitions/StaticTableGoldenTests.<lane>.cs`, `Tests/Data/ClientTables/<lane>/`,
    `Definitions/ClientTables/<lane>/`), which only that lane may add or change. In
    the shared block files only the lane's own lines may change: the first word of a ratchet allow-list line. Header
    lines are the orchestrator's. A lane in `LENDS_LANE_FILES` (one that runs alone and converts other lanes' sites;
    none at the moment) may also lower or remove another lane's line (the same `<lane> <kind>` with a lower count, or
    the line gone), never raise, add or respell one (Phase 5 core step 4; the L13 merge accepted 41 such lines by
    hand). **Sub-sweep goldens** (`Golden/Sweep/[Admin/]0x<base>-<Family>.txt`, Phase 5 core step 4): one file per
    family with one owner in `lanes.tsv`, but its cases are per sub, so a lane that owns a sub of the family in the
    packet-owner tables (main table or a `packet-owners.d` file, at the merge base, any direction) may change, add or
    remove that sub's cases (a case line `0x43 empty: ...` with the packet lines under it) in the file even when another
    lane (or core) owns it; the header and every other case must stay as they are, in the same order
    (`check_sweep`). Wave D uses it where a model of a sub moves rows of another lane's family file: Claims 0x41
    SubmitContestEntry (L8) and 0x43 SetAdvetureMode (L6) in L2's `0x00F9-ClaimsBase.txt`. The handler-table golden is one file per family and lane slice
    (`Golden/Handlers/0x<base>-<Family>[-<lane>].txt`, each with one owner row; until the pre-Phase-4 fixups it was one
    block file checked line by line): a lane may add one only under its own name (the lane in the name, or without one
    the family row's owner in `packet-owners.tsv`), and any lane may add such a file (folder rule `*`). In another
    lane's slice a lane may only remove the "message" lines of its own models whose files it deleted in the same range
    (a retirement; `check_retired_lines`, Phase 5 core step 5; docs/packets/recipe.md "Retire"): no other line may
    change, go or be added. The parser
    golden has the same names and rule (`Golden/Parser/0x<base>-<Family>[-<lane>].txt`, one file per family since Phase 4
    core step 2; each file is the lane's that owns the dump's packet, so a lane re-records its own). The rows of
    `lane-exceptions.tsv` (read at the merge base too) come first: the path is the row's lane's, whoever else asks.
  - **`--record`**: the rows a merged lane branch needs (its added files get the lane, moved files keep theirs, and a
    moved file whose new row the branch wrote itself keeps that row, Phase 6,
    deleted files lose their row; a delete and an add of the same file name in the range, which git does not see as
    a rename when the content changed too, count as a move when the name is deleted once and added once, Phase 4
    core step 3, and since Phase 5 core step 4 only when both sides have the same parent folder name or no other file
    at the head has that name: a deleted `README.md` and an unrelated new `README.md` elsewhere stay a delete and an
    add), and (Phase 4 core step 2) the `files` column of `packet-owners.tsv` and of every
    `packet-owners.d/<lane>.tsv`: a path the range deleted is pruned, a moved one renamed (each change is printed),
    and (Phase 5 core step 4) the file rows of `lane-exceptions.tsv` the same way (folder rows stay);
    `--write` updates the tables. Run it on `rewrite` right after the merge, then commit the tables with the merge. The
    column otherwise stays the W0.8 state (new sites are not added).
  - **Uncommitted edits** (Phase 4 core step 2): with `--head HEAD` (the default) a lane branch's check also lists
    every uncommitted change (staged, unstaged or untracked) to a path the lane may not touch, as `WARNING` lines; the
    exit code is that of the committed range only.
  - **Golden files named for a lane** (Phase 4 core step 2, `GOLDEN_LANE_FILE`): anywhere under
    `LandmarkEmulator.Tests/Golden/`, a `README.<lane>.md` (a lane's README in a shared folder, or its part of the
    `Golden/Packets/` index) and a `<lane>-*` golden are only that lane's to add or change; coverage checks that
    `lanes.tsv` gives each to the lane in its name; owning one does not let the lane add other files to the folder. A
    `README.md` in a shared golden folder (a folder row naming several lanes, or a folder holding a lane-named file) is
    the core's: a lane adds its `README.<lane>.md` instead.
- **Files named for a lane** (`LANE_NAMED` in `lane_check.py`, Phase 4 core-unblock): paths only the lane in their
  name may add or change, wherever they are, even under `tools/refactor/`; every other lane is refused them.
  - `tools/refactor/packet-owners.d/<lane>.tsv`: its own packet-owner rows (above).
  - `LandmarkEmulator.Tests/Data/server-subs/<lane>.tsv` (Phase 4 core step 2): its allow-list of real zone subs that
    neither the client's id table nor `client-subs-695.tsv` names, so `ZoneRegistryTests` accepts a new-form model
    there. Columns `base`, `sub`, `dir` (`C>S` / `S>C`), `evidence` (the server's site), header `base\tsub\tdir\tevidence`.
    `lane_check.py` (on the lane branch, and coverage for every file) refuses a malformed row and a row of a base the
    lane owns no row of in the packet-owner tables (the main table, any lane's `packet-owners.d` file at the base, or its
    own at the head); `ZoneRegistryTests.ServerSubs_AreRealSubsOnlyTheirLaneAdds` also refuses a row a client table
    already knows, a duplicate and a row of a family the id table does not list. The folder's `README.md` is core.
  - `LandmarkEmulator.Tests/Packets/ModelRoundTripTests.<lane>.cs` (Phase 4 core step 2): its lists for
    `ModelRoundTripTests`, `<lane>Lenient` (its lenient models) and `<lane>NeedFields` (its models whose default
    instance needs fields set); docs/packets/recipe.md, "Tests and ratchets". L1a .. L8, L11 and L12 have one.
  - `LandmarkEmulator.Tests/Definitions/StaticTableGoldenTests.<lane>.cs`: its part of the S0 table list (steps S0 /
    S6). A partial of `StaticTableGoldenTests` holding `private static readonly Row[] <lane>Rows = { R(typeof(X),
    "field", () => X.FieldForTests), ... };` (for a private table, add the `*ForTests` seam to the class's own
    `*.TestSeams.cs`). Commit A (tests only): the part file, the seams and the goldens, recorded with
    `GOLDEN_RECORD=1 TEST_FILTER=StaticTableGolden tools/refactor/buildq.sh test` (they land in
    `Tests/Golden/Definitions/Tables/<module>/`, a folder the module's lanes may add to: one folder row per module in
    `lanes.tsv` since Phase 4 core step 2, e.g. `Tables/Npc/` L3 and L10). Then one S6 commit per table moves
    it to `data/definitions/`, re-points the seam, and leaves the golden unchanged.
  - `LandmarkEmulator.Tests/Data/ClientTables/<lane>/`: its synthetic client-table fixtures (step S10: the client's
    header shapes, made-up values, never a copy of a client file). The test project copies every `*.txt` under
    `Data/ClientTables/` to its output; a test reads one with `ClientTable<MyRow>.Load(ClientTableFixtures.Folder("<lane>"),
    "MyTable.txt")` (`Tests/Support/ClientTableFixtures.cs`). `core/` holds the core's.
  - `LandmarkEmulator.Definitions/ClientTables/<lane>/`: client-table row types the lane wants in the definitions
    library (namespace `LandmarkEmulator.Definitions`, like every file there). A row type only its own caller reads can
    also stay a nested type next to the caller, as the wave A lanes did.

  The tables `GameTableManager` (`Shared/GameTable`) loads and many files read have one shared, core-owned facade:
  `GameTables` (`Definitions/ClientTables/GameTables.cs`) with `PropDefs`, `Recipes`, `RecipeComponents`,
  `RecipeRecipeComponentMaps`, `CraftingStations`, `CraftingStationRecipeMappings`, `PropRecipeComponentMaps`,
  `InventoryDefinitions`, `BlackList` (BlackListEntries.txt, keyed by row as the old loader did: 1 = the first row; row
  types in `Definitions/ClientTables/GameTables/`, `<File>Row`) and `ComponentsOf`. Each table is a
  `KeyedClientTable<T>` with the old members (`Entries`, `GetEntry`, `RecordCount`, `MaxId`), read once on first use
  from `GameDataPath`; `GameTablesTests` shows old parse = new parse on synthetic tables. A lane moves its callers one
  file at a time (`GameTableManager.Instance.PropDefs.GetEntry(id)` -> `GameTables.PropDefs.GetEntry(id)`, the row type
  `PropDefEntry` -> `PropDefsRow`, the same property names; keep a `?.` where the old line had one).
  - **No tables loaded** (Phase 4 core step 2): while `GameTableManager`'s table of a file is null (not initialised:
    every test, tools, the start before `Initialise`), the facade's is null too and nothing is read. So a moved caller
    behaves exactly as before in a test without tables: `?.` gives null, a plain access and `ComponentsOf` throw the
    same NullReferenceException, and a golden that recorded that path stays unchanged (`DevCommands/propcost.txt`
    line 6, the 0x00F0 sweep rows 0x1D / 0x1F; checked by moving `Props.Cost` and `DesignMaterials` without
    committing). `GameTablesTests.AnUnloadedTable_IsNullWhereGameTableManagersIs` pins it.
  - **A test that stands in `GameTableManager`'s table** for a path you move must stand in the facade's table in the
    same commit (otherwise the facade sees a loaded old table and tries to read the file):
    `var facade = GameTables.SnapshotForTests(); GameTables.UseForTests(new KeyedClientTable<XRow>(rows));` and
    `GameTables.RestoreForTests(facade);` in the `finally` (puts back exactly what was there; `ResetForTests()` forgets
    everything). Example: moving `DesignMaterials` needs it in `TemplateGoldenTests.World_Requests_MatchTheGolden`
    (`CraftingStationRecipeMappingsRow`, empty). `PlayerGoldenWorld` already stands in the facade's `Recipes`,
    `RecipeComponents`, `RecipeRecipeComponentMaps` and `CraftingStationRecipeMappings` (empty), like
    `GameTableManager`'s.
  - Both loaders read the same file once each (the facade a second time, on first use); they do not share one parse,
    because the two parsers differ on malformed files (the old one fails a table on an empty or `#` line after the
    header, `ClientTable<T>` skips it). `GameTableManager` and the double read go in Phase 5.
- **`lane_owners.py`** wrote the first version of both tables (its header has the rules: the lane table of
  `docs/refactor-plan.md`, then the evidence in the code; test files by the game classes they use most; goldens by
  family, module or command) and `--review` lists the sub rows whose owner differs from their family's, the handler
  methods that sit in another lane's file, and each test file's votes. After W0.8 the tables are edited, not
  regenerated: `--check` only says whether a re-run would change them.

## The per-commit check (Phase 6) and known-red-commits.txt

Before the push, Phase 6 builds and tests every commit of the rework, not only the tip: every first-parent commit of
`rewrite` since it left `client-0.695` (`git rev-list --first-parent --reverse client-0.695..rewrite`, the lane merges
included as merges). Each commit is checked out (or exported) on its own, built with `buildq.sh build` and tested with
`buildq.sh test`. Its rule:

- **Green:** the build passes, the tests report 0 failed and 0 skipped, and the test count is not lower than its first
  parent's.
- **Known red:** a commit listed in `tools/refactor/known-red-commits.txt` (tab-separated: commit, fully qualified test
  method, the commit that greens it, a note; one row per failing test method) may fail exactly its listed test
  methods (every case of a theory) and nothing else: no other test fails or is skipped, the count is not lower, the
  build passes. Its `greened_by` commit must be the first green first-parent commit after it (normally the next one).
- **Anything else fails the check:** a commit that fails another test, or a listed commit that fails nothing (the list
  must say what is true) or fails a different test. A commit missing from the list may not fail anything.
- History is not rewritten, so the list holds every red commit the check found: the core chain's handler steps (H2,
  H3a, H4) and the W0.7 pilots' commits B, whose handler-table golden was re-recorded in the next, tests-only commit,
  and three Phase 1 integration commits (the sweep harness's reflection on WorldSession privates, and WorldSession.cs
  two lines over its size ceiling), greened by `febaad4f`. No later commit may be added. Since the pre-Phase-4 fixups
  the commit that changes the zone attributes records its families' handler-table files itself
  (`docs/packets/recipe.md`, commit B), so it is green; a lane commit that would need a row here is fixed instead.
- **Lane commits behind a merge** are not first-parent commits, so the first-parent pass does not build them. Most
  of them were rebased onto the integration branch before their merge and never built in that form (a lane commit
  message's test count is from before the rebase), so they are built and tested after the first-parent pass, one at a
  time the same way; the results go to the orchestrator's per-commit report. A red one is reported (a finding, and
  OPEN-LEADS), not fixed by rewriting the history: the merge above it is green, and the push keeps the commits as they
  are. Track D's five commits were rebased onto L13's merge before theirs, and the
  rebased commits had no counts, so Phase 5 core step 4 built and tested each one (a `git archive` export of the commit,
  `buildq.sh all`, forward order): `e8864f1e` 6482, `42c6b4f8` 6487, `e77ab6a2` 6488, `3d039c62` 6490, `7f8c4be8`
  6491 tests, every one 0 failed and 0 skipped, the Debug build at the base's 47 warnings. None is red, so the list is
  unchanged. L13's nine commits carry their counts (6204 -> 6440).

## IlCompare

Compares two builds of the server **method by method, as normalised IL**, and says exactly which methods differ. It
is the proof for every step that claims "identical IL": partial-class splits (M3), file / namespace moves (M1),
renames, the Player moves (P3/P5) and the M0 merge check against a `client-0.695` build.

Source: `tools/refactor/IlCompare/` (a .NET 10 console app, **not** part of `LandmarkEmulator.sln`). It uses only
`System.Reflection.Metadata` (in the box); Roslyn (`Microsoft.CodeAnalysis.CSharp` 4.14.0) is referenced for the
self-test only.

### Build and run

```sh
dotnet build tools/refactor/IlCompare/IlCompare.csproj -c Release
dotnet tools/refactor/IlCompare/bin/Release/net10.0/IlCompare.dll --self-test
dotnet tools/refactor/IlCompare/bin/Release/net10.0/IlCompare.dll <baseDirOrDll> <newDirOrDll> [options]
```

(`dotnet run --project tools/refactor/IlCompare -c Release -- <args>` works too.) If restore has no network, point it
at the local package cache: `dotnet restore tools/refactor/IlCompare --source ~/.nuget/packages`.

The two inputs are build output folders (every managed `*.dll` / `*.exe` directly inside, paired by assembly name) or
two single assemblies (always paired with each other). Byte-identical pairs are skipped. Build both sides the same
way, ideally `-c Release -p:Deterministic=true`, e.g. the per-step output folders of `buildq.sh`.

| Option | Meaning |
|---|---|
| `--assembly Name` | only these assemblies (repeatable, or comma separated) |
| `--map Old=New` | map a namespace / type prefix of the **base** build to its new name (repeatable; longest prefix wins; matches at `.`, `/`, `` ` `` or the end). Applied to every type name, in IL tokens and signatures too, and also where the compiler stores type names as text: `typeof()` arguments of attributes and the names of explicit interface implementations (`IEnumerable<Old.Item>.GetEnumerator`) |
| `--map-file path` | more `--map` entries from a file: one `Old=New` per line, blank lines and lines starting with `#` skipped (for lists longer than a command line; the M0 merge check needed 194 entries) |
| `--ignore-order` | member declaration order does not count (needed whenever members move between partial files). Struct field order (= memory layout) still counts |
| `--keep-order Prefix` | with `--ignore-order`: member order still counts for the types with this (new) name prefix (repeatable, or comma separated). For reflection-read types, see "Member order is behaviour" below |
| `--bodies-only` | do not compare method flags (access, static, virtual …), parameter metadata, generic constraints and attributes |
| `--pool` | pair types without their assembly, for types that moved to another project |
| `--resource-diff` | the report also shows a line diff of every changed text resource |
| `--report out.md` | write the Markdown report there; stdout then only gets the one-line summary |
| `--dump` | print every entry of **one** input as it is compared (to stdout or `--report`); two dumps can be diffed with any text diff tool |
| `--self-test [--keep-samples DIR]` | run the built-in checks (below); `--keep-samples` also writes the compiled samples |

Through the build queue (builds the tool in Release, runs it from the repository root, passes its exit code through):
`tools/refactor/buildq.sh tool IlCompare <arguments>`.

A map file:

```text
# M1: module folders (base name = new name)
LandmarkEmulator.WorldServer.Game.Claims=LandmarkEmulator.WorldServer.Game.Sites.Claims
LandmarkEmulator.WorldServer.Game.Terrain=LandmarkEmulator.EnvServer.Terrain
```

Exit code: **0** identical, **1** differences, **2** error (bad arguments, unreadable input). For `--self-test`: 0
passed, 1 a check failed.

Typical calls:

```sh
# M3 split of one file into partials: zero method-body diffs expected
IlCompare out/before out/after --assembly LandmarkEmulator.WorldServer --ignore-order --report out/m3.1.md
# a namespace move
IlCompare out/before out/after --map LandmarkEmulator.WorldServer.Game=LandmarkEmulator.WorldServer.Modules --ignore-order
```

### What is compared

* **Every method** of every type (`.ctor` / `.cctor`, nested and compiler-generated types included), keyed by type
  full name + method name + generic arity + parameter types + return type. Lines compared: method flags, max stack,
  the local variable signature (with `init`), every instruction, the exception regions.
* **Instructions**: opcodes decoded; branch / switch targets as relative instruction indexes (`brtrue.s -> +3`);
  metadata tokens resolved to readable names (method defs / refs / specs, fields, type defs / refs / specs); string
  literals as text; RVA data (array / span initialisers) by size + SHA-256 of the content.
* **Method metadata** (part of each method entry, after the flags): generic parameters (name, variance, `class` /
  `struct` / `new()`, every type constraint), every parameter (sequence, name, `in` / `out` / `optional` /
  `hasdefault` / `marshal` flags, the default value constant), the return value row when it has flags or attributes,
  and every custom attribute of the method, its return value and its parameters.
* **Every type's shape** (`Type::<type>`): flags, base type, interfaces (with their attributes), generic parameters
  and constraints, the type's attributes, layout, the field list (flags, type, name, constant value, RVA data hash,
  attributes), the **property definitions** (signature, flags, default value, accessor mapping `get=` / `set=` /
  `other=`, attributes) and the **event definitions** (type, flags, `add=` / `remove=` / `raise=` / `other=`,
  attributes). With `--ignore-order` the lists (and attribute lists) are sorted, except the instance fields of a
  struct / sequential / explicit-layout type.
* **Member order** (`Type::<order>`, only without `--ignore-order`, or for the `--keep-order` types): the declaration
  order of the fields, methods, properties and events of each user-written type (the order reflection returns them in).
* **Assembly metadata** (`<assembly>::<metadata>`): name, version, culture, flags, public key hash, the assembly's and
  the module's attributes.
* **Resources** (`<resources>::<name>`): every manifest resource: visibility, embedded (size + SHA-256 of the content)
  or linked (file / assembly). `--resource-diff` adds a line diff of changed UTF-8 text resources to the report.

**Custom attributes** are decoded to text: the attribute type, every constructor argument with its type, every named
argument (`field` / `property`), arrays, enums (`Ns.Kind 3`), and `typeof()` arguments resolved like every other type
name (a type of the module by its normalised name, so `[AsyncStateMachine(typeof(<M>d__12))]` reads
`typeof(Ns.T/<M>d__@M)`; other types without their assembly qualification; `--map` applied). Enum arguments need the
enum's underlying type to be read; it is taken from the module, from a sibling assembly in the input folder, or from
the .NET runtime IlCompare runs on (framework enums), else int32. A blob that still cannot be decoded is compared by
its hash and listed under **Warnings**.

One normalisation: `AssemblyInformationalVersionAttribute` carries `+<git commit>` in every build made from a git
checkout (SourceLink), so it changes with every commit, and a build of an export without `.git` has none. The
`+<commit>` part is left out of the comparison, so two builds of the same code compare equal whether they were made at
different commits or one of them from an export (as in the M0 merge check).

The report counts methods, types, member order and "assembly metadata + resources" separately; any difference in
any of them makes the result DIFFERENT (exit code 1).

### Member order is behaviour (reflection-read types)

Some types are read by reflection **in declaration order**, so moving a field or property (to another partial file,
or within the file) changes what the program does even though every method body is identical:

* `GameTable<T>` (`LandmarkEmulator.Shared/GameTable/GameTable.cs`) maps table columns through
  `typeof(T).GetFields()` / `GetProperties()` in declaration order;
* `ServerSettings` (`LandmarkEmulator.WorldServer/Game/Operations/ServerSettings.cs`) builds the settings page by walking
  `WorldServerConfiguration` and its nested option classes with `GetProperties()`, in declaration order;
* `System.Text.Json` writes properties in declaration order (every DTO / config / packet model serialised to JSON);
* EF Core entity classes: property order decides column order in new migrations and the model snapshot.

For such types run IlCompare **without** `--ignore-order` (or with `--keep-order <type prefix>` when other types of
the same build did move between partial files), so the `Type::<order>` entry proves the order did not change.
SplitPartial refuses to move fields and properties unless the map opts in (see SplitPartial below).

The report gives the counts (methods compared, identical, changed, only in base, only in new; types; order) and, for
every changed entry, the first differing line with context (`-` base, `+` new). When the first difference is in the
header (max stack, locals) it also shows the first differing instruction.

### Compiler-generated names

Roslyn numbers lambdas, closures, state machines and local functions by the **ordinal of the containing method**
inside its type (`<M>b__12_0`, `<>c__DisplayClass12_0`, `<M>d__12`, `<M>g__Local|12_0`, `<>9__12_0`, `<>c__12`,
`<>o__12`, `<M>O__12`). Moving a member to another partial file changes these ordinals although the code is the
same. IlCompare replaces the ordinal by the **owning method**: `<M>b__@M_0`, `<>c__DisplayClass@M_0`,
`<M>d__@M(int32)` (the parameter list only when `M` is overloaded). The owner is found from the IL (every user method
references its own lambdas / closures / state machine); when that fails, from the method name inside the generated
name. An ordinal without a unique owner falls back to its occurrence order (`?0`, `?1` …) and is listed under
**Warnings**. The ordinal inside the method (`_0`) is kept: it only changes when that method changes.

Also normalised: anonymous types by their property names (``<>f__AnonymousType{Id,Name}`2``), anonymous delegates by
their `Invoke` signature, method-group delegate cache fields (`<>O.<*>__Describe`), and the GUID suffix of
`<PrivateImplementationDetails>`.

### Self-test

`--self-test` compiles one sample class in memory (Release, deterministic): static and capturing lambdas, closures
in loops, overloaded async methods, iterators, capturing and static local functions, a generic method with a lambda, a
property with a lambda, a method-group delegate, anonymous types, LINQ, RVA data and a nested type; plus metadata that
is not IL: an attribute with `typeof()` (plain and generic), string and named arguments on a method, a parameter, a
type, a property and a field, a parameter default value, a generic constraint, an event, an iterator over a nested
type (its state machine implements `IEnumerable<Nested>` explicitly), an explicit interface implementation, an
assembly attribute and an embedded text resource. It checks:

* **(a)** the class split into two partial files with all members reordered gives **zero** differences with
  `--ignore-order` (and the raw generated names really differ, so the normalisation is exercised; no warnings);
  without `--ignore-order` only member-order differences remain;
* **(b)** changing one constant gives **exactly one** changed method;
* **(c)** a namespace move is matched with `--map` (and is not without it);
* **(d)** moving an initialised field to the other partial file **does** show the `.cctor` / `.ctor` difference
  (initialisation order), and nothing else;
* **(e)** changing one attribute argument (constructor or named argument; on a method, a parameter, a type, a
  property, a field, the assembly) gives **exactly one** changed entry;
* **(f)** a renamed parameter, a changed default value and a changed generic constraint each give exactly one changed
  method, whose first differing line is that parameter / constraint;
* **(g)** a changed embedded resource gives exactly that resource as changed, and `--resource-diff` shows the changed
  line; a resource on one side only is reported as only-in-base;
* **(h)** the `--map` of (c) also applies inside `typeof()` arguments (plain, generic, assembly-qualified, a
  compiler-generated type) and inside explicit interface implementation names: the mapped dump holds no old
  namespace text at all;
* **(i)** `--map-file` parsing (comments, blank lines, whitespace; a bad line is an error naming the line);
* **(j)** `--keep-order` makes member order count for the named type under `--ignore-order`;
* **(k)** the `+<git commit>` suffix of `AssemblyInformationalVersion` does not count (another commit, or none),
  a changed version number does.

### Not compared

Assembly references and their versions, `[module:]`-level type forwarders, security declarations, field marshalling
descriptors and P/Invoke maps beyond their flags. Debug and Release builds are not comparable with each other
(different IL); build both sides the same way.

## SplitPartial

`tools/refactor/SplitPartial` is a small .NET 10 console app (Roslyn syntax trees, `Microsoft.CodeAnalysis.CSharp`
4.14.0; it is not part of `LandmarkEmulator.sln`). It moves members of one C# class into new partial files
`<Dir>/<Class>.<Part>.cs` next to the source file, driven by a JSON map, so a big file can be split without changing
what it compiles to.

### Running it

From the repository root (if `C:` is short of space, point `TEMP` / `TMP` at another disk first):

```sh
dotnet run --project tools/refactor/SplitPartial -- path/to/map.json --dry-run   # print the plan, write nothing
dotnet run --project tools/refactor/SplitPartial -- path/to/map.json             # do the split
dotnet run --project tools/refactor/SplitPartial -- --self-test                  # built-in samples
dotnet build-server shutdown                                                      # afterwards
```

Exit codes: `0` done (or plan accepted with `--dry-run`, or self-test passed), `1` refused (nothing written) or
self-test failed, `2` usage error or an unreadable map / source file.

### The map

```jsonc
{
  "file": "LandmarkEmulator.WorldServer/Game/Npc/Creatures.cs",   // repo-relative path of the source file
  "class": "Creatures",                                           // "Outer.Inner" for a nested class
  "parts": {
    "Healers": ["section:// ---- Healers", "IsHealerName"],
    "Network": ["SendFull", "SendWeapon(WorldSession, Creature)"]
  },
  "headers": {
    "Healers": "Creature healers: who heals whom, the heal bolt and its timing.",
    "Network": "Packet building and sending for creatures."
  },
  "allowFieldMoves": ["healTargets"]   // optional: fields / properties that may move (see "What it refuses")
}
```

- `file` is looked up relative to the current directory, then relative to the map's folder and every folder above it.
- `class` may be a simple name, a nested path (`Outer.Inner`) or a namespace-qualified name; it must match exactly one
  declaration in the file.
- Every part becomes `<Class>.<Part>.cs` (`Outer.Inner.<Part>.cs` for a nested class). Part names are PascalCase
  nouns (see the conventions in `docs/refactor-plan.md`, "Partial files and the size guard": `Network`,
  `Persistence`, `Queries`, `Ai`, ...).
- Every part needs a `headers` entry: a one-paragraph summary of what the part holds. It is written at the top of the
  part file as a `//` comment block (wrapped at 120 columns; a line break in the text starts a new paragraph).
- `allowFieldMoves` (optional) lists the names of fields, constants, properties, indexers (`this`) and events of the
  class that may move. Without it none of them moves (see below). Every name must be such a member of the class (a
  typo or a method name is an error); a listed name that no part selects is a warning.

### Selectors

| Selector | Picks |
|---|---|
| `Name` | every member of that name: all overloads of a method, a field / property / event / const, a nested type. Generic arguments are ignored (`Make<T>` = `Make`). Special names: `this` (indexer), `~Name` (finalizer), `operator+`, `operator implicit` |
| `Name(Type1, Type2)` | the one overload with those parameter types, as written in the source (whitespace ignored; a modifier may be included: `ref int`). `Name()` is the overload without parameters |
| `section:<banner text>` | the contiguous run of members starting at the member whose leading trivia holds the `// ----` banner with that text, up to (not including) the next member that carries a banner. The text may be written with or without `// ----` and the trailing dashes; an exact (case-insensitive) match wins, otherwise a unique prefix |

A banner is a single-line comment starting with `//` and at least three dashes, in the leading trivia of a direct
member of the class. Banners inside method bodies do not count.

### What it does

- Each member moves with its full span: leading trivia (doc comments, banners, research notes, blank lines) and
  trailing trivia. Members keep their source order inside a part file; unmapped members stay in the main file in
  their order.
- The part file gets: the source file's header comment (the comment block before the first `using` / `namespace`,
  including `#nullable` / `#pragma` lines there), the part header, the source's `using` directives (not `global using`),
  the same namespace form (file-scoped or block), and the class (plus any containing classes) declared with its
  original modifiers and `partial`, but without attributes, base list or constraints (those stay in the main file).
- The main file loses the moved members and gains `partial` on the class (and on containing classes) where it was
  missing. Nothing else in it changes. Blank lines around a removed run are kept as they were between the remaining
  members (no blank line right after the opening brace, none glued together).
- The BOM (or its absence), the line endings (CRLF or LF) and the indentation of the source file are kept.
- Before writing, it checks that every output re-parses, that every class of the chain is `partial` in every file,
  that the multiset of members (exact text) across all outputs equals the input's, and that every comment of the input
  is still present. It writes all files or none.

### What it refuses

The run stops with exit code 1 and writes nothing when a selector would move:

- a field, auto-property or field-like event **with an initialiser**: the compiler emits initialisers into
  `.cctor` / `.ctor` in syntax-tree order across partial files, so moving one can change initialisation order (this
  holds even when the member is listed under `allowFieldMoves`);
- **any field, constant, property, indexer or event** (with or without an initialiser) that the map does not list
  under `allowFieldMoves`. Their declaration order is behaviour for types read by reflection: `GameTable<T>` maps
  table columns through `typeof(T).GetFields()` / `GetProperties()` in declaration order
  (`LandmarkEmulator.Shared/GameTable/GameTable.cs`), the settings page walks `WorldServerConfiguration`'s
  properties in order,
  `System.Text.Json` writes properties in order, and EF Core builds its model and new migrations in entity property
  order. A member moved to a part file ends up behind every member of the main file. The refusal message says why and
  names the opt-in. List a member there only after checking that nothing reads the type by reflection, and then run
  IlCompare on that type **without** `--ignore-order` (or with `--keep-order <type>`), so the order change is visible
  and judged, not hidden;
- an **explicit static constructor** or an **instance constructor**;
- an instance field, auto-property or field-like event of a **struct** (field order across partial struct files is
  undefined, CS0282);
- a member with a **preprocessor directive** in its leading trivia (`#region`, `#endregion`, `#if`, `#pragma`, ...),
  a member **inside an active `#if` block**, or a member **after a `#nullable` line** below the file header;
- a member that shares a line with other code;
- a member that is **already in another partial file** of the class (the project's other `.cs` files are scanned:
  the nearest folder above the source holding a `.csproj`, `bin/` and `obj/` skipped).

It also refuses the whole map when a selector matches nothing, when a member is matched by two parts, when a part
has no header or no members, when a part file already exists (merge into existing parts by hand), when the part name
is not PascalCase, or when the top of the file (before the first `using` / `namespace` / type) holds an `#if` /
`#region` / `#define`, or a `#nullable` / `#pragma` line that is not part of the copied header comment.

When a `section:` selector pulls in refused members, the output lists the members of that section that could move,
as selectors ready to paste into the map (`hint: the movable members of "section:..." ...`). Warnings (not errors)
are printed when a banner moves with its first member while the rest of the section stays, when other overloads of a
selected name live in another part, and when `#pragma warning` lines further down are not copied.

### Self-test

`--self-test` writes built-in samples into a scratch folder under the system temp folder and runs real maps over them
through the same code path as the command line: block and file-scoped namespaces, CRLF and LF, with and without BOM,
a file header, overloads and signature selectors (generic, `ref`), a nested type, a nested target class (struct in a
class), section selectors, an already-partial generic class with a second part, and every refusal case (each must
exit 1 and leave every file byte-identical), including fields / constants / properties without the `allowFieldMoves`
opt-in, an opt-in for a different member, an opt-in for an initialised field (still refused), and wrong opt-in names;
plus the opt-in itself (the listed field and property move and the result compiles). Each successful result must re-parse, compile against the runtime's own
assemblies exactly like the input did, and keep the member multiset. It prints
`self-test: N checks passed, 0 failed` and exits 0 when everything passes.

### Notes

- The tool only edits text; it does not run the build. After a split, build and run the tests, and compare IL
  (`IlCompare`, member order ignored) against the previous build. When the map used `allowFieldMoves`, compare that
  type with member order counted (`--keep-order <type>`).
- Members inside `#region` blocks can move, but the first member after `#region` and the first after `#endregion`
  carry the directive in their leading trivia and are refused; move those by hand or remove the region first.
- Code in an inactive `#if` branch is not parsed as members; it stays in the leading trivia of the next member, which
  is then refused, so nothing in it can be lost.
