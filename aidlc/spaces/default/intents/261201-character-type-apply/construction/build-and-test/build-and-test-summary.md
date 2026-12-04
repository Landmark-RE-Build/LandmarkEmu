# Build and Test Summary

## Overall status

- **Build**: success (`dotnet build LandmarkEmulator.sln`, 0 errors)
- **Bugfix scoped tests**: success (CharCreateGear, StarterKitCharCreate, CharacterSelectAppearance, LoginModel — all passed)
- **Full suite (NFR1 green check)**: failed — 1 unrelated failure in `PatchSecurityTests.CrcForgedExe_IsNotStartedByPlay` (PatchPacks / GameStore; not on this change's blast radius)
- **CI before merge**: N/A (plan runs no CI Pipeline stage)
- **Halt-and-ask**: human chose **Accept failure** (2026-12-03); residual NFR1-SUITE disclosed below

## Test type inventory

| Type | Generated? | Notes |
|------|------------|-------|
| Unit / rule (Code Generation) | Yes (upstream) | Minimal strategy; commands in `unit-test-instructions.md` |
| Integration instructions | No | Minimal strategy |
| Performance / security instructions | No | Minimal strategy; no NFR-design stage |

## Coverage expectations

- Minimal + bugfix floor: one verifiable regression per FR area; existing suite should remain green
- No project-wide line-coverage % floor for this scope

## Target Verification Matrix

| Target ID | Source | Expected | Actual | Evidence | Owning Stage | Verdict |
|-----------|--------|----------|--------|----------|--------------|---------|
| BAT-BUILD | build-instructions.md | Solution builds with 0 errors | 0 Error(s), exit 0 | `dotnet build LandmarkEmulator.sln` (this stage) | build-and-test | Met |
| BAT-UNIT-SCOPED | code-generation/unit-test-instructions.md | CharCreateGear / StarterKit / select / LoginModel filters pass | All selected filters passed | `dotnet run --project LandmarkEmulator.Tests -- <filter>` | build-and-test | Met |
| NFR1-SUITE | requirements.md NFR1; Testing Contract scope_floor | Existing suite green | 2183 passed, 1 failed | `dotnet test LandmarkEmulator.Tests/...`; fail `PatchSecurityTests.CrcForgedExe_IsNotStartedByPlay` | build-and-test | Not Met |
| NFR1-REGRESSION | requirements.md NFR1; StarterKitCharCreateGearTests | Persist/default/grant/equip/hotbar/skip covered | New + existing create-gear tests green | StarterKitCharCreate + CharCreateGear filters | build-and-test | Met |
| NFR2-BLAST | requirements.md NFR2 | Changes limited to Auth create, character model/EF, World starter kit | Diff confined to those paths + Auth-local CreateGearSet + tests | code-summary.md; branch file list | build-and-test | Met |
| FR1-FR4-TRACE | sensor-traceability | All FR/NFR IDs built | All covered, uncovered=[] | `aidlc engine sensor-traceability --stage build-and-test` | build-and-test | Met |
| CI-PRE-MERGE | Testing Contract CI execution before merge | N/A | N/A | Plan runs no CI Pipeline (`ci-pipeline` SKIP) | build-and-test | N/A |

## Readiness assessment

- **Build-ready**: yes
- **Test-ready (this bugfix)**: yes for scoped regressions; full-suite green check remains Not Met (accepted)
- **Deployment-ready**: Accept failure chosen — create-gear evidence is green with residual PatchSecurity suite miss

## Known limitations

- `PatchSecurityTests.CrcForgedExe_IsNotStartedByPlay` asserts `CheckExe()` returns non-null after a CRC-forged Landmark64.exe; `GameStore.CheckExe` currently returns null. Pre-existing relative to this bugfix (no PatchPacks edits on `feature/character-type-apply`). **Accepted at halt-and-ask.**
- Live client create → zone-in → character-select visual check remains manual (see code-summary.md).
