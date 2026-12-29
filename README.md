# NOVA Roblox Fusion

Multi-account Roblox launcher for Windows (.NET 8 WPF / MVVM).

## Features

- Multi-account profile management (local JSON, no credential storage)
- Official Roblox protocol launch only
- Process monitoring, groups, launch history
- Backup / restore with path-safe ZIP extraction (SEC-01)
- Windows CI via GitHub Actions (`windows-latest`)

## Requirements

- Windows 10/11
- .NET 8 SDK

## Build

```bat
dotnet restore NOVA.RobloxFusion.sln
dotnet build NOVA.RobloxFusion.sln -c Release
dotnet test NOVA.RobloxFusion.sln -c Release
```

Or use `scripts\Build.bat`.

## Security

- No password / cookie / token storage in app data
- Backup restore uses allowlisted entry names and rejects path traversal / duplicate destinations

## License

Private / project use unless otherwise stated.
