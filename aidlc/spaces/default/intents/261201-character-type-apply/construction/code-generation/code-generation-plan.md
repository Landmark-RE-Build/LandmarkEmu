# Code Generation Plan

## Summary

- Builds: Persist create gear-set (StartingOutfit) and grant/equip + hotbar the matching weapon/armour on first starter kit
- Touches: `CharacterModel` / `CharacterContext`, Auth `LoginHandler` create paths, `Inventory.GiveStarterKit`, existing `CharCreateGear` + tests
- Tests: ~8–10 targeted rule/packet tests (mapping, default/skip grant, starter grant+equip+hotbar); existing CharCreateGear / select / LoginModel tests stay green

## Requirements map

| Requirement | Plan steps |
|-------------|------------|
| FR1 / FR1.1–FR1.3 | Steps 3–5 (model/EF + Auth create persist/default) |
| FR2 / FR2.1–FR2.4 | Steps 6–7 (GiveStarterKit grant/equip/hotbar; skip when Items null / 0) |
| FR3 / FR3.1–FR3.2 | Covered by equipping Char_ armour/weapon (existing select/SendSelf paths); verified via tests + existing CharacterSelectAppearanceTests |
| FR4 | No changes outside gear-set path |
| NFR1 / NFR2 | Steps 2, 8–9 |

Open review findings R-01–R-03 were accepted as risk at Requirements approval. This plan still implements a clear grant rule: only `CharCreateGear.Items(id)` non-null (ids 1–3) grants; stored `0` (migration default for pre-fix rows) skips create gear. LoginUdp_9 / omitted field stores `1` (Western). Out-of-range create values store `0` and skip grant (do not invent Western for garbage).

## Testing Contract

```json
{
  "version": 1,
  "methodology": "test-after",
  "source": "org",
  "ordering": "implement each applicable testable layer, then write and run that layer's tests.",
  "scope": "bugfix",
  "test_strategy": "minimal",
  "project_type": "brownfield",
  "applicable_notes": [
    {
      "layer": "org",
      "text": "We treat tests as a first-class deliverable in every Bolt. The specific\nmethodology (TDD, BDD, ATDD, or classic test-after) is affirmed at\npractices-discovery and recorded in `team.md` under this heading with explicit\n`Methodology` and `Ordering` fields; Code Generation resolves those fields\nindependently from coverage, tooling, and scope notes.\n\nWhen no posture has been affirmed, our default per scope is:\n- **Methodology**: test-after\n- **Ordering**: implement each applicable testable layer, then write and run\n  that layer's tests.\n- `mvp`, `enterprise`, `feature`, `infra` add an 80% line-coverage\n  floor and CI execution before merge.\n- `bugfix`, `security-patch` add a targeted regression for the specific\n  bug/vulnerability and require the existing suite to remain green.\n- `express` uses the Minimal strategy: requirement-driven unit tests (one per\n  requirement, with a happy-path floor per component); existing tests remain\n  green.\n- `poc`, `refactor`, `workshop`, `classic` add no extra new-test floor and require the\n  existing suite to remain green.\n\nThe active `Test Strategy` still applies in every scope and determines test\nvolume/types. Scope floors are additive; they never reduce or replace the\nselected strategy.\n\nBuild and Test verifies defined coverage floors and affirmed quality targets;\nthey may not be weakened to make a step pass.\n\nAffirm a stricter posture in `team.md` if the team commits to one."
    }
  ],
  "obligations": {
    "strategy": "minimal",
    "strategy_volume": [
      "One verifiable test per requirement at the narrowest effective level.",
      "At least one happy-path unit test per component.",
      "Unit tests are the default; a bugfix/security scope floor may require an integration or E2E regression when that is the narrowest level that reproduces the defect."
    ],
    "scope_floor": [
      "Include a targeted regression for the bug or vulnerability.",
      "Keep the existing test suite green."
    ],
    "combination_rule": "Apply every selected-strategy obligation and every scope-floor obligation; neither replaces the other, and a targeted scope regression may add the narrowest necessary test type beyond the strategy default."
  },
  "plan_profile": {
    "methodology": "test-after",
    "runner_step": "Verify the existing test runner/configuration and record the exact unit-scoped command.",
    "runner_ready_before_first_test": true,
    "testable_layers": [
      "Data model / database behavior",
      "Repository / data access",
      "Business logic",
      "API / endpoint",
      "Frontend behavior"
    ],
    "steps": [
      "Project structure and production configuration skeleton.",
      "Verify the existing test runner/configuration and record the exact unit-scoped command.",
      "Data model / database behavior - implement.",
      "Data model / database behavior - write and run its tests after implementation.",
      "Repository / data access - implement.",
      "Repository / data access - write and run its tests after implementation.",
      "Business logic - implement.",
      "Business logic - write and run its tests after implementation.",
      "API / endpoint - implement.",
      "API / endpoint - write and run its tests after implementation.",
      "Frontend behavior - implement.",
      "Frontend behavior - write and run its tests after implementation.",
      "Environment/build configuration.",
      "Documentation and traceability."
    ]
  },
  "input_sha256": "sha256:1a2acef8d1bf61e7b2941866d3aff9e24b4426a1a0fca2de857e95e676753b6a",
  "contract_sha256": "sha256:8f12f074fd574e7586cf3515ac7ab8995a5e02dbd3d9a466e5849fab3dd56743"
}
```

## Implementation steps

### Step 1 — Project structure / no new packages

- [x] Confirm work stays in existing Auth / Database.Character / WorldServer / Tests projects; no new projects or NuGet packages.

### Step 2 — Verify test runner (before first executable test)

- [x] Run from workspace root: `dotnet run --project LandmarkEmulator.Tests -- CharCreateGear` and confirm existing mapping tests pass.
- Record unit-scoped commands in `unit-test-instructions.md`.

### Step 3 — Data model: `character.startingOutfit` (FR1.2)

- [x] Add `uint StartingOutfit { get; set; }` on `LandmarkEmulator.Database.Character/Model/CharacterModel.cs` (column already migrated as non-null `startingOutfit` default `0`).
- [x] Map the property in `CharacterContext` fluent config (`startingOutfit`, `int(10) unsigned`, default `0`) so EF reads/writes the existing migration column.
- [x] Ensure model snapshot / designer consistency with the existing migration `20261106090000_CharacterStartingOutfit` (do not re-add the column; wire the model only).

### Step 4 — Data model tests (after Step 3)

- [x] Extend or add a focused rule/model test that a `CharacterModel` with `StartingOutfit` 1–3 round-trips through EF mapping expectations used elsewhere, or a pure assertion that `CharCreateGear.Items` agrees with stored ids used by Auth (prefer existing offline style; no live DB required).

### Step 5 — Auth create: persist gear set (FR1.1, FR1.3)

- [x] In `LoginHandler.HandleCharacterCreateRequest` (LoginUdp_10): set `character.StartingOutfit` from `request.StartingOutfit` when `CharCreateGear.Items(request.StartingOutfit)` is non-null; otherwise set `0` (skip later grant). Replace `// TODO: Add Outfit`.
- [x] In `LoginHandler.HandleCharacterCreateRequest9` (LoginUdp_9, no outfit field): set `character.StartingOutfit = CharCreateGear.Western` (`1`) before save.
- [x] Keep Auth referencing WorldServer’s `CharCreateGear` only if the project graph already allows it; otherwise duplicate the tiny 1–3 / null check in Auth or move `CharCreateGear` to Shared. Prefer Shared or Auth-local `NormalizeStartingOutfit(uint?)` if WorldServer is not referenced by Auth — **check project references before choosing**; do not create a circular dependency.

### Step 6 — Auth create tests (after Step 5)

- [x] Extend `LandmarkEmulator.Tests/Packets/LoginModelTests.cs` or add `Rules` tests covering: wire parse still intact; document expected StartingOutfit values 1–3 vs unknown → stored 0 / Western for udp9 in a small pure helper under test if extracted.

### Step 7 — Business logic: starter kit grant/equip/hotbar (FR2, FR3)

- [x] Change `Inventory` constructor / `GiveStarterKit` to accept or read `character.StartingOutfit`.
- [x] After existing tools/boots/hook grants, if `CharCreateGear.Items(startingOutfit)` returns a pair: add armour to `EquippedContainer` at `CharCreateGear.ArmourContainerSlot`, weapon to `EquippedContainer` at `CharCreateGear.WeaponContainerSlot` (main hand).
- [x] Persist action-bar slot: save `CharacterActionSlot` for bar `CharCreateGear.WeaponHotbar` / slot `CharCreateGear.WeaponHotbarSlot` as type item (`WorldSession.ActionSlotItem` = 2) pointing at the new weapon item guid (same pattern as `WorldSession.SetActionSlot` DB write), so `BuildHotbars` / SendSelf show the weapon on hotbar 0/0.
- [x] If `Items` is null (including `StartingOutfit == 0` for pre-fix characters), grant tools-only kit as today — no create weapon/armour, no hotbar write for create gear (FR2.4 / R-01 discrimination).
- [x] Do not re-grant when `StarterKitGiven` unlock already set.

### Step 8 — Starter-kit / grant tests (after Step 7)

- [x] Add `LandmarkEmulator.Tests/Rules/StarterKitCharCreateGearTests.cs` (or extend CharCreateGearTests) covering:
  - Each set 1–3: Items() ids match expected weapon/armour (existing theory may already cover).
  - Grant helper behaviour if extracted: for outfit 0 → no create items; for 1–3 → equipped slots + hotbar constants used.
  - Narrowest offline regression that reproduces “choice not reflected” was missing grant — assert GiveStarterKit path includes CharCreateGear when outfit is 2 (Fantasy) without requiring a live client.

### Step 9 — Existing suite green (NFR1)

- [x] Re-run: `dotnet run --project LandmarkEmulator.Tests -- CharCreateGear`
- [x] Re-run: `dotnet run --project LandmarkEmulator.Tests -- CharacterSelectAppearance`
- [x] Re-run: `dotnet run --project LandmarkEmulator.Tests -- LoginModel`
- [x] Re-run: `dotnet run --project LandmarkEmulator.Tests -- StarterKit` (or the new test class filter)

### Step 10 — Documentation / traceability

- [x] Update `code-summary.md` with what changed and how to verify in-game (create each of three types → inventory, worn, character select).
- [x] Write `traceability.json` mapping FR/NFR ids to plan steps / files.
- [x] Do not edit player-facing docs unless required to build; optional one-line in existing gameplay notes only if already touched by this area.

## Out of plan

- Retroactive gear for old characters
- Full CharCreateGearSetMapping GameTable import
- Changing race/gender/customisation create flows
- LaunchPad / LandmarkLocal UI
