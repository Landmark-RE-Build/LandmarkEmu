# Dependencies

## External (NuGet)

Owned inventory of versions lives in `technology-stack.md`. Notable runtime deps: EF Core + Pomelo MySQL, Hosting/Configuration/Logging 10.x, NLog, Newtonsoft.Json, SharpZipLib, ASP.NET Core Web SDK (WebAPI).

## Internal project references (summary)

```
Database ← Database.Auth, Database.Character, Database.Social
Shared ← Database.Auth, Database.Character, Database
AuthServer ← Shared, Internal, WebAPI
WorldServer ← Shared, Gateway, EnvServer.Core, Internal
WebAPI ← Database, Shared, PatchPacks
GatewayServer / SocialServer / CommerceServer / WorldChannel / EnvServer ← Shared + Internal (+ Core where needed)
LaunchPad / ClientLaunch ← PatchPacks (+ Shared as needed)
LandmarkLocal ← LandmarkLocal.Core, ClientLaunch, PatchPacks
LandmarkEmulator.Tests ← WorldServer, AuthServer, Shared, Internal, Gateway, services, PatchPacks, ClientLaunch, WebAPI, Parser, LandmarkLocal.Core
```

## Intent-path dependency chain

```
CharacterCreateRequest
  → LoginHandler (AuthServer)
    → CharacterModel / CharacterDatabase (Database.Character)
  → (first World login) Inventory constructor
    → GiveStarterKit
    → CharCreateGear.Items (intended, currently unused)
  → Character select
    → ItemAppearances.BodyFromEquipped(model.Items)
```

## Cross-package notes

- AuthServer copies WorldServer CommandBase dump for item appearance at select.
- WorldServer embeds `.env.example` and docker compose snippets for admin settings docs.
- Tests intentionally reference many executables’ assemblies without running network/DB.
