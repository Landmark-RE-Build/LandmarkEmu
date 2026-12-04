## Developer Code Scan Results

### Scan Coverage
- **Analyzed deeply**:
  - LandmarkEmulator.AuthServer/Network/Handlers/LoginHandler.cs
  - LandmarkEmulator.AuthServer/Network/Message/Model/CharacterCreateRequest.cs
  - LandmarkEmulator.AuthServer/Network/Message/Model/CharacterSelectInfoReply.cs
  - LandmarkEmulator.Database.Character/Model/CharacterModel.cs
  - LandmarkEmulator.Database.Character/CharacterContext.cs
  - LandmarkEmulator.Database.Character/Migrations/20261106090000_CharacterStartingOutfit.cs
  - LandmarkEmulator.WorldServer/Game/Inventory/Inventory.cs
  - LandmarkEmulator.WorldServer/Game/Inventory/CharCreateGear.cs
  - LandmarkEmulator.WorldServer/Network/WorldSession.cs (zone-in / SendSelf / equipment)
  - LandmarkEmulator.Shared/Game/ItemAppearances.cs
  - LandmarkEmulator.Shared/Game/Cosmetics.cs
  - LandmarkEmulator.Tests/Rules/CharCreateGearTests.cs
  - LandmarkEmulator.Tests/Rules/CharacterSelectAppearanceTests.cs
  - LandmarkEmulator.Tests/Packets/LoginModelTests.cs
  - docs/gameplay.md (inventory / zone-in)
  - research/trace/systems/character.md
  - local/future/char-create-gear-sets.md
  - wiki/Database-Character.md
  - LandmarkEmulator.sln and project csproj files (all packages)
  - README.md
- **Skimmed only**:
  - LandmarkEmulator.WorldServer/Game/ (remaining gameplay systems at directory survey)
  - LandmarkEmulator.Gateway/, LandmarkEmulator.GatewayServer/
  - LandmarkEmulator.EnvServer/, LandmarkEmulator.EnvServer.Core/
  - LandmarkEmulator.SocialServer/, LandmarkEmulator.Database.Social/
  - LandmarkEmulator.CommerceServer/, LandmarkEmulator.WorldChannel/
  - LandmarkEmulator.WebAPI/, LandmarkEmulator.Internal/
  - LandmarkEmulator.LaunchPad/, LandmarkEmulator.ClientLaunch/, LandmarkEmulator.PatchPacks/
  - LandmarkLocal/, LandmarkLocal.Core/
  - LandmarkEmulator.Parser/, LandmarkEmulator.Database/, LandmarkEmulator.Database.Auth/
  - LandmarkEmulator.Tests/ (remaining Rules/Packets/Config)
  - docker/, docs/, wiki/, research/, tools/, NetworkCaptures/
  - CONTRIBUTING.md, .env.example, .github/workflows/ (project CI only)
- **Left out**:
  - **/bin/, **/obj/ (build output beside csproj)
  - gameData/ (gitignored client data)
  - node_modules/, packages/ (none present as source workspaces)
  - .vs/, .idea/
  - LandmarkLocal/run/, artifacts/, server-data/
  - .cursor/, .claude/, .kiro/, .codex/, .aidlc/, .opencode/, aidlc/ (AI-DLC install / workspace)
  - NetworkCaptures packet binaries / large dumps (not opened)

### Packages Found
- LandmarkEmulator.Shared — library — C# — shared protocol, game tables, ItemAppearances, Cosmetics, hosting helpers
- LandmarkEmulator.AuthServer — executable — C# — login UDP, character create/select/delete, zone assignment
- LandmarkEmulator.WorldServer — executable — C# — world session, inventory, building, combat, social hooks
- LandmarkEmulator.Database — library — C# — EF Core + Pomelo MySQL base
- LandmarkEmulator.Database.Auth — library — C# — account / auth schema
- LandmarkEmulator.Database.Character — library — C# — character, items, claims, unlocks
- LandmarkEmulator.Database.Social — library — C# — social DB
- LandmarkEmulator.Gateway / GatewayServer — library/exe — C# — gateway service split
- LandmarkEmulator.EnvServer / EnvServer.Core — exe/library — C# — terrain / environment service
- LandmarkEmulator.SocialServer — executable — C# — social service
- LandmarkEmulator.CommerceServer — executable — C# — commerce / showcase service
- LandmarkEmulator.WorldChannel — executable — C# — world-channel service
- LandmarkEmulator.WebAPI — web library — C# — HTTP admin / auth web API
- LandmarkEmulator.Internal — library — C# — inter-service messages
- LandmarkEmulator.LaunchPad — executable — C# — client patcher / join path
- LandmarkEmulator.ClientLaunch — library — C# — SRP login / GameSession launch helpers
- LandmarkEmulator.PatchPacks — library — C# — patch pack validation
- LandmarkEmulator.Parser — executable — C# — capture/parse tooling
- LandmarkLocal / LandmarkLocal.Core — WPF exe / library — C# — solo forever-local host
- LandmarkEmulator.Tests — executable test project — C# — offline unit tests (custom xUnit-compatible runner)
- tools/* — scripts/utilities — Python/PowerShell/C# helpers (wiki, terrain, MCP, etc.)

### Build System
- **Type**: .NET SDK / MSBuild (`LandmarkEmulator.sln`)
- **Config Files**: `*.csproj`, `LandmarkEmulator.sln`, `docker/*/docker-compose.yml`, `.env.example`, `*.example.json` server configs
- **Build Dependencies**: Shared → Database.* → Auth/World/services; WorldServer → Gateway, EnvServer.Core, Internal, Shared; AuthServer → Shared, Internal, WebAPI; LandmarkLocal → LandmarkLocal.Core, ClientLaunch, PatchPacks; Tests → most server projects

### APIs Discovered
- Auth UDP opcodes — AuthServer Network/Message — CharacterCreate/Select/Login/Delete, ServerList, Tunnel packets
- World binary protocol — WorldServer Network/Message — SendSelf, Inventory family 0x2D, equipment slots, PlayerUpdate, etc.
- Inter-service Internal messages — LandmarkEmulator.Internal — Env/Commerce/Social hub messages
- HTTP WebAPI — LandmarkEmulator.WebAPI — admin / credential endpoints (library hosted by Auth)
- Docker compose service ports — docker/* — auth, world, gateway, social, commerce, envserver, worldchannel

### Frameworks & Libraries
- .NET 10 (`net10.0` / `net10.0-windows` for LandmarkLocal WPF)
- Entity Framework Core 9.0.0 + Pomelo.EntityFrameworkCore.MySql 9.0.0
- Microsoft.Extensions.Hosting / Configuration / Logging 10.0.0
- NLog 6.2.0 + NLog.Extensions.Logging
- Newtonsoft.Json 13.0.3
- SharpZipLib 1.4.2
- ASP.NET Core Web SDK (WebAPI)
- WPF + Windows Forms (LandmarkLocal tray/UI)

### Test Coverage
- **Test Directories**: LandmarkEmulator.Tests/Rules, Packets, Config, PatchPacks, ClientLaunch, Local, Support, Framework
- **Test Frameworks**: Custom xUnit-compatible attributes + Assert + console runner (`Framework/`); `dotnet test` → VSTest target runs the exe
- **Coverage Config**: absent (no coverage collector configured)
- **Bug-relevant tests**: CharCreateGearTests (mapping ids only), CharacterSelectAppearanceTests (equipped Char_ clothing → select), LoginModelTests (StartingOutfit wire parse)

### Code Quality Indicators
- **Linting**: no dedicated `.editorconfig`/analyzers package surveyed as required; language nullable mixed (LandmarkLocal enable, Tests disable)
- **CI/CD**: `.github/workflows/landmark-local.yml`, `.github/workflows/launchpad.yml` (project workflows; not AI-DLC harness)
- **Documentation**: strong — README, docs/, wiki/, research/trace/; inline packet RE comments dense in Auth/World network models

### Technical Debt Signals
- Auth create path incomplete: `LoginHandler` `// TODO: Add Outfit` and `// TODO: Implement LoginUdp_10 Create` while request already parses `StartingOutfit`
- DB migration `20261106090000_CharacterStartingOutfit` adds `character.startingOutfit`, but `CharacterModel` / `CharacterContext` do not expose or map the column
- `CharCreateGear` maps Western/Fantasy/Sci-fi weapon+armour, but `Inventory.GiveStarterKit` never grants those items (tools/boots/hook only)
- Character select clothing comes only from equipped inventory (`WornAttachments` → `ItemAppearances.BodyFromEquipped`); without create armour equipped, select screen cannot reflect the chosen type
- `local/future/char-create-gear-sets.md` describes a feature-branch completion that is not fully present on this tree (scaffolding only)

## Handoff Summary
- **Intent-relevant finding**: The three character-create “types” are CharCreateGearSet ids (1 Western, 2 Fantasy, 3 Sci-fi) carried as `CharacterCreateRequest.StartingOutfit`. The wire field is read (`CharacterCreateRequest.cs`), mapping helpers and unit tests exist (`CharCreateGear.cs`, `CharCreateGearTests.cs`), and a DB migration adds `startingOutfit`, but Auth create never persists the choice (`LoginHandler.cs` TODO Add Outfit; `CharacterModel` lacks the property) and World starter kit never grants the set’s weapon/armour (`Inventory.GiveStarterKit`). Character select and in-world clothing therefore stay on default/tools-only equipment, matching the reported bug.
- **Risks / follow-up**: Confirm weapon placement (main-hand vs bag+hotbar) against live CharCreateGearSetMapping `DEFAULT_EQUIPPED=0` for weapons (`local/future/char-create-gear-sets.md` open follow-up). Wire model + EF mapping + Auth save + GiveStarterKit grant (+ optional action-bar slot) as one coherent path; regression via existing CharCreateGear / CharacterSelectAppearance / LoginModel tests plus a starter-kit integration-style rule test.
