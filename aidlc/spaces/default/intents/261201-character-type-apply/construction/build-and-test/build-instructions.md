# Build Instructions

## Prerequisites

- .NET SDK matching the solution (SDK-style net* projects under the workspace root)
- Restore packages once from the workspace root (NuGet warnings for MySqlConnector GHSA-473q are known and unrelated)

## Dependency install

```text
dotnet restore LandmarkEmulator.sln
```

## Environment

- No special env vars for compile
- Unit / rule tests for this bugfix are offline (no MariaDB, Auth, or World hosts)

## Build

```text
dotnet build LandmarkEmulator.sln
```

## Build verification

- Exit code 0
- 0 Error(s) in the summary line (warnings may remain)

## Troubleshooting

- Missing SDK: install the SDK version the .csproj TargetFramework expects
- Restore failures: check NuGet feed reachability; retry dotnet restore
- File lock / copy errors: stop running Auth/World/LandmarkLocal processes, then rebuild
