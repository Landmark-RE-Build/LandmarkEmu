# Network/Handlers

The world server's packet handlers: the thin layer between a decoded client message and the game system that acts on it
(docs/refactor-plan.md, "Handlers"). Every zone packet the client sends that the server answers enters the game through
one method here; the family list at the end says which class takes which family.

## Where a handler lives

- **One sub-folder per game module**, with the module names of `Game/` (`Sites/ClaimsHandler.cs` calls into
  `Game/Sites/`), plus `Core/` for what belongs to no single module: the cross-module family Command 0x1E (the part of
  `CommandHandler` no other module owns), PlayerUpdateManagedPosition 0xC7, the movement channel (`MovementHandler`) and
  the groups named by connection phase rather than by game system: `ZoneInHandler` (client ready, finished loading,
  synchronization, game time sync), `ClientStateHandler` (keep-alive, locale, client log / metrics / initialisation
  details) and `TelemetryHandler`. There is no "Misc" handler: every message has a home by family or by phase. Each
  sub-folder's `README.md` says what goes there.
- **One class per family**, `public static class <Family>Handler`, named after the family's `ZoneBase` name. A family
  whose subs belong to several modules keeps one class with a part file in each module's folder,
  `<Family>Handler.<Module>.cs` (`Social/CommandHandler.Social.cs`, `Combat/PlayerUpdateHandler.Combat.cs`), so each
  module's code is found under its own name; the packet owners are in `tools/refactor/packet-owners.tsv`.
- **One flat namespace**, `LandmarkEmulator.WorldServer.Network.Handlers`, in every folder, so a move between folders
  changes no code. `Tests/Architecture/HandlerLocationTests` checks the namespace, the folder rule and that no handler
  is in game code; its allow-list of older flat files (`handler-locations.txt`) is empty and stays empty.

## How a packet reaches its handler

`WorldSession.Receive` (`Network/WorldSession.Network.cs`) asks, in this fixed order:

1. **The PositionUpdate channel**: every movement packet goes to the pre-dispatch stage `PositionUpdateChannel`
   (`MovementHandler.Position`), and nothing else sees it.
2. A zone packet is counted (`OpcodeStats.Received`), then the stage **`BeforeOpcode`** sees the whole packet: the
   WorldEditing 0x10C build-cursor relay (`WorldEditingHandler.Cursor`).
3. For an opcode the legacy codec knows, the stage **`BeforeModel`**: the telemetry and external-service reports
   (`TelemetryHandler.Report`), recorded before any model is read.
4. **The dispatcher** (`Protocol/Zone/ZoneDispatcher.cs`): it reads the family header (base, then the sub in the width
   `Protocol/Zone/ZoneFamilies.cs` gives), finds the client model of (family, sub, `ToServer`) in the registry, reads it
   and calls the `[ZoneMessageHandler]` method that takes that model type. A sub with no model goes to the family's
   `[ZoneSubFallback]` method as a `SubMessage` (its sub and body), which does what the server always did with it (logs
   it, counts it unanswered). A model with no handler is counted unanswered; a body its model cannot read is dropped
   with a warning; bytes a model leaves unread are a "Failed to read entire contents" warning.
5. A packet the dispatcher does not know: an opcode the codec does not know goes to the stage `UnknownOpcode`
   (`WorldEditingHandler.UnknownOpcode`) and is otherwise counted unanswered; a known one goes to the legacy opcode
   path (`HandleZonePacket`), which has no handler left since the legacy handler form went (rewrite step W3.5): a
   packet it has no model for is logged as unreadable, one it reads is counted unanswered.

## Writing a handler

- **The method:** `[ZoneMessageHandler] public static void <Name>(WorldSession session, <Model> message)`, bound by the
  model's type (one handler per model; the dispatcher refuses a second at start-up). `<Name>` is the message's name
  without its family prefix and its `Request` / `Packet` suffix. The model is a client-to-server model of
  `LandmarkEmulator.Protocol` (`Protocol/Zone/Messages/<Family>/`, `[ZoneMessage(ZoneBase.X, XSub.Y, Direction.ToServer)]`).
- **Thin:** a handler branches only on the message's own fields (a lenient model's `Truncated`, an optional field),
  calls exactly one system method in `Game/<Module>/` with `session.Player` and typed values, and may send the direct
  reply built from that call's result. No loops over players, no database access, no packet reader, no raw byte arrays;
  game rules and permission checks live in the system, never here. The game never sees the `WorldSession`
  (`Tests/Architecture/GameNamesNoWorldSessionTests`).
- **The family class:** a class that takes a family's subs without models carries `[ZoneFamily(ZoneBase.X)]` (the family
  is declared once; its width and stats name are only in `ZoneFamilies.cs`) and has the `[ZoneSubFallback]` method,
  usually `Other(WorldSession session, SubMessage message)`.
- **Pre-dispatch:** `[ZonePreDispatch(ZonePreDispatchStage.X)]` on a `public static bool` method that returns true when it
  took the packet; one per stage.
- **Adding one:** the model, its owner row and its tests come first (docs/packets/recipe.md). Then the handler in its
  family's class, the line of the packet taken off `Tests/Architecture/client-coverage.txt`, and the handler-table golden
  and the family list below re-recorded in the same commit (`GOLDEN_RECORD=1 tools/refactor/buildq.sh test`).

## The families

Generated from the handler attributes by `LandmarkEmulator.Tests/Handlers/HandlerReadmeTests.cs` (the same scan writes
the handler column of docs/protocol.md 1.3), so do not edit it by hand: a commit that adds, moves or removes a handler
records it again with `GOLDEN_RECORD=1`. "Messages" counts the family's `[ZoneMessageHandler]` methods; "Fallback" is
the family's `[ZoneSubFallback]` method. Which sub each method takes is in the handler-table golden
(`LandmarkEmulator.Tests/Golden/Handlers/0x<base>-<Family>.txt`). The telemetry families' handlers (`TelemetryHandler`)
are listed although the `BeforeModel` stage takes their packets first: they are reached once a family leaves the
telemetry intercept (docs/packets/recipe.md, "Telemetry families").

<!-- generated: the family list (LandmarkEmulator.Tests/Handlers/HandlerReadmeTests.cs; GOLDEN_RECORD=1 rewrites it) -->
| Base | Family | Sub | Handlers (module folder) | Messages | Fallback |
|---|---|---|---|---|---|
| 0x1 | Notifications | u32 | `NotificationsHandler` (Social) | 3 | `NotificationsHandler.Other` |
| 0x3 | PreferencePacket | none | `PreferencePacketHandler` (Characters) | 1 | - |
| 0xD | ClientFinishedLoading | none | `ZoneInHandler` (Core) | 1 | - |
| 0x10 | ClientIsReady | none | `ZoneInHandler` (Core) | 1 | - |
| 0x13 | Chat | u16 | `ChatHandler` (Social) | 3 | `ChatHandler.Other` |
| 0x14 | ClientLogout | none | `CharacterSelectHandler` (Sessions) | 1 | - |
| 0x1E | Command | u16 | `CommandHandler` (Core, Social) | 58 | `CommandHandler.Other` |
| 0x24 | Combat | u16 | `CombatHandler` (Combat) | 3 | `CombatHandler.Other` |
| 0x26 | PlayerUpdate | u32 | `PlayerUpdateHandler` (Characters, Combat, Fixtures) | 13 | - |
| 0x27 | Ability | u16 | `AbilityHandler` (Combat) | 12 | - |
| 0x2B | Groups | u8 | `GroupsHandler` (Social) | 13 | `GroupsHandler.Other` |
| 0x2C | Encounter | u16 | `EncounterHandler` (Combat) | 5 | `EncounterHandler.Other` |
| 0x2D | Inventory | u16 | `InventoryHandler` (Inventory) | 12 | `InventoryHandler.Unknown` |
| 0x32 | Ui | u8 | `UiHandler` (ClientUi) | 1 | `UiHandler.Other` |
| 0x37 | GameTimeSync | none | `ZoneInHandler` (Core) | 1 | - |
| 0x3E | Trade | u8 | `TradeHandler` (Social) | 6 | `TradeHandler.Other` |
| 0x42 | Recipe | u32 | `RecipeHandler` (Production) | 8 | `RecipeHandler.Unknown` |
| 0x45 | InGamePurchase | u16 | `InGamePurchaseHandler` (Economy), `InGamePurchaseSitesHandler` (Sites) | 16 | `InGamePurchaseHandler.Other` |
| 0x4D | Friend | u8 | `FriendHandler` (Social) | 1 | `FriendHandler.Other` |
| 0x55 | BugSubmission | u16 | `BugSubmissionHandler` (Operations) | 1 | `BugSubmissionHandler.Other` |
| 0x56 | ClaimReportSubmission | u16 | `ClaimReportSubmissionHandler` (Operations) | 1 | `ClaimReportSubmissionHandler.Other` |
| 0x5B | SetLocale | none | `ClientStateHandler` (Core) | 1 | - |
| 0x63 | KeepAlive | none | `ClientStateHandler` (Core) | 1 | - |
| 0x6B | ClientMetrics | none | `ClientStateHandler` (Core) | 1 | - |
| 0x6D | FirstTimeEvent | u8 | `FirstTimeEventHandler` (Progression) | 3 | `FirstTimeEventHandler.Other` |
| 0x6F | ClientLog | none | `ClientStateHandler` (Core) | 1 | - |
| 0x75 | AddClientPortraitCrc | none | `AddClientPortraitCrcHandler` (Economy) | 1 | - |
| 0x77 | CommerceSessionRequest | none | `CommerceSessionHandler` (Economy) | 1 | - |
| 0x7C | ZoneSafeTeleportRequest | none | `ZoneSafeTeleportHandler` (World) | 1 | - |
| 0x83 | Guild | u16 | `GuildHandler` (Social) | 13 | `GuildHandler.Other` |
| 0x8B | ClientLuaMetrics | none | `TelemetryHandler` (Core) | 1 | - |
| 0x91 | Inspect | u8 | `InspectHandler` (Characters) | 2 | `InspectHandler.Other` |
| 0x92 | Achievement | u8 | `AchievementHandler` (Progression) | 1 | `AchievementHandler.Other` |
| 0x94 | PlayerTitle | u8 | `PlayerTitleHandler` (Progression) | 1 | `PlayerTitleHandler.Other` |
| 0x98 | Fotomat | u8 | `FotomatHandler` (Economy) | 2 | `FotomatHandler.Other` |
| 0x9A | ActionManager | u8 | `ActionManagerHandler` (Inventory) | 4 | `ActionManagerHandler.Unknown` |
| 0xA0 | Activity | u8 | `ActivityHandler` (Sessions) | 1 | `ActivityHandler.Other` |
| 0xA1 | Mount | u8 | `MountHandler` (Characters) | 1 | `MountHandler.Other` |
| 0xA2 | ClientInitializationDetails | none | `ClientStateHandler` (Core) | 1 | - |
| 0xA7 | Rating | u8 | `RatingHandler` (Economy) | 3 | `RatingHandler.Other` |
| 0xB5 | Target | u16 | `TargetHandler` (Combat), `TargetRequestSetTargetHandler` (Characters) | 2 | `TargetHandler.Other` |
| 0xB9 | Voice | u8 | `VoiceHandler` (Social) | 1 | `VoiceHandler.Other` |
| 0xC3 | Synchronization | none | `ZoneInHandler` (Core) | 1 | - |
| 0xC7 | PlayerUpdateManagedPosition | none | `PlayerUpdateManagedPositionHandler` (Core) | 1 | - |
| 0xCE | WallOfData | u8 | `TelemetryHandler` (Core) | 4 | - |
| 0xD0 | ClientInGamePurchase | none | `ClientInGamePurchaseHandler` (Economy) | 1 | - |
| 0xDC | HudManager | u8 | `HudManagerHandler` (ClientUi) | 1 | `HudManagerHandler.Other` |
| 0xDD | ClientPcData | u8 | `ClientPcDataHandler` (ClientUi) | 3 | `ClientPcDataHandler.Other` |
| 0xEA | AreaDefinition | u32 | `AreaDefinitionHandler` (Games) | 4 | - |
| 0xEC | TerrainCell | u32 | `TerrainHandler` (Terrain) | 2 | - |
| 0xED | Prop | u8 | `PropHandler` (Fixtures) | 16 | `PropHandler.Other` |
| 0xF0 | Template | u8 | `TemplateHandler` (Construction) | 8 | `TemplateHandler.Other` |
| 0xF4 | VoxelConstruction | u8 | `VoxelConstructionHandler` (Construction) | 5 | `VoxelConstructionHandler.Other` |
| 0xF5 | Palette | u16 | `PaletteHandler` (Construction) | 3 | `PaletteHandler.Other` |
| 0xF6 | CharacterSelectSessionRequest | none | `CharacterSelectHandler` (Sessions) | 1 | - |
| 0xF8 | Mail | u32 | `MailHandler` (Social) | 6 | `MailHandler.Other` |
| 0xF9 | Claims | u8 | `ClaimsContestHandler` (Economy), `ClaimsHandler` (Sites), `ClaimsSetAdvetureModeHandler` (Games) | 24 | `ClaimsHandler.Other` |
| 0xFB | LootPinata | u8 | `LootPinataHandler` (Npc) | 2 | `LootPinataHandler.Other` |
| 0xFC | Teleport | u8 | `TeleportHandler` (World) | 9 | `TeleportHandler.Other` |
| 0xFD | UpdatePropInteractionState | none | `UpdatePropInteractionStateHandler` (Fixtures) | 1 | - |
| 0xFF | Chest | u32 | `ChestHandler` (Fixtures) | 2 | `ChestHandler.Other` |
| 0x104 | SocialShare | u8 | `TelemetryHandler` (Core) | 2 | - |
| 0x105 | HeroicMovement | u8 | `HeroicMovementHandler` (Combat) | 5 | `HeroicMovementHandler.Other` |
| 0x107 | MarketplaceImage | u16 | `MarketplaceImageHandler` (Construction) | 1 | `MarketplaceImageHandler.Other` |
| 0x109 | ProceduralDataMonitorUpdateRequest | none | `ProceduralDataMonitorHandler` (Operations) | 1 | - |
| 0x10B | ItemReview | none | `TelemetryHandler` (Core) | 1 | - |
| 0x10D | InstancedGame | u32 | `InstancedGameHandler` (Games) | 11 | `InstancedGameHandler.Other` |
| 0x111 | GameScripting | u8 | `GameScriptingHandler` (Games) | 11 | `GameScriptingHandler.Other` |
| 0x112 | ClaimVendor | u32 | `ClaimVendorHandler` (Economy) | 4 | `ClaimVendorHandler.Other` |
| 0x113 | WarpNetwork | u32 | `WarpNetworkHandler` (World) | 1 | `WarpNetworkHandler.Other` |
| 0x114 | CorrectNpcHeights | none | `CorrectNpcHeightsHandler` (Npc) | 1 | - |
| 0x117 | Tool | u8 | `ToolHandler` (Construction) | 1 | `ToolHandler.Other` |
| 0x11C | CharacterCustomization | u8 | `CharacterCustomizationHandler` (Characters) | 2 | `CharacterCustomizationHandler.Other` |

| Pre-dispatch stage | Handler (module folder) |
|---|---|
| PositionUpdateChannel | `MovementHandler.Position` (Core) |
| BeforeOpcode | `WorldEditingHandler.Cursor` (Construction) |
| UnknownOpcode | `WorldEditingHandler.UnknownOpcode` (Construction) |
| BeforeModel | `TelemetryHandler.Report` (Core) |

73 families, 339 message handlers, 45 family fallbacks, 4 pre-dispatch stages. Known, not answered: `LandmarkEmulator.Tests/Architecture/client-coverage.txt` lists 179 client packets (fallback 77, unread 102).
<!-- generated: end of the family list -->

## Known, not answered

The client packets the server takes no handler for are listed in `LandmarkEmulator.Tests/Architecture/client-coverage.txt`
(rewrite step H7b, `Tests/Architecture/ClientCoverageTests`), one line each with what the receive path does instead:
`fallback` (the family's fallback gets it), `unread` (nothing reads it: counted unanswered), `nohandler` (a model reads
it, no handler takes it) or `legacy` (only the legacy path reads it). The list may only shrink: a packet that gets a
handler takes its line off in the same commit, and a packet that loses its handler fails the test until it is listed.
