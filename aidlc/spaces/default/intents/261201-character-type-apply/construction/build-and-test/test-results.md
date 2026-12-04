# Test Results

## Build

- **Command**: `dotnet build LandmarkEmulator.sln`
- **Status**: success
- **Errors**: 0
- **Notes**: Existing NU1902 MySqlConnector advisories and unrelated CS warnings only

## Unit / rule tests (scoped — Code Generation instructions)

| Command | Result |
|---------|--------|
| `dotnet run --project LandmarkEmulator.Tests -- CharCreateGear` | 18 passed |
| `dotnet run --project LandmarkEmulator.Tests -- StarterKitCharCreate` | 12 passed |
| `dotnet run --project LandmarkEmulator.Tests -- CharacterSelectAppearance` | 3 passed |
| `dotnet run --project LandmarkEmulator.Tests -- LoginModel` | 6 passed |

## Full suite (NFR1 existing-suite green)

- **Command**: `dotnet test LandmarkEmulator.Tests/LandmarkEmulator.Tests.csproj`
- **Totals**: 2184 tests — 2183 passed, 1 failed, 0 skipped
- **Failure**:
  - **Test**: `LandmarkEmulator.Tests.PatchPacks.PatchSecurityTests.CrcForgedExe_IsNotStartedByPlay`
  - **Assertion**: `Assert.NotNull()` at `PatchSecurityTests.cs:194` — `GameStore.CheckExe()` returned null after writing a CRC-forged exe
  - **Reproduced alone**: `dotnet run --project LandmarkEmulator.Tests -- CrcForgedExe` → same Assert.NotNull failure
  - **Classification**: Outside this bugfix. Branch does not modify `LandmarkEmulator.PatchPacks` or `LandmarkEmulator.Tests/PatchPacks`. Root cause is LaunchPad/GameStore exe authenticity checking, not StartingOutfit / CharCreateGear.
  - **In-stage fix**: Not applicable (not test config / build scaffolding for this change)
  - **Identifiable CG fix for this intent**: None — looping back to character-type code-generation cannot correct PatchSecurity/CheckExe

## Coverage report

- No project-wide line-coverage floor for this bugfix; no coverage % gate run

## Target Verification Matrix (final)

| Target ID | Actual | Evidence | Owning Stage | Verdict |
|-----------|--------|----------|--------------|---------|
| BAT-BUILD | 0 errors | build log | build-and-test | Met |
| BAT-UNIT-SCOPED | all scoped filters pass | commands above | build-and-test | Met |
| NFR1-SUITE | 1 unrelated failure | full `dotnet test` | build-and-test | Not Met |
| NFR1-REGRESSION | create-gear regressions green | scoped runs | build-and-test | Met |
| NFR2-BLAST | blast radius held | code-summary / file set | build-and-test | Met |
| FR1-FR4-TRACE | uncovered=[] | sensor-traceability JSON | build-and-test | Met |
| CI-PRE-MERGE | plan has no CI Pipeline | aidlc-state.md | build-and-test | N/A |

## Failure ladder disposition

- Rung 1 (in-stage): skipped — root cause not in this stage's scaffolding
- Rung 2 (classify): pre-existing / out-of-blast-radius PatchSecurity; no swappable CG fix for this intent
- Rung 3 (autonomous loop-back): not applicable (Construction Autonomy not `autonomous`)
- Rung 4 (halt-and-ask): presented no-fix variant; human chose **Accept failure** (2026-12-03) — residual NFR1-SUITE Not Met disclosed at approval gate

## Loop-Back Log

_(none — no loop-back attempted)_
