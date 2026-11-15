# Moving a packet family onto its models (the per-family recipe)

How one zone packet family moves from hand-written bytes to the packet models of `LandmarkEmulator.Protocol`, with the
two pilot families of the server rework as the worked example (rewrite step W0.7, `docs/refactor-plan.md`). Every
module lane repeats these steps per family, in this order; the pilot commits are the template to copy.

Nothing a family's move does may change what goes on the wire. The proof is the goldens recorded before the move, the
sub-sweep golden (`Golden/Sweep/`, what the server does with every client sub) and the tests; the one accepted
difference is malformed input, listed in the commit message.

## The worked example

| Commit | Step | What it shows |
|---|---|---|
| `72bf3f35` | ShowSystemMessage 0x69, A | Send-site goldens of an S→C family without a sub, in two processes (the world's `SystemMessages`, the social service's copy), plus a test that both copies agree. |
| `7ac97985` | ShowSystemMessage 0x69, B | The model and its record, one mapping both processes call (`ShowSystemMessage.Of`), the world's and the service's writers deleted, the service sending a model (`SocialHub.SendTo(OnlineCharacter, ZoneMessage)`); the core pieces every later family needs (below). |
| `529095ac` | ShowSystemMessage, golden | The handler-table golden re-recorded: one line added (then commit B'; since the pre-Phase-4 fixups this is part of commit B). |
| `f70ac991` | Ignore 0x72, A | Goldens of an S→C family with a u8 sub whose request is a sub of another family (Command 0x1E sub 0x20): the world fed through the receive path (each outcome, an over-long, a short and an empty body), the social service end to end on a loopback port. |
| `64b029ee` | Ignore 0x72, B | Four models and a shared record, a hand-written sub class, a typed handler in a part file of the cross-module Command handler, the system method taking `Player` and typed values, a forwarded family (`message.Source`), the service reading the same model, the legacy switch case and both duplicate layouts deleted, both ratchets lowered. |
| `e173f404` | Ignore, golden | The handler-table golden re-recorded: five lines added, none removed (then commit B'; now part of commit B). |

## Before you start

- **The packet's owner row.** Every new-form model needs its `(base, sub, direction)` row (`LanesTests`), with the
  model's own direction: `C>S`, `S>C`, or `-` for a `Both` model only (a `-` row no longer matches a one-way model,
  Phase 4 core step 3; a main-table row of the wrong direction goes to the orchestrator, listed in the report). When
  `tools/refactor/packet-owners.tsv` lacks it (a sub only the server sends, or one the client's table lists under the
  wrong number), add it to your lane's own `tools/refactor/packet-owners.d/<lane>.tsv` (same columns), for a family you
  already own a row of; `lane_check.py --lane <lane>` checks the rules (tools/refactor/README.md, "Lane ownership").
- **The family's place.** `Protocol/Zone/ZoneFamilies.cs` has its sub width and header extras; `Protocol/Zone/Subs/`
  has its generated sub constants (`tools/refactor/zone_subs.py`, from the client's id tables). Lanes never edit these
  (or `ZoneBase.cs`): a missing family entry or width goes to the core chain first. When the client's id tables do not
  list the family (Ignore 0x72), its sub constants are written by hand next to its messages
  (`Messages/Ignore/IgnoreSub.cs`, namespace `LandmarkEmulator.Protocol.Zone.Messages`); `ZoneRegistryTests` keeps the
  generated classes equal to the id tables, so they never go into `Zone/Subs/`.
- **The sub must be a known place.** `ZoneRegistryTests.ProtocolRegistry_Builds_AndItsTablesAreTheAttributes` refuses
  a new-form model at a sub of a family the client's id table lists unless the client knows the sub: a sub of
  `Tests/Data/packet_ids_695.tsv`, a row of `Tests/Data/client-subs-695.tsv` (coverage, id-table and server rows, any
  direction; Phase 4 core step 2), or a row of your lane's allow-list `Tests/Data/server-subs/<lane>.tsv` (columns
  `base`, `sub`, `dir` `C>S` / `S>C`, `evidence`: the server's site that sends or reads it). Add an allow-list row only
  for a real sub neither table names, only for a base your lane owns a row of (`lane_check.py` checks it; the folder's
  `README.md` has the rules), in the commit that adds the model. A sub the 0.695 client has but its tables lack goes to
  the core instead (`client-subs-695.tsv` feeds the sub sweep, so the sweep golden moves with it).
- **Every site.** List each send site and each reader of the family, in every process (world, social, commerce,
  world channel). For each: its conditional layout branches (optional blocks, lists of 0 / 1 / n, error replies),
  `try` / `catch` and `BytesRemaining` tests around the reads (they decide strict or lenient, below), `?? ""` and other
  defaults, bytes it reads but ignores, and where the decoded values go next.
- **Telemetry families** (Phase 4 core step 3). The telemetry intercept (`Network/Handlers/Core/TelemetryHandler`, the
  `BeforeModel` pre-dispatch stage) runs before the new-form dispatcher: `WorldSession.Receive` asks it for every packet
  whose legacy opcode the codec knows, right after `BeforeOpcode`. A family it takes (`Telemetry.IsTelemetry`:
  ClientLuaMetrics 0x8B, WallOfData 0xCE, CommerceSessionRequest 0x77, SocialShare 0x104, ItemReview 0x10B) may get
  client-to-server models now: they are not reached while the intercept takes the family, so adding them moves no golden
  (the handler table gains their lines). A family leaves the intercept in its own commit, which takes it out of
  `IsTelemetry` (`Game/Operations/Telemetry.cs`, L12's) and gives its handler the intercept's work (the world channel's
  `ClientTelemetry(session, opcode, body)` with the bytes the intercept passed, the body after the legacy codec's header: `m.Source` for a family without a sub, the sub in front of it for one with a sub, CommerceSessionRequest's `CommerceSessionResponse` reply).
  That commit changes the family's well-formed sweep rows (the dispatcher logs its "Received Zone packet" debug line;
  a body the model cannot read becomes a warning), so it needs the orchestrator's approval like a width change: ask for
  it in the lane report, with the sweep diff. Phase 5 core step 5 tried all five under the malformed-only rule: the
  well-formed rows of CommerceSessionRequest (every body), WallOfData sub 0x02 (every body) and ClientLuaMetrics
  (`zero4`, a count of 0) gain that debug line, and SocialShare / ItemReview would gain it on every packet their models
  read, so all five stay on the intercept for Part 1 (an open lead with the row diff).

## Sub widths (Phase 4 core step 3)

`Protocol/Zone/ZoneFamilies.cs` declares each family's sub width (the core's file; a lane never edits it). **A declared
width changes only when the sub-sweep golden changes in malformed rows alone** (for a family only the server sends, no
row moves at all: the dispatcher never reads it). Where the true width differs and changing it would move well-formed
rows, the width stays and the models absorb the difference:

- **Carry the byte** (the client's sub is wider than the declared width; Fotomat 0x98: the client and
  `Game/Characters/Portraits.cs` read an i16 sub, declared u8). Declare each model at the sub's low byte and make the
  sub's next byte the model's first field, read and written as the client writes it, so the whole packet is byte for
  byte what the old reader took:

  ```csharp
  [ZoneMessage(ZoneBase.Fotomat, FotomatSub.PortraitDataRequest, Direction.ToServer)]   // the i16 sub's low byte
  public sealed class FotomatPortraitDataRequest : ZoneMessage
  {
      /// <summary>The i16 sub's high byte (0 in everything the client sends); the header holds the low byte.</summary>
      public byte SubHigh { get; set; }
      public ulong Character { get; set; }
      public override void Read(GamePacketReader reader) { SubHigh = reader.ReadU8(); Character = reader.ReadU64(); ... }
      public override void Write(GamePacketWriter writer) { writer.WriteU8(SubHigh); writer.WriteU64(Character); ... }
  }
  ```

  The handler treats a non-zero `SubHigh` the way the old code treated that whole sub (where the old reader compared the
  whole i16, a packet with a high byte it did not know is the old default case: send it there, e.g. the family's
  fallback body). A server-to-client model of the family writes `SubHigh` (0) the same way. Families: Fotomat 0x98.
- **No sub, the kind is a field** (the declared width is None and the client's dispatcher switches on a value in the
  body): the model is `[ZoneMessage(ZoneBase.PreferencePacket, Direction.ToServer)]` (or `ToClient`) and reads the kind as
  its first field (`uint Kind`, then the rest). Families: PreferencePacket 0x03 (`{u32 kind = 1, u32 len, xml}` both
  ways), ArtDataTintDefinitionManagerData 0x116 (no sub at all: its body starts with the first list's u32 count).
- **Changed in core step 3** (no sweep row moved): Projectile 0xEE U8 -> U16 (server-to-client only, the i16 sub
  `Game/Combat/Projectiles.cs` writes: its models sit at the u16 sub), Skill 0xBC U16 -> U8 (the login burst's
  `BC 00 05 02 ...` is sub 5, then the body; the `Skill*` opcode values went to the u8 form with it),
  PreferencePacket 0x03 and ArtData 0x116 U8 -> None. **Changed in step W3.8** (no sweep row moved either):
  ClientLogout 0x14 U8 -> None and CharacterSelectSessionRequest 0xF6 U32 -> None; both models read nothing, so the
  real client's u32 0xFFFFFFFE after 0xF6 stays the trailing-bytes warning it always was (the "no sub, the kind is a
  field" form would read it and drop that warning from a well-formed row). `ZoneRegistryTests.WidthExceptions` lists
  every family whose declared width differs from `client-subs-695.tsv`'s width column (what the server reads from the
  client) and why.
- A width that looks wrong to a lane goes into its report, never into `ZoneFamilies.cs`: the core checks the sweep with
  the changed width (`GOLDEN_RECORD=1 TEST_FILTER=SubSweepGolden`) and applies the rule above.

## Commit A: the goldens (tests only)

Record what the unchanged code sends, as whole wire packets (header included, so a wrong sub width shows up), on a
commit that changes no product code.

- **Where.** The test class is `LandmarkEmulator.Tests/Packets/Families/<Family>GoldenTests.cs`, its goldens
  `LandmarkEmulator.Tests/Golden/Packets/<Family>/` (one folder per family, so lanes never share a golden file), with a
  `README.md` in the folder that lists its files, the test and what they record (copy one of the existing family
  READMEs; in a folder several lanes share, `README.<lane>.md` beside your `<lane>-*` files), and a row for that README
  in your lane's part of the folder index, `Golden/Packets/README.<lane>.md` (create it from another lane's if you
  have none; the top `README.md` is core and needs no edit). `Harness/GoldenFolderTests` checks the README is there and
  that the index has exactly its row, in your part.
- **World sends.** In `new FakeWorld(deterministic: true)`, call the module's entry points for each branch and record
  `FakeWorld.Drain(session)` with `Golden.MatchPackets`. Hard-to-reach private builders can be called directly (the
  test project sees internals).
- **Client requests.** Feed bodies through the receive path: `FakeWorld.Feed(session, wire)` for bodies the server
  handles (each outcome), `FakeWorld.FeedUnchecked` for bodies it drops (short, empty), and record what the player is
  sent. Include an over-long body when the old reader ignored trailing bytes.
- **Database reads.** `PlayerGoldenDatabase.Use()` gives an empty character database, so read paths run and find
  nothing. Paths that need a row cannot be driven: record them in the other process if it writes the same layout
  (the world's IgnoreAdd / IgnoreRemove are pinned by the social service's session), and say so in the commit.
- **The other processes.** A service's builders that return whole packets can be recorded directly; a service's
  request handling end to end runs on a loopback port: `SocialHub` with `Support/MemorySocialStore`, one world link
  (see `SocialEnd` in `IgnoreGoldenTests`). Its answers arrive on another thread, so make the stream deterministic with
  a barrier: after each case send a request with a known answer (an ignore request for an unknown name) and collect
  everything up to that answer.
- **Wrap what will change.** When the family's move changes a builder's return type (bytes to a model), call it
  through a small helper in the test (`Social.SystemMessage` in `ShowSystemMessageGoldenTests`), so commit B changes
  only the helper and never the golden.
- **Record and check.**

  ```bash
  GOLDEN_RECORD=1 TEST_FILTER=<Family>Golden tools/refactor/buildq.sh test   # record
  git status --short LandmarkEmulator.Tests/Golden                           # only the new folder
  tools/refactor/buildq.sh test                                              # forward
  TEST_ORDER=reverse tools/refactor/buildq.sh test                           # and reverse, same files
  ```

## Commit B: models, handlers, systems

### The models

- **One class per (family, sub, direction)**, one file each, in `Protocol/Zone/Messages/<Family>/`, flat namespace
  `LandmarkEmulator.Protocol.Zone.Messages`, named from the client's class without its `Packet` / `c…PacketId`
  prefix (`PacketShowSystemMessage` → `ShowSystemMessage`, `IgnoreAddPacket` → `IgnoreAdd`,
  `CommandPacketIgnoreRequest` → `CommandIgnoreRequest`). A request that is a sub of another family belongs to that
  family's folder (`Messages/Command/CommandIgnoreRequest.cs`).
- **The attribute** is the new form: `[ZoneMessage(ZoneBase.Ignore, IgnoreSub.Add, Direction.ToClient)]`, or
  `[ZoneMessage(ZoneBase.ShowSystemMessage, Direction.ToClient)]` for a family without a sub. Give a model only the
  directions the server uses: a `ToClient` model leaves the client's packets of that family on the legacy path, so
  the sweep golden does not move.
- **Read and Write are mirror images** of the body after the header, with the explicit-width helpers of
  `Protocol/IO/PacketIO.cs` (`ReadU32`, `WriteStr`, `ReadRecords<T>(minimumSize)` ...). Fields the server always wrote
  as a constant are properties with that default (`Unknown0` / `Unknown1` of ShowSystemMessage). Bytes the old reader
  ignored are a `Tail` (`CommandIgnoreRequest.Tail`), so a longer body still reads without the trailing-bytes warning.
- **Records** used by one family live next to its messages (`ShowSystemMessageStringParam`, `IgnoreListEntry`); records
  several families share live in `Protocol/Zone/Records/` (`NameBlock`). Give a listed record a `MinimumSize` for the
  list read's count check.
- **The XML doc** carries the research: the client class, family / sub / direction, the 0.695 client addresses (with the
  0.589 ones where the old comments cited those), `[P]` / `[?]`, a layout line `{u64 guid, str name}`, what the fields
  mean, which open lead an unknown field belongs to, and who sends or handles it. The layout prose leaves the game
  file's comments with the code it described.
- **Strict or lenient.** When the old code dropped a body it could not read (a `try` / `catch` that returns, as
  Ignores did), the model reads strictly and throws: the dispatcher drops the packet with a warning, and the same reader
  calls throw the same exceptions, so the sweep golden's rows stay identical. Only where the old code went on with
  defaults after a short read does the model use the lenient helpers (`TryReadU32(out v, fallback)`) and set
  `Truncated`, so the handler sees what the old code saw.
- **Write mirrors Read on a short body too.** When Read set `Truncated` (or a flag of its own named `*Truncated`), Write
  gives back exactly the bytes Read consumed: the fields it read before the body ran out, then the `Tail`, never the
  defaults of the fields it skipped. Wrap the fields in `if (!Truncated)` (`ActionManagerRequestSetSlot`); keep a value
  Read consumed but did not store (a list count, how far a `TryRead` chain got) in a private field for Write
  (`PropSetTintRequest`, `GroupJoinRequest`, `AchievementTrackerUpdate`). A full body writes as before.
  `ModelRoundTripTests.AShortBody_WritesBackExactlyWhatItsReadConsumed` reads every prefix of every model's bytes and
  checks this for each one by itself (the forwarding paths send `Source`, but the parser and the conformance step
  re-encode what they read).
- **One mapping.** When two processes build the same packet from the same values, give the model a static factory
  over plain values (`ShowSystemMessage.Of(textId, key, parameters)`, with the old copies' null handling) and call it
  from both.

### Sending

- **World:** `session.Send(model)` (or `player.Send`); one packet for many players: `sessions.SendToAll(model)` or
  `ZonePacket.Of(model)` once, never a model built per receiver in a loop.
- **Sites outside your lane.** A model that core code or another lane still sends through the legacy alias
  (`EnqueueMessage(model)` / `EnqueueToAll(model)`, e.g. `ActionManagerUpdateSlot` from `Player.ActionBar.cs`,
  `ClientUpdateItemDelete` from `Player.Items.cs` and `Props.Placement.cs`) can move to the new form in your commit B:
  the alias sends a new-form model exactly as `Send` does (Phase 4 core-unblock), so those callers keep working
  unchanged. Convert your own sites to `Send`; the others move in their lane or in W3.1. The family goldens prove the
  bytes did not change.
- **A sequence in the header** (Phase 4 core step 3; Resources 0xC4, `HeaderExtra.Sequence`): a model of such a family
  implements `IZoneSequenced` (`Protocol/Zone/IZoneSequenced.cs`, `uint Sequence { get; set; }`, no part of `Read` /
  `Write`). `ZonePacket.Of` writes its `Sequence` between the base and the sub (a model without the interface gets 0, as
  before), and the dispatcher sets it from a packet it reads. `CharacterResources` sets `Sequence = NextSequence()` on the
  model where it wrote the u32 by hand.
- **Ahead of the queue (a site that called `SendRaw`).** `SendRaw(bytes)` puts a packet in the raw queue, which
  `Flush` sends before the movement relays and every queued packet (no send log, no OpcodeStats). A server-to-client
  site whose place ahead of the queue matters converts with `player.SendImmediate(model)` (or
  `SendImmediate(ZonePacket.Of(model))` once for many players): the model's whole wire packet goes into the same raw
  queue, so the bytes and the order stay what they were (Phase 4 core step 2; WorldEditing 0x10C: the cursor lines in
  `WorldEditing.cs` and PlayEffect sub 8 in `VoxelDestruction.cs` go out before the cell updates queued in the same
  tick). `Send` would put them behind those updates. The raw-site ratchet's `send-raw` kind does not count
  `SendImmediate`, so the converted site lowers it. Every other model goes through `Send`.
- **The client's WorldEditing fast path stays raw.** WorldEditing 0x10C client-to-server subs are relayed as the
  client's bytes by the pre-dispatch fast path (H4: `WorldEditingHandler`'s `[ZonePreDispatch(BeforeOpcode)]`, before
  the opcode is even decoded), and that stays in Part 1 (B5): give the family no client-to-server models (they would never be reached, and a model there would move the
  sweep golden).
- **No raw sends** (step W3.6): `EnqueueMessage(opcode, bytes)` and `SendRaw` are internal to the world server, and
  only the sites on `Tests/Architecture/raw-packet-allowlist.txt` call them (the dev packet tools, the service tunnels,
  the WorldEditing relay). New code sends a model; bytes that really must go as given (a dev tool) are a
  `RawZoneMessage` through `ZonePacket.Of` and `Send`, which the ratchet counts (kind `raw-message`), with an
  allow-list line and its reason in the same commit.
- **Services:** `hub.SendTo(character, model)` (the social service; its whole wire packet through `ZoneWire.Encode`).
  A helper that used to return bytes can return the model instead, so its callers compile unchanged (the social
  service's `ClientPackets.SystemMessage` / `SystemLine`).
- Delete the hand-written writer, its private `Build` / `Send` helper and its sub constants in every process.

### Client requests

- **The handler** is a bare `[ZoneMessageHandler] public static void <Message>(WorldSession session, <Model> m)` in
  `Network/Handlers/<Module or Core>/<Family>Handler.cs`, or a part file `<Family>Handler.<Concern>.cs` of a big family
  (`Social/CommandHandler.Social.cs`; the class becomes `partial`). The dispatcher binds it by the model's type. It calls
  one system method with `session.Player` and the model's typed values, and may send the direct reply.
- **The system method** takes the `Player` and typed values (`Ignores.Request(Player player, ulong guid, string first,
  string last, bool add)`): the old method's statements after the read, unchanged, with `player` where they said
  `session`. Name normalisation and other rules stay in the system, not in the model.
- **Forwarded families.** When the request goes to another service, the service interface takes the model
  (`ISocialService.Ignore(Player, CommandIgnoreRequest)`): in process it calls the typed system method; remote it
  forwards `m.Source`, the bytes the client sent, never `Write`'s. The service reads them with the same model,
  `ZoneMessage.TryRead<T>(body, out T message)`, and drops what does not read, as before.
- **The rest of the family.** Delete the moved sub's legacy switch case (and its constant on the legacy request
  model). Two ways for the subs that have no model yet:
  - the family has no `[ZoneFamily]` class: the dispatcher hands every sub without a model to the legacy path, legacy
    model and switch unchanged (the pilot's Command 0x1E until step L13 retired its switch in Phase 5); a packet too
    short for the sub goes there too;
  - the lane owns the family's switch: `[ZoneFamily(ZoneBase.X)]` on the handler class and the old
    `Handle(session, sub, body)` as its `[ZoneSubFallback]` (`SubMessage` carries the sub and the raw body); the
    family's short packets are then dropped by the dispatcher.
- **Command 0x1E entry points** (history). Until step L13 (Phase 5) converted the Command subs, a system the Command
  handler's switch called kept its old `(session, byte[])` entry point, unmarked. L13 retired the switch; the byte
  entry points it left for other lanes carry `// Kept for <lane>` comments and go in wave D (below).
- **No `[Obsolete]` on a member another lane calls** (Phase 4 core step 3). Marking it gives CS0618 at every caller, a
  new build warning in the caller's lane (and the rule is: no new warnings), so the plan's `[Obsolete("L13")]` marker is
  not used. Keep such a member unmarked, with a one-line comment naming who still calls it (`// Kept for L13: Command
  0x1E sub 0x50 (CommandHandler) calls it until its model exists.`), and list it in `notes/<lane>.md` and the lane
  report under "kept for other lanes" (member, caller file, the lane that removes it). A member only your own files
  call is deleted in the commit that moves its last caller, never marked either.

### Tests and ratchets

- `ModelRoundTripTests` picks the new models up by themselves (write → read → write, hostile input). Two lists are
  yours, in your own part file `LandmarkEmulator.Tests/Packets/ModelRoundTripTests.<lane>.cs` (Phase 4 core step 2;
  create it from another lane's if you have none, only your lane may add or change it):
  - `<lane>Lenient`: every lenient model of yours (its Read sets `Truncated` or a `*Truncated` flag on a short body).
    `AShortBody_WritesBackExactlyWhatItsReadConsumed` fails for a lenient model nobody lists and for a listed model
    that no longer reads a short body (it turned strict: take it off, and say so in the commit);
  - `<lane>NeedFields`: a model whose default instance cannot be written (a string that defaults to null);
    `DefaultInstance_RoundTrips` fails for one that throws unlisted, and for a listed one that writes.
  A model whose populated instance does not write fails the short-body test by name (it was skipped before), and the
  test checks at least `ShortBodyFloor` models (lower it only in a commit that deletes models). `TheLanesLists_NameModelsOnce`
  refuses a name that is no model and a model in two lists.
- **Feeding a new-form model** (Phase 4 core step 3): `ZoneWire.Of<Model>(body)` (`Tests/Support/ZoneWire.cs`) writes
  the model's family header with its own sub, then `body` (the model's body only), and throws unless the dispatcher
  would read that packet as that client model; `ZoneWire.OpcodeOf<Model>()` gives the legacy opcode the header reads
  as. A test that fed the legacy request with `ZoneWire.Of<LegacyRequest>(sub + body)`, `Sub8<T>` or `Sub16<T>` keeps
  its bytes when it switches to `ZoneWire.Of<NewModel>(body)` or to `ZoneWire.Of(ZoneMessageOpcode.XBase, sub + body)`;
  `Sub8` / `Sub16` refuse a new-form model.
- **No-sub families keep the test count** (Phase 4 core step 3): `OpcodeCodecTests` generates, per new-form model of a
  family without a sub, the cases its legacy model had (two per client model, one per server model, one per handler),
  so moving a legacy no-sub model (KeepAlive, ClientIsReady, ...) to the new form no longer lowers the count; nothing
  to add by hand. No test names one legacy model as its example any more (`MessageManager_Initialises`,
  `PacketIOTests` pick theirs from the registry).
- **Sub families keep the test count too** (Phase 5 step W3.4): `OpcodeCodecTests` generates the same cases per
  new-form model of a family with a sub (`NewFormSub*`: the header from the family table reads back the model's sub
  and the registry finds the model there, with and without a body; a server model's header is what the legacy codec
  writes for an enum value of the same place; a handler takes a client model), so moving a legacy sub model (one of
  the remaining `LegacyRead` readers) no longer lowers the count either.
- Tests that call a changed signature or a deleted builder move to the model in the same commit
  (`MutualFriendRuleTests` uses `IgnoreSub.Add`); tests that check what reaches a service use a seam
  (`SocialServices.ServiceForTests`).
- `zonewire-encode` (Phase 4 core step 3) counts `ZoneWire.Encode` in `WorldServer/Game/`: game code sends a model with
  `Send` / `SendToAll`, or `SendImmediate` where it called `SendRaw`; it does not turn one into bytes itself. The one
  site left (`Game/Economy/StoreBundles.cs`, L8) is on the allow-list (a decision: it waits for model value equality).
- Lower the ratchets in the same commit. Since step H7b every raw site and raw entry point left is a line of
  `Tests/Architecture/raw-packet-allowlist.txt` or `raw-entry-allowlist.txt`, with its category and reason, and the
  two count baselines have no line: lower the line's count, or take the line off, by hand. A packet that gets its
  handler takes its line off `Tests/Architecture/client-coverage.txt` (ClientCoverageTests says which). Review:

  ```bash
  TEST_FILTER=Raw tools/refactor/buildq.sh test
  TEST_FILTER=ClientCoverage tools/refactor/buildq.sh test
  git diff LandmarkEmulator.Tests/Architecture/*.txt
  ```

- New files under `LandmarkEmulator.WorldServer/`: `python tools/refactor/module_map.py`, then `--check`. On a lane
  branch `tools/refactor/module_map.json` is core's and stays as it is (a lane that adds a handler file leaves it out of
  date until the merge): the orchestrator regenerates it at the merge and commits it there.
- The handler-table golden lists every new model and handler: record the family's files in this commit (below).

### The handler table (in commit B)

The pilots re-recorded the handler-table golden in a tests-only commit B' after commit B, so commit B failed that one
test. That left five red commits on the branch (`tools/refactor/known-red-commits.txt`); since the pre-Phase-4 fixups
commit B records the table itself, and every commit is green:

```bash
GOLDEN_RECORD=1 TEST_FILTER=HandlerTableGolden tools/refactor/buildq.sh test
git status --short LandmarkEmulator.Tests/Golden/Handlers         # only the family's files (Golden/Handlers/README.md)
git diff LandmarkEmulator.Tests/Golden/Handlers                   # only added lines (and moved declaring types)
```

The table is one file per family (`Golden/Handlers/0x<base>-<Family>.txt`), and one per lane for the subs of a family
that another lane owns (`0x<base>-<Family>-<lane>.txt`, from `tools/refactor/packet-owners.tsv`), so a lane records
only its own files; `lane_check.py` refuses another lane's. This is the one golden commit B may change (with the parser's, below): it lists the
attributes, not what the server sends. The commit message lists every changed line. A removed line is a lost opcode:
the legacy handler of a family that still has a switch stays. Every other golden stays unchanged in commit B.

### The parser golden (in commit B, when a dump decodes)

`Golden/Parser/` pins how the capture parser decodes the dumps in `Tests/Data/PacketDumps` (per dump the opcode line
and the model's JSON), one file per family, named like the handler-table golden
(`Golden/Parser/0x<base>-<Family>[-<lane>].txt`) and owned by the lane that owns the dump's packet (Phase 4 core step
2; it was one core file, so every lane had to have it accepted by hand at its merge). A server-to-client model for a
packet one of the dumps holds changes how the parser reads that dump (Phase 4 core-unblock, the first: Prop 0xED sub
0x0A `PropListReply`, dump `145-PropBase`): the legacy `SubRequestN` form showed `"SubOpcode"` and the body, the model
shows its fields. Record it in commit B with `GOLDEN_RECORD=1 TEST_FILTER=ParserGolden`, check that only your family's
file changed (`git status --short LandmarkEmulator.Tests/Golden/Parser`), that only that dump's block changed and that
the bytes are the same (a long JSON is pinned by length and hash: the length difference must be exactly the removed or
added lines), and list it in the commit message. `lane_check.py` accepts the change because the file is yours; a file
named for another lane is refused (the rule of the handler-table files).

### The conformance golden

`Golden/Conformance/PacketDumps.txt` (`Packets/ConformanceGoldenTests`, step W3.7) is the parser's `conformance`
report of the same dumps: each decoded by its model, written again by that model and compared with the capture. A
commit that changes it (a new model that decodes a dump, a layout fix traced in the client) re-records it on purpose
and lists the changed lines; a structural commit leaves it unchanged. A mismatch it shows is a lead, not fixed in Part 1.

### The packet catalog (in commit B)

The pages of `docs/packets/` other than this recipe are generated by the parser's `catalog` verb
(`LandmarkEmulator.Parser/ZoneCatalog.cs`): one page per family with a model, `0x<base>-<Family>.md` (base in four hex
digits, the `ZoneBase` name), and the index `README.md`. Each page shows the family's header (base, sub width, header
length, whether the width is checked, stats name), then a table of its models (sub, sub constant name, direction, class,
layout) and a section per model: its form and direction, its source file and the notes of its XML docs.
The layout line is the first `<c>{…}</c>` after the word "Layout" in the class summary (else the first `<c>{…}</c>`),
so write a model's layout that way. The client functions and addresses the docs name (`FUN_…`, `DAT_…`, 0x14… image
addresses, also partly masked as `FUN_140001xxx`) and the references into the private research notes (paths under
`trace/` or `re/`, a trace note named by its file, a decompile part line `part_NNNN ~N`) are left out: a parenthesised
or bracketed group that holds one goes whole, so keep such references in their own parentheses (the pages print none,
whatever the source holds).

A commit that adds, moves, retires or re-documents a model regenerates the pages from the repository root:
`dotnet run --project LandmarkEmulator.Parser -- catalog` (it deletes the page of a family left with no model;
`--check` only compares). `Packets/PacketCatalogTests` fails while a page differs and names the files. A family's page
belongs to the lane of the family row in `tools/refactor/packet-owners.tsv`, like its parser golden; the index is the
core's.

### What the pilot already did in the core

Lanes need none of this again; it is listed so a reviewer knows why it is there:

- `ZonePacket`: a new-form packet's `Opcode` is the legacy opcode its header starts with, so the send path's opcode
  checks and log lines (`WorldSession.SendPacket`) treat a moved family as before; the header is what is written.
- `WorldSession.DispatchNewForm` logs the legacy path's "Received Zone packet" debug line once a model or a fallback
  has the packet, so the sweep golden's log counts do not move.
- The dispatcher leaves a packet shorter than its family's header to the legacy path when the family has no
  `[ZoneFamily]` class.
- Tests: `FakeWorld.Feed`'s check asks the dispatcher first; `FakeWorld.Outgoing` shows a new-form packet as the legacy
  send queued it (legacy opcode, then the sub and the body); the legacy-only table tests (`OpcodeCodecTests`,
  `MessageManagerRegistrationTests`, `SubSweepGoldenTests.TheTable_HasEveryFamilyTheServerReads`) know the new forms.
- The social service imports `Protocol.Zone` and `Protocol.Zone.Messages` and has `SendTo(OnlineCharacter,
  ZoneMessage)`; `ZoneMessage.TryRead<T>` reads a forwarded body.

## Verification of every commit

| Check | How |
|---|---|
| Build, no new warnings | `tools/refactor/buildq.sh build --artifacts <dir>` of the committed tree; the distinct warning lines equal the previous step's |
| Tests | `tools/refactor/buildq.sh test`, forward and `TEST_ORDER=reverse`: 0 failed, 0 skipped, the count not lower, on every commit (A and B) |
| Goldens | `git diff <base> -- LandmarkEmulator.Tests/Golden` shows only the new family folder (A) and the family's handler-table and parser files (B) |
| Ratchets | lowered in commit B, never raised |
| Packet catalog | `dotnet run --project LandmarkEmulator.Parser -- catalog --check` (or `Packets/PacketCatalogTests`): the family's page regenerated in the commit that changed its models |
| IL | an IlCompare of the previous and the new Release builds lists only the changed send sites, readers, handlers and the new types (no identical IL is claimed for a family move) |

Things only the client can prove (the client shows the line, the list, the Blocked window) are listed with the commit
for the in-game check at the end of the rework.

## Retire (later)

When a family has no legacy sub left: delete its `SubRequestN` request model and its legacy handler, and (for a
family whose switch the lane owns) the `[ZoneSubFallback]`, so the generated default takes over with the same
`StatsName`. Keep a fallback that still does what the old code did for an unknown sub (a debug line, an unanswered
count), so the sweep golden stays unchanged. The worked example is FirstTimeEvent 0x6D (Phase 4 core-unblock): only
the empty `FirstTimeEventRequest` was deleted, the family class and its fallback stay. In the same commit:

- the sweep's width check (`SubSweepGoldenTests.TheTablesWidths_AreWhatTheServerReads`) reads a family without a
  legacy model from `ZoneFamilies` once the family has a `[ZoneFamily]` class or client models: nothing to change;
- `Packets/RetiredFamilyTests` finds the family by itself and adds four cases for it (no legacy reader, every sub is
  the dispatcher's with a body and with an empty one, a short header is dropped), which take the place of the legacy
  model's three `OpcodeCodecTests` cases and its `ModelRoundTripTests` hostile-input case (Phase 4 core step 3 added the
  fourth: retiring ChatRequest lowered the count by one), so the count does not fall; a legacy model with a legacy
  handler (one more `OpcodeCodecTests` case) needs a test of its own in the same commit;
- take off any test that named the model (`FakeWorldWireTests` no longer does). (The lanes' `SubWidths` arrays of
  `PacketLayoutTests` and their `FamilyRequests_ReadTheirSubWidth` fact went in Phase 5 core step 5, with the last
  `SubRequest8/16/32` carrier);
- remove the file from `lanes.tsv` (or let `--record` do it at the merge) and from the family row's `files` column in
  `packet-owners.tsv` if it is named there (orchestrator; say so in the commit);
- record the family's handler-table golden: one removed line, the legacy model's. When that line sits in another
  lane's slice (`Golden/Handlers/0x<base>-<Family>-<lane>.txt`, the slice of the lane that owns the sub; L10's
  `PlayerUpdateSetEnabledRequest` sat in L3's PlayerUpdate slice), the retiring lane removes it there itself: a lane
  may remove the handler-table line of its own deleted model from another lane's slice, and nothing else in that slice
  may change (no other line removed or changed, none added). `lane_check.py --lane` checks it (`check_retired_lines`:
  the removed lines must be "message" lines of classes declared in the files the lane deleted in the same range);
- retiring a non-model `IReadable` carrier (a legacy raw-body request that is not a `ZoneMessage`, such as
  `PlayerUpdateSetEnabledRequest` or `ClientPcDataRequest`) loses its `ModelRoundTripTests` `AllReadable` case with
  the class, and `RetiredFamilyTests` only covers a family whose every legacy model went: the retiring commit adds a
  test of its own (no legacy reader for the opcode, the dispatcher's model reads the sub's bodies), so the count does
  not fall.

## Wave D (Phase 5, the cross-lane sites)

Wave D converts the sites a lane could not convert on its own because two lanes meet there: one lane's code calls a
member, sends a model or pins a builder of another's. Phase 5 core step 4 prepared it: no path is lent any more
(`tools/refactor/lane-exceptions.tsv` has only its header, `LENDS_LANE_FILES` is empty), so every lane works in its own
`lanes.tsv` files again, `Friends.cs`, `Emotes.cs`, the `AdminCommands*` / `DevCommands*` files and the rest of L13's
old block included. The work runs in three sub-waves; the lanes of one sub-wave run in parallel and all of them merge
before the next starts, so a lane only ever builds on members that are already on `rewrite`.

- **D1, providers.** A lane adds the typed members other lanes need: a system method that takes the `Player` and typed
  values, a model or its factory (`Of(...)`), a values API in place of a byte builder. It keeps every old member another
  lane still calls, unchanged and unmarked (no `[Obsolete]`, see "No `[Obsolete]` on a member another lane calls"),
  with a one-line comment `// Kept for <lane>: <caller file> calls it until D2.` (or `until D3` for a test that pins it),
  and lists each one in `notes/<lane>.md` and the lane report under "kept for other lanes" (member, caller file, the
  lane that moves off it). In D1 a lane also converts its own sites with models that already exist.
- **D2, callers.** A lane switches its sites onto the merged D1 members and moves its own tests off other lanes' byte
  builders onto the models (`ZoneWire.Of<Model>(body)`, `Golden.MatchPackets` of what the model sends). Its legacy
  switch cases that a D1 model and handler made unreachable go now ("the caller switches").
- **D3, deletions.** A lane deletes the members it kept only for other lanes once nothing calls them (search the whole
  tree, tests included), and retires its legacy request classes and fallbacks by "Retire" above (wave D's list:
  `HudRequest`, `UiRequest` L12, `ConstructionRequest` L7, `TargetRequest` L9, `MailRequest` (the L1b carrier),
  `FotomatRequest` L8, `PlayerUpdateLoading`, `PlayerUpdateSetEnabledRequest` L10; all retired: the last one,
  `PlayerUpdateSetEnabledRequest`, went in Phase 5 core step 5 (L10's saved patch); that step also retired
  `ClientPcDataRequest` and `ClientBeginZoningLegacyRead` and deleted the last `SubRequest8/16/32` carriers; step
  W3.8 retired `ClientUpdateZonePopulationLegacyRead` and moved the last legacy zone handlers, KeepAlive, ClientLogout
  and CharacterSelectSessionRequest, onto new-form models, so `OpcodeCodecTests.NoZoneHandler_IsLegacy` now pins that
  no zone handler is legacy).
- **Never across the line.** A provider never deletes a member another lane still calls and never changes its
  signature (it adds an overload instead). A lane never edits another lane's test that pins one of its builders: it
  keeps the builder until D3, when that lane's test has moved in D2 (`lane_check.py --lane <lane>` refuses the edit of
  another lane's test; the build catches a deleted member someone still calls).
- **A client-to-server model lands with its handler.** The dispatcher takes a sub the moment a `ToServer` model exists
  for it: the body is read by the model, and without a handler the packet is counted unanswered
  (`ZoneDispatchOutcome.NoHandler`), so the legacy switch case stops running and well-formed sweep rows move. So a
  `ToServer` model never goes in without its bare `[ZoneMessageHandler]`, in the same commit, by the lane that owns the
  sub's row in the packet-owner tables. The handler calls the system method the legacy case called, which may be
  another lane's (calling a public member is no edit; a private one gets a typed public entry from its lane in D1
  first). That commit records the sub's cases in the family's sub-sweep golden even when another lane owns the file
  (`lane_check.py` accepts the cases of the lane's own subs there and nothing else; tools/refactor/README.md, "Lane
  ownership"), its own handler-table slice `Golden/Handlers/0x<base>-<Family>-<lane>.txt`, and lists the changed sweep
  rows (malformed input only, as everywhere). The owner of the old switch case deletes it in the next sub-wave.
- **Decided for wave D (Phase 5 core step 4).**
  - Claims 0x43 SetAdvetureMode (owner row L6): L6 writes the `ToServer` model and its handler (it calls
    `Claims.SetAdventureStatus(Player, ulong, uint)`, already public) and records sub 0x43's cases in L2's
    `Golden/Sweep/0x00F9-ClaimsBase.txt`; the row `0x43 empty` is approved under the malformed-only rule (the commit
    lists it). L2 then deletes the 0x43 case of `Claims.HandleRequest`. Claims 0x41 SubmitContestEntry (L8) goes the
    same way.
  - The dev command `vault` without `a` (`Game/Operations/DevCommands.Items.cs`, L12) stays raw: its {u16 0, u64} body
    has no model field. It is on the raw-site allow-list `Tests/Architecture/raw-packet-allowlist.txt` with a `dev`
    reason (step W3.6; before, it was named in the reason lines of `raw-packet-sites.txt` and stayed in L12's count); `vault a` is `CommandInteractionVault`'s layout and may move.
  - The admin sub sweep `Golden/Sweep/Admin/0x001E-CommandBase.txt` is L12's (the admin commands are L12's
    `Operations` files); the plain Command sweep stays L13's.
  - Owner rows: Ability 0x27 sub 0x1 AbilityCastAttempt has a `C>S` and an `S>C` row (L9: a `ToServer` and a
    `ToClient` model both fit); Command 0x1E subs 0x430 / 0x4EA are `C>S`; Inventory 0x2D sub 0x18 is `S>C` for L5
    (sent at `Game/Sessions/ZoneIn.cs`, where L12's site moved onto L5's model in D2; no `Tests/Data/server-subs/L5.tsv`
    row is needed, and one would be refused, because the client's packet-id table does not list base 0x2D at all).
- **Other core files a wave D change may touch:** the gallery world filter (`CharacterContext.GalleryWorldId`) applies
  to the gallery listing pages, `Commerce.IsOnGallery` and the duplicate-listing check only; a new query on
  `player_studio_product` that can meet another world's listing reads with `IgnoreQueryFilters()` unless it is one of
  those, and `Tests/Database/GalleryWorldFilterTests.cs` (core) mirrors each one (say in the report which query to add).
  A new definition kind goes on the lane's pending list again (`data/definitions/pending/<lane>.txt`; the manifest is
  the core's). A change to dev or admin commands or settings is checked with `python tools/wiki_reference.py --check`:
  no finding, and the pages it would change listed in the report (the `wiki/` pages are the core's, which regenerates
  them after the merge). The comment lines right under a dev command's `case "<name>":` are its wiki description, so a
  note about the code goes further down, at the lines it is about.
