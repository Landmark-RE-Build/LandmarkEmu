# Network/Handlers/Core

Packet handlers that belong to no single game module (rewrite step M4 created the folder): the cross-module family
Command 0x1E, PlayerUpdateManagedPosition 0xC7, the movement channel and the groups named by connection phase rather
than by game system.

- **Command 0x1E** (`CommandHandler`, the family class): the session and command subs (slash commands, AFK, player
  positions, teleports, the client's reports) and the admin subs in `CommandHandler.cs`, the interaction and item subs
  in `CommandHandler.Interaction.cs` (Phase 5 lane L13); every sub without a model goes to its fallback `Other`. A sub
  another module owns (`tools/refactor/packet-owners.tsv`) has its handler in a part file of the class in that module's
  folder, so each module's code is found under its own name: `Social/CommandHandler.Social.cs` (IgnoreRequest, rewrite
  step W0.7, and the social subs).
- **PlayerUpdate 0x26** is not here: its client requests belong to the Characters module,
  `Characters/PlayerUpdateHandler.cs`, with the part files `Combat/PlayerUpdateHandler.Combat.cs` (Respawn) and
  `Fixtures/PlayerUpdateHandler.Fixtures.cs` (SetEnabled).
- **The phase groups:** `ZoneInHandler` (client ready, finished loading, synchronization, game time sync),
  `ClientStateHandler` (keep-alive, locale, client log / metrics / initialisation details; the preference document is
  `Characters/PreferencePacketHandler`), `PlayerUpdateManagedPositionHandler`, and the pre-dispatch stages
  `MovementHandler` (the PositionUpdate channel) and `TelemetryHandler` (the telemetry and external-service reports,
  before any model is read).

All of them are in the one flat namespace of all handlers, `LandmarkEmulator.WorldServer.Network.Handlers` (the folder
is not part of the namespace). There is no "Misc" handler: every message has a home by family or by phase. The rules of
the module folders apply here too (thin handlers, one system call each with `session.Player`, typed models from
`LandmarkEmulator.Protocol`); the family list in `../README.md` names every family whose handler is here.
