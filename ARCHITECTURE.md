# Arhitectură

| Proiect | Rol |
|---|---|
| `SiiParser` | decriptare ScsC, decodare BSII, document SII editabil |
| `SaveEngine` | încărcare, backup, scriere atomică cu verificare și rollback |
| `Core` | logica pe salvare: jucător, orașe, garaje, flotă, șoferi, explorare hartă |
| `Desktop` | WPF + MVVM (CommunityToolkit.Mvvm) |
| `MapScanner` | program separat (GPL v2, leagă TruckLib): citește arhivele jocului și scrie un fișier text |
| `Tests` | xUnit |

## Scanarea hărții
Aplicația pornește `scanner/TruckSimSaveStudio.MapScanner.exe <folder joc> <hartă> <ieșire>`. Ieșirea are linii `I uid tip`, `D oraș marcă`, `A oraș -`, `C oraș țară nume`. Se păstrează în `%LOCALAPPDATA%\TruckSimSaveStudio\MapCache`, cu o amprentă a arhivelor `.scs`: la actualizarea jocului sau la DLC-uri noi se scanează din nou. Modurile din folderul de documente nu sunt citite.

## Salvare
Toate modificările se fac pe copia din memorie. „Salvează” le scrie o singură dată, după un singur backup.
