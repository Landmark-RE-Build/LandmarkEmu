# Component Inventory

## AuthServer Login Handlers

- **Responsibility**: Auth UDP handlers for create, select, login, delete, server list, tunnels.
- **Dependencies**: Shared (protocol, GameTableManager), Database.Character, ZoneServerManager, ItemAppearances (select clothing).
- **Bug relevance**: `HandleCharacterCreateRequest` parses create but has `TODO: Add Outfit`; does not persist `StartingOutfit`. Select builds `WornAttachments` from equipped items only.

## Character Create Request Model

- **Responsibility**: Deserialize LoginUdp_10/9 create payloads including `StartingOutfit`.
- **Dependencies**: Shared Gender/Race enums, GamePacketReader.
- **Bug relevance**: Wire field present and tested (`LoginModelTests`); unused by persistence.

## Character Select Reply Model

- **Responsibility**: Serialize character list payloads (profile, model, attachments, friends).
- **Dependencies**: Auth message writer types.
- **Bug relevance**: Attachments reflect equipped Char_ clothing; empty/wrong gear → wrong select look.

## Character Persistence Model

- **Responsibility**: EF entity `CharacterModel` + `CharacterContext` mapping + migrations.
- **Dependencies**: EF Core, CharacterItem / Customisation collections.
- **Bug relevance**: Migration adds `startingOutfit`; model/context lack property/mapping — column orphaned relative to code.

## World Inventory

- **Responsibility**: Containers, starter kit grant, add/remove/equip, overflow, persistence of `character_item`.
- **Dependencies**: Character DB, ItemDefinitionManager, Unlocks, Chests.
- **Bug relevance**: `GiveStarterKit` grants tools/boots/hook only; does not call `CharCreateGear`.

## CharCreateGear Mapping

- **Responsibility**: Hardcoded Western/Fantasy/Sci-fi weapon+armour ids and equip/hotbar slot constants.
- **Dependencies**: None (static dictionary).
- **Bug relevance**: Ready mapping with unit tests; not wired into Auth save or GiveStarterKit.

## Item Appearances

- **Responsibility**: Resolve item definition → Char_ model/tint/slot; `BodyFromEquipped` for select/world looks.
- **Dependencies**: Cosmetics outfit table, optional dump registrations.
- **Bug relevance**: Select clothing path is correct once create armour is equipped.

## World Session Zone-In

- **Responsibility**: Load character into `WorldSession`, build Inventory/SendSelf, equipment observers.
- **Dependencies**: Inventory, PlayerManager, game tables, Character model.
- **Bug relevance**: First login is when starter kit (and thus create gear, once fixed) materializes.

## LandmarkLocal Host

- **Responsibility**: Solo Windows host: MariaDB/Auth/World lifecycle + in-app Play via ClientLaunch.
- **Dependencies**: LandmarkLocal.Core, ClientLaunch, PatchPacks.
- **Bug relevance**: Reproduction path for the create-type bug without remote LaunchPad.

## Optional Split Services

- **Responsibility**: Gateway, EnvServer, Social, Commerce, WorldChannel as Docker-opt-in processes.
- **Dependencies**: Internal messages, Shared, respective DBs.
- **Bug relevance**: Out of create-gear path; surveyed only.

## Offline Test Suite

- **Responsibility**: Packet layout, rules, config consistency, CharCreateGear mapping, select appearance.
- **Dependencies**: Most server projects; custom xUnit-compatible runner.
- **Bug relevance**: Existing tests cover mapping and select-from-equipped; no end-to-end “create outfit granted” rule yet.
