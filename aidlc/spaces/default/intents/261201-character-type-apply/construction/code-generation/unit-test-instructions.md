# Unit Test Instructions

## Framework

- Project: `LandmarkEmulator.Tests` (custom xUnit-compatible runner under `Framework/`; run via `dotnet run` or `dotnet test`)
- Offline only: no database, network, or game client required for these rule/packet tests

## How to run (this work only)

From the workspace root, use name filters so only this bugfix’s tests run:

```text
dotnet run --project LandmarkEmulator.Tests -- CharCreateGear
```

```text
dotnet run --project LandmarkEmulator.Tests -- CharacterSelectAppearance
```

```text
dotnet run --project LandmarkEmulator.Tests -- LoginModel
```

```text
dotnet run --project LandmarkEmulator.Tests -- StarterKitCharCreate
```

(Adjust the last filter to the new test class name if different.)

Full suite (Build and Test / NFR1 green check), still from workspace root:

```text
dotnet test LandmarkEmulator.Tests/LandmarkEmulator.Tests.csproj --no-restore
```

Prefer `dotnet run --project LandmarkEmulator.Tests` with a filter for day-to-day Code Generation loops; use `dotnet test` when confirming the existing suite stays green.

## Expected coverage targets

- Minimal strategy: at least one verifiable test per FR (persist default, grant for 1–3, skip for 0, wire parse still valid)
- Bugfix floor: targeted regression that the create gear set is granted/equipped (or explicitly skipped for outfit 0)
- No project-wide line-coverage floor for this scope; Build and Test judges the full suite green, not a % gate for this Unit

## Mocking / stubbing

- Prefer pure helpers (`CharCreateGear.Items`, outfit normalization) and in-memory item lists
- Do not spin AuthServer/WorldServer hosts or MariaDB in these tests
- If `GiveStarterKit` cannot be exercised without DB Save, extract a testable pure “build starter item rows + optional create gear rows” helper and assert on that; keep DB Save as thin as today

## Test data

- Gear set ids: Western `1` / Fantasy `2` / Sci-fi `3`
- Known item ids from `CharCreateGear`: (3040,1537), (3763,1495), (3036,1535)
- Unset / pre-fix: `StartingOutfit = 0`
