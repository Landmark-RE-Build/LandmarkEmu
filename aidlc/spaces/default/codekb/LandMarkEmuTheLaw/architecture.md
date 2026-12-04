# Architecture

## Architecture Analysis

### System Overview

LandmarkEmu is a **multi-process game-server suite** sharing MariaDB/MySQL character and auth databases. The primary play path is **AuthServer (login UDP) → WorldServer (zone binary protocol)**. Optional split services (Gateway, Social, Commerce, EnvServer, WorldChannel) mirror live’s service boundaries and can run in Docker. Shared libraries hold protocol codecs, game-table loaders, and cross-cutting appearance helpers. Client tooling (LaunchPad, ClientLaunch, PatchPacks) and LandmarkLocal sit beside the servers for patching and solo hosting.

### Architectural Style

**Modular monolith services** (each process is a .NET executable) with **shared libraries** and **EF Core persistence**. Not microservices-by-default: WorldServer embeds most gameplay; remote services are opt-in.

### Component Relationships

```mermaid
flowchart LR
  Client[Landmark Client 0.695]
  LP[LaunchPad / LandmarkLocal]
  Auth[AuthServer]
  World[WorldServer]
  DB[(Auth + Character DB)]
  Env[EnvServer optional]
  Social[SocialServer optional]
  Commerce[CommerceServer optional]
  GW[Gateway optional]

  LP --> Client
  Client -->|Login UDP| Auth
  Auth --> DB
  Client -->|World protocol| World
  World --> DB
  World -.-> Env
  World -.-> Social
  World -.-> Commerce
  Client -.-> GW
```

Text fallback: Client authenticates via AuthServer against the auth/character DB, then connects to WorldServer for gameplay. World may call Env/Social/Commerce when enabled. LaunchPad/LandmarkLocal launch and patch the client.

### Data Flow

1. **Create**: Client → `CharacterCreateRequest` (profile, gender, race, customisations, `StartingOutfit`) → Auth persists `CharacterModel` (+ items later on first World login).
2. **Select**: Client → `CharacterSelectInfoRequest` → Auth loads characters and **worn Char_ attachments from equipped items**.
3. **Zone-in**: World builds `Inventory` (starter kit if first empty inventory), `SendSelfToClient` (appearance, items, loadouts), streams props/terrain.

### Key Design Decisions

- Packet layouts reverse-engineered from the 0.695 client; comments cite FUN_ offsets.
- Item definitions from captured CommandBase dump; appearances via `ItemAppearances` + `Cosmetics`.
- Starter kit once per character (`Unlocks.StarterKitGiven`); empty inventory alone does not re-grant.
- Character-select clothing is **derived from equipped inventory**, not a separate cosmetic blob.

### Improvement Opportunities

- Complete the create-gear persistence/grant path (Auth save + model/EF + `GiveStarterKit` + hotbar).
- Keep migration, model, and grant logic in one change set so DB columns are never orphaned.

## Interaction Diagrams

### Character create → first zone-in → character select (bug path)

```mermaid
sequenceDiagram
  participant C as Client
  participant A as AuthServer
  participant DB as Character DB
  participant W as WorldServer

  C->>A: CharacterCreateRequest (StartingOutfit 1|2|3)
  Note over A: Parses StartingOutfit; TODO Add Outfit — not saved
  A->>DB: Insert CharacterModel (no startingOutfit / no gear items)
  A-->>C: CharacterCreateReply Success
  C->>W: World login / zone-in
  W->>W: Inventory.GiveStarterKit (tools/boots/hook only)
  Note over W: CharCreateGear mapping unused
  W-->>C: SendSelf + equipped tools look
  C->>A: CharacterSelectInfoRequest
  A->>DB: Load character + items
  A-->>C: Select payload WornAttachments from equipped Char_ only
  Note over C: Chosen type not visible in inventory, clothing, or select
```

Text fallback: Create request carries gear-set id but Auth does not persist it; World starter kit omits CharCreateGear items; select screen only shows equipped Char_ clothing, so the three-type choice never appears.
