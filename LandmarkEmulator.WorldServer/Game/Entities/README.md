# Game/Entities

The game's entities as types: the `Player` (the player's state and code; its `WorldSession` is the connection), the
entity interfaces the creatures, pets and placed props share, and the helpers every entity uses. The Player work
(rewrite steps P1-P6) filled it: step P1a added the interfaces and the shared helpers, step P2 the `Player` as a
facade over its session, steps P3a-P3f moved the player's state and code in (`WorldSession` forwarded back), and step
P6 removed the session's forwarders, the collection bridges and the two temporary conversions.

Namespace: `LandmarkEmulator.WorldServer.Game.Entities`, a global using of the WorldServer and Tests projects (since
step P1a, together with its first types).

What lives here (docs/refactor-plan.md, "The Player entity"; "planned" = a later step adds it):

| File | What it holds |
|---|---|
| `IEntity.cs` | `IEntity`, `IMobile`, `ILiving`, `ISpawnable`, `EntityKind` (P1a; implemented from P2 / P7 on) |
| `EntityGuids.cs` | every guid range in one table, each with the mask its system tests; `KindOf(guid)`, `Is<Kind>(guid)` (P1a; the systems' `GuidBase` constants are defined as these) |
| `TransientIds.cs` | the shared transient-id counter (P1a, from `PlayerManager`; every entity draws from `TransientIds.Next()`, since P6 without `PlayerManager.AllocateTransientId`) |
| `EntityPackets.cs` | `Remove(guid)`, removing an entity from clients (P1a; the sites switch in P7); shared spawn helpers later |
| `WorldFrame.cs` | the remote frame offset, local <-> remote frame (P1a; `WorldSession.RemoteFrameOffset` read it until P6) |
| `NpcEntity.cs` | the abstract base with the fields `Creature` and `Pet` share (P7, lane L10; moved here from `Game/Npc/` in Phase 4 core step 3, namespace `Game.Entities`) |
| `Player.cs` | constructor, session, the connection facts and sending (forwarded to the session), identity, `IEntity` / `ISpawnable`; every initialised field. P2 generated it as forwarders to the session; since P3a it is hand-edited (identity is real code); P6 removed the two temporary implicit conversions |
| `Player.<Concern>.cs` | `Movement`, `Zoning`, `Items`, `Appearance`, `ActionBar`, `Profile`, `Client`, `Persistence`, `SelfPacket` (P2: forwarders; P3a-P3f: the real code, one concern per step; `Appearance` and `Profile` since P3a, `Movement` since P3b, `Zoning` since P3c, `Items` since P3d, `ActionBar` and `Client` since P3e, `Persistence` and `SelfPacket` since P3f), `Lifecycle` (P3f: the load, the re-attach, the tick, leaving the world). The login packets ahead of SendSelf are in `Game/Sessions/WorldEntry.cs` |

Rules: partial files are `<Class>.<Concern>.cs` with the concern vocabulary of docs/refactor-plan.md ("Partial files
and the size guard"), and every field or auto-property with an initialiser stays in the main file (`Player.cs`) in its
current order (initialisation order).
Game systems take a `Player` (or another entity) and typed values, never a `WorldSession`
(`Tests/Architecture/GameNamesNoWorldSessionTests`: only `Player.cs` names it, for its connection).
