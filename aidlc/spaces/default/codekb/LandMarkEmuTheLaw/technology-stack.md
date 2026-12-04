# Technology Stack

## Languages & Runtimes

- **C# / .NET 10** (`net10.0`) for servers, libraries, tests
- **.NET 10 Windows** (`net10.0-windows`) + **WPF / Windows Forms** for LandmarkLocal
- Ancillary **Python / PowerShell** under `tools/` (wiki generation, terrain, research)

## Frameworks

- Microsoft.Extensions.Hosting (service hosts)
- ASP.NET Core (WebAPI library)
- Entity Framework Core 9.0.0
- Pomelo.EntityFrameworkCore.MySql 9.0.0 (MariaDB/MySQL)
- Custom binary game protocol (not HTTP for gameplay)

## Libraries (selected)

| Package | Version | Use |
|---------|---------|-----|
| NLog / NLog.Extensions.Logging | 6.2.0 | Logging |
| Newtonsoft.Json | 13.0.3 | JSON config/content |
| SharpZipLib | 1.4.2 | Archives / patches |
| Microsoft.Extensions.Configuration.* | 10.0.0 | Config binding |
| Microsoft.AspNetCore.Cryptography.KeyDerivation | 10.0.0 | SRP/auth crypto helpers |
| Microsoft.EntityFrameworkCore.Tools / Design | 9.0.0 | Migrations (dev) |

## Data & Hosting

- MariaDB/MySQL via EF Core contexts (Auth, Character, Social)
- Docker Compose stacks under `docker/{auth,world,gateway,social,commerce,envserver,worldchannel}/`
- Optional systemd/Windows service hosting via Extensions.Hosting

## Testing

- Custom xUnit-compatible attributes + Assert + console runner in `LandmarkEmulator.Tests/Framework`
- Invoked by `dotnet test` through a project VSTest target

## Client dependency (external)

- Retail Landmark Steam client 0.695 or 0.699 (gameData not in repo); LaunchPad patches from 0.589 → 0.695 using Daybreak files

Cross-reference: package graph in `dependencies.md`.
