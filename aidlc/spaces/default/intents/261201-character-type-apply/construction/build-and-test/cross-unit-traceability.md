# Cross-Unit Traceability

## Verdict

**Pass** — `aidlc engine sensor-traceability --stage build-and-test` reported `pass: true` with `uncovered: []`.

## Per-ID coverage

| ID | Covered | Built in (stage : file) |
|----|---------|-------------------------|
| FR1.1 | yes | code-generation: LandmarkEmulator.AuthServer/Network/Handlers/LoginHandler.cs |
| FR1.2 | yes | code-generation: LandmarkEmulator.Database.Character/Model/CharacterModel.cs |
| FR1.3 | yes | code-generation: LandmarkEmulator.AuthServer/Network/Handlers/LoginHandler.cs |
| FR2.1 | yes | code-generation: LandmarkEmulator.WorldServer/Game/Inventory/Inventory.cs |
| FR2.2 | yes | code-generation: LandmarkEmulator.WorldServer/Game/Inventory/Inventory.cs |
| FR2.3 | yes | code-generation: LandmarkEmulator.WorldServer/Game/Inventory/Inventory.cs |
| FR2.4 | yes | code-generation: LandmarkEmulator.WorldServer/Game/Inventory/CharCreateGear.cs |
| FR3.1 | yes | code-generation: LandmarkEmulator.WorldServer/Game/Inventory/Inventory.cs |
| FR3.2 | yes | code-generation: LandmarkEmulator.WorldServer/Game/Inventory/Inventory.cs |
| FR4 | yes | code-generation: LandmarkEmulator.AuthServer/Game/CreateGearSet.cs |
| NFR1 | yes | code-generation: LandmarkEmulator.Tests/Rules/StarterKitCharCreateGearTests.cs |
| NFR2 | yes | code-generation: LandmarkEmulator.WorldServer/Game/Inventory/CharCreateGear.cs |

## Uncovered elements

None.

## Handed-off without builder

None.

## Note on NFR1 suite green

Traceability coverage for NFR1 means the regression tests and mapping coverage exist in code-generation targets. The executable full-suite green check is recorded separately as target `NFR1-SUITE` = **Not Met** in `test-results.md` / `build-and-test-summary.md` due to unrelated `PatchSecurityTests.CrcForgedExe_IsNotStartedByPlay` (**Accept failure** at halt-and-ask).
