# Code Structure

## Solution Layout

Root solution: `LandmarkEmulator.sln` (C# / .NET 10). Folders group Server, Client tooling, Local host, Tests, Docker, docs, research, wiki, tools.

## Package / Module Organization

| Area | Projects | Role |
|------|----------|------|
| Shared / DB | Shared, Database, Database.Auth, Database.Character, Database.Social | Persistence + shared game/protocol |
| Login | AuthServer, WebAPI | Character lifecycle at login |
| World | WorldServer, Gateway, EnvServer(.Core), Internal | Gameplay + optional terrain/gateway |
| Split services | SocialServer, CommerceServer, WorldChannel, GatewayServer | Opt-in live-like services |
| Client ops | LaunchPad, ClientLaunch, PatchPacks | Patch, SRP login, launch |
| Solo host | LandmarkLocal, LandmarkLocal.Core | Forever-local UI + orchestration |
| Tests / tools | LandmarkEmulator.Tests, Parser, tools/* | Offline tests and RE utilities |

## File Classification (intent area)

| Path | Category |
|------|----------|
| AuthServer/.../CharacterCreateRequest.cs | Controller/Handler (message model) |
| AuthServer/.../LoginHandler.cs | Controller/Handler |
| AuthServer/.../CharacterSelectInfoReply.cs | Controller/Handler (message model) |
| Database.Character/Model/CharacterModel.cs | Model/Entity |
| Database.Character/Migrations/20261106090000_CharacterStartingOutfit.cs | Migration |
| WorldServer/Game/Inventory/Inventory.cs | Service/UseCase |
| WorldServer/Game/Inventory/CharCreateGear.cs | Utility/Helper |
| Shared/Game/ItemAppearances.cs | Utility/Helper |
| Shared/Game/Cosmetics.cs | Utility/Helper |
| Tests/Rules/CharCreateGearTests.cs | Test |
| Tests/Rules/CharacterSelectAppearanceTests.cs | Test |

## Patterns

- Message models with `IReadable`/`IWritable` + opcode attributes.
- Handler static methods keyed by `[AuthMessageHandler]` / world handler attributes.
- EF Core fluent mapping in `*Context.cs`; migrations under Database.* / Migrations.
- Large static gameplay modules under `WorldServer/Game/*.cs` (Claims, Props, Inventory, …).
- Configuration via `*.example.json` + `.env` / Docker env vars.

## Cross-references

- Full component list: `component-inventory.md`
- Stack versions: `technology-stack.md`
- Package dependency edges: `dependencies.md`
