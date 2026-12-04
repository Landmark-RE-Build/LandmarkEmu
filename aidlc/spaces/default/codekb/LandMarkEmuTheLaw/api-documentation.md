# API Documentation

## Auth UDP (LandmarkEmulator.AuthServer)

Primary login protocol (`AuthMessageOpcode`). Intent-critical messages:

| Opcode | Direction | Contract |
|--------|-----------|----------|
| CharacterCreateRequest `0x05` | C→S | LoginUdp_10: ServerId, payload length, EmpireId, ProfileTypeId, SelectedGender, Name, customisation triples, SkinTint, MaterialOverride, Race, Gender, **StartingOutfit** (gear set 1–3). LoginUdp_9 omits race/outfit tail. |
| CharacterCreateReply `0x06` | S→C | Result enum + CharacterId on success |
| CharacterSelectInfoRequest | C→S | Requests character list |
| CharacterSelectInfoReply | S→C | Per-character Name, Race, Gender, ProfileId, ModelId, customisations, **CharacterAttachments** (worn models), Friends, ServerId |
| CharacterLoginRequest / Reply | C↔S | Enter world with session key |
| CharacterDeleteRequest / Reply | C↔S | Soft-delete character |
| ServerListRequest / Reply | C↔S | Zone server list |
| TunnelPacket* | C↔S | Name validation, art data, queue status, etc. |

Handler entry: `LoginHandler.HandleCharacterCreateRequest` / `HandleCharacterSelectInfoRequest`.

## World binary protocol (LandmarkEmulator.WorldServer)

Large opcode family set (see `docs/protocol.md`). Surfaces relevant to create gear:

- **SendSelfToClient** — full self snapshot: appearance, inventory items/containers, loadouts/profile, filters.
- **Inventory family `0x2D`** — equip/transfer/delete/activate/tooltips; equipment changes broadcast as equipment-slot updates.
- **Action bar** — slots persisted in `character_action_slot`; create mapping intends weapon on hotbar 0/0.
- **PlayerUpdate / equipment** — observers see worn slots; select screen uses the same equipped Char_ rows Auth reads.

## HTTP WebAPI (LandmarkEmulator.WebAPI)

ASP.NET Core library hosted with Auth: admin/settings and credential-style endpoints (see Tests `WebApiCredentialsTests`). Not on the character-create gear path.

## Inter-service (LandmarkEmulator.Internal)

Typed messages for Environment, Commerce, Social hubs. Used when split services are enabled.

## External client tooling

- LaunchPad / ClientLaunch: patch + SRP login to Auth, then launch `Landmark64.exe`.
- No public REST API for character create; create is Auth UDP only.

Cross-reference: component ownership in `component-inventory.md`.
