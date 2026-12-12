# TruckSim Save Studio

Editor de salvări pentru Euro Truck Simulator 2 și American Truck Simulator (Windows 10/11, 64 de biți).
Fără legătură cu SCS Software.

## Instalare
Din [ultima lansare](https://github.com/Deathgasm23/Save-Editor-ATS-ETS/releases/latest):
- `TruckSimSaveStudio-Setup-x.y.z.exe`: instalare fără drepturi de administrator; se actualizează singură.
- `TruckSimSaveStudio-x.y.z-win-x64.zip`: portabilă; doar anunță versiunea nouă.

Aplicația nu e semnată digital, deci Windows poate afișa un avertisment. Închide jocul înainte să salvezi și oprește Steam Cloud pentru profilul modificat. Se face backup automat.

## Ce face
Bani, experiență și abilități, camioane, remorci, garaje, șoferi, descoperirea hărții, reprezentanțe și agenții, trasee GPS, poziția camionului, pachete pentru convoi.
Testat cu ETS2 1.62. American Truck Simulator nu a fost testat.

## Din sursă
Necesită .NET 10 SDK.

```powershell
.\test.ps1
```

```powershell
dotnet run --project src\TruckSimSaveStudio.Desktop -c Release
```

## O versiune nouă
1. Crește `<Version>` în `src/TruckSimSaveStudio.Desktop/TruckSimSaveStudio.Desktop.csproj`.
2. Rulează `.\release.ps1` (necesită Inno Setup 6.7 sau mai nou).
3. Creează pe GitHub o lansare cu eticheta `vX.Y.Z` și atașează cele două fișiere din `dist`, fără să le redenumești.

Aplicațiile instalate o propun la următoarea pornire.

## Licențe
Scanerul de hartă (`src/TruckSimSaveStudio.MapScanner`) este un program separat sub GPL v2; vezi `THIRD_PARTY_NOTICES.md`.

Stadiu: `FEATURE_PARITY.md`, `COMPATIBILITY.md`, `TEST_REPORT.md`, `KNOWN_ISSUES.md`. Format: `SAVE_FORMAT.md`.
