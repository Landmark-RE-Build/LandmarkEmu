# Reverse Engineering Timestamp

## Run Record

- Date: 2026-12-01
- Commit: e38f5e6647228213a7ba275b3868cb65175eb7c9

## Scope of Analysis

```yaml
scope_version: 1
kind: full
intent: character-type-apply
fingerprint: unknown
analyzed:
  paths:
    - ./
  components:
    - AuthServer Login Handlers
    - Character Create Request Model
    - Character Select Reply Model
    - Character Persistence Model
    - World Inventory
    - CharCreateGear Mapping
    - Item Appearances
    - World Session Zone-In
    - LandmarkLocal Host
    - Optional Split Services
    - Offline Test Suite
shallow:
  paths:
    - LandmarkEmulator.WorldServer/Game/
    - LandmarkEmulator.Gateway/
    - LandmarkEmulator.GatewayServer/
    - LandmarkEmulator.EnvServer/
    - LandmarkEmulator.EnvServer.Core/
    - LandmarkEmulator.SocialServer/
    - LandmarkEmulator.Database.Social/
    - LandmarkEmulator.CommerceServer/
    - LandmarkEmulator.WorldChannel/
    - LandmarkEmulator.WebAPI/
    - LandmarkEmulator.Internal/
    - LandmarkEmulator.LaunchPad/
    - LandmarkEmulator.ClientLaunch/
    - LandmarkEmulator.PatchPacks/
    - LandmarkLocal/
    - LandmarkLocal.Core/
    - LandmarkEmulator.Parser/
    - LandmarkEmulator.Database/
    - LandmarkEmulator.Database.Auth/
    - LandmarkEmulator.Tests/
    - docker/
    - docs/
    - wiki/
    - research/
    - tools/
    - NetworkCaptures/
```
