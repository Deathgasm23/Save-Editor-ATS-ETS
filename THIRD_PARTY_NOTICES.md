# Componente și surse terțe

- **TS SE Tool** (LIPtoH), Apache 2.0 — referință funcțională. https://github.com/LIPtoH/TS-SE-Tool
- **SII_Decrypt** (TheLazyTomcat), MPL 2.0 — sursa cunoștințelor despre formatele `ScsC` și `BSII` și a cheii; codul de aici e o implementare proprie în C#. https://github.com/TheLazyTomcat/SII_Decrypt
- **xUnit**, Apache 2.0 — doar pentru teste.

## TruckLib, TruckLib.HashFs, TruckLib.Sii, TruckLib.Models (sk-zk)
Folosite doar de `TruckSimSaveStudio.MapScanner`. TruckLib: GPL v2 (textul în folderul proiectului de scanare); de aceea scanerul este un program separat, iar editorul nu îl leagă. La distribuire, sursa scanerului trebuie oferită împreună cu binarul.
