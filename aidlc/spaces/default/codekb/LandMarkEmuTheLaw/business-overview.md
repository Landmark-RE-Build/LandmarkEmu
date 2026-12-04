# Business Overview

## Purpose

LandmarkEmu is a C# server emulator for Daybreak’s Landmark voxel building MMO, targeting the final client **0.695.1.132647**. It restores solo and multiplayer play of digging, building, combat, crafting, social systems, and related live behaviour without redistributing game assets (players supply their own Steam client).

## Domain

- **Accounts & login**: Auth UDP login, character create/select/delete, world assignment, LaunchPad / LandmarkLocal play paths.
- **Characters**: Appearance (race, gender, profile, customisation, skin tint), equipment, inventory, hotbars, unlocks.
- **World play**: Terrain, claims/sites, props, gathering, creatures, Chaos Caverns, travel, Spire.
- **Progression & economy**: Goals, crafting, store/Showcase (Lumens), mail, trade, chests, vaults.
- **Social**: Friends, groups, guilds, chat, ignore lists.
- **Ops**: Docker multi-service hosting, admin WebAPI/settings, scheduled restarts, login queue.

## Key Functionality (intent focus)

At first character create the client offers **three gear sets** (Western / Fantasy / Sci-fi). That choice is the create request’s trailing `u32` gear-set id (`StartingOutfit`). Live behaviour grants the matching weapon and chest armour so inventory, worn clothing, and the character-select portrait reflect the pick. Emulator scaffolding for that path exists but is incomplete on this tree (see architecture / component inventory).

## Users

- Solo players via **LandmarkLocal** (forever-local host).
- Players joining remote worlds via **LaunchPad**.
- Server operators hosting Auth/World (and optional Gateway, Social, Commerce, EnvServer, WorldChannel) via Docker or bare processes.
