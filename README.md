# TruckSim Save Studio

Save game editor for Euro Truck Simulator 2 and American Truck Simulator (Windows 10/11, 64-bit).
Not affiliated with SCS Software.

## Install
From the [latest release](https://github.com/Deathgasm23/Save-Editor-ATS-ETS/releases/latest):
- `TruckSimSaveStudio-Setup-x.y.z.exe`: installs without administrator rights and updates itself.
- `TruckSimSaveStudio-x.y.z-win-x64.zip`: portable; only tells you about a new version.

The application is not digitally signed, so Windows may show a warning. Close the game before saving and turn Steam Cloud off for the profile you edit. A backup is made automatically.

## What it does
Money, experience and skills, trucks, trailers, garages, drivers, map discovery, dealers and recruitment agencies, GPS routes, teleporting the truck to a city's service station, convoy packs.
Tested with ETS2 1.62. American Truck Simulator has not been tested.

The interface is available in English and Romanian.

## Build from source
Requires the .NET 10 SDK.

```powershell
.\test.ps1
```

```powershell
dotnet run --project src\TruckSimSaveStudio.Desktop -c Release
```

## Releasing a new version
1. Raise `<Version>` in `src/TruckSimSaveStudio.Desktop/TruckSimSaveStudio.Desktop.csproj`.
2. Run `.\release.ps1` (requires Inno Setup 6.7 or newer).
3. Create a GitHub release tagged `vX.Y.Z` and attach the two files from `dist` without renaming them.

Installed copies offer it the next time they start.

## Licenses
The map scanner (`src/TruckSimSaveStudio.MapScanner`) is a separate program under GPL v2; see `THIRD_PARTY_NOTICES.md`.

Project notes (in Romanian): `FEATURE_PARITY.md`, `COMPATIBILITY.md`, `TEST_REPORT.md`, `KNOWN_ISSUES.md`, `SAVE_FORMAT.md`.
