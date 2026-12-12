# Formatul salvărilor

Verificat pe 12.12.2026, numai prin citire, pe salvările locale ETS2 1.62.3.3.

## Straturi

1. **Text** (`SiiN`): text simplu, `SiiNunit { unit : id { ... } }`.
2. **Binar** (`BSII`): versiunea **3** în 1.62.
3. **Criptat** (`ScsC`): antet de 56 de octeți, apoi AES-256-CBC peste date zlib.

| Offset | Lungime | Conținut |
|---|---|---|
| 0 | 4 | `ScsC` |
| 4 | 32 | HMAC (neverificat de noi) |
| 36 | 16 | IV |
| 52 | 4 | dimensiunea necomprimată (uint32 LE) |
| 56 | restul | date criptate |

Cheia AES este cea publică din proiectul `SII_Decrypt` (TheLazyTomcat).

## Rezultate pe fișierele locale

| Fișier | Conținut |
|---|---|
| `game.sii` | 25 `ScsC`→`BSII`, 1 `ScsC`→text, 4 text |
| `info.sii` | 29 `ScsC`→text, 1 text |
| `profile.sii` | 3 `ScsC`→text, 1 text |

Toate fișierele `ScsC` s-au decriptat, iar dimensiunea a corespuns antetului. Există și câteva fișiere goale (0 octeți): aplicația trebuie să le raporteze, nu să crape.

`config.cfg` are acum `g_save_format "2"` (text). Salvările binare sunt cel mai probabil mai vechi decât această setare (neverificat).

`info.sii`: `version: 105`, `info_version: 1`, lista `dependencies` cu DLC-urile.

## Unități în cel mai mare `game.sii` (7,9 MB)

`economy_event` 9000, `job_offer_data` 6499, `line_offer_data` 2363, `company` 1886, `garage` 237, `vehicle` 34, `driver_ai` 354, plus `economy`, `player`, `bank` câte una.

## Decizie de scriere

Aplicația scrie `game.sii` ca **text simplu**, cum face și originalul: nu e nevoie de serializator BSII sau de criptare.
Sfârșiturile de linie sunt LF, ca în textul scris de joc.
**PENDING:** de confirmat în joc că 1.62 încarcă o salvare rescrisă astfel.

## Decodorul

- Decodorul BSII v3 e scris (`src/TruckSimSaveStudio.SiiParser/Bsii.cs`). Pe toate salvările locale se termină fără erori, referințele `_nameless` se rezolvă, iar forma valorilor corespunde textului scris de joc în cele 536 de câmpuri comune (nu sunt comparate aceleași stări valoare cu valoare).
- `SII_Decrypt.dll` din original nu a fost testat pe BSII v3.

## Explorare și șoferi
- `economy.discovered_items[]`: identificatorii numerici ai drumurilor, prefab-urilor și zonelor de hartă explorate. Se adaugă, nu se șterge nimic.
- `economy.unlocked_dealers[]`, `economy.unlocked_recruitments[]`: nume de orașe.
- `player.drivers[]`: șoferii angajați (primul este jucătorul, `driver_player`); ceilalți sunt unități `driver_ai`.
- `driver_ai`: `adr` (un bit pe clasă), `long_dist`, `heavy`, `fragile`, `urgent`, `mechanical` (0–6), `experience_points`, `hometown`, `current_city`.
- `garage.drivers[i]` folosește camionul din `garage.vehicles[i]`.

## GPS
`economy.stored_gps_behind_waypoints[]` (trecute), `stored_gps_ahead_waypoints[]` (urmează), `stored_gps_avoid_waypoints[]` trimit la unități `gps_waypoint_storage { nav_node_position: (x, y, z); direction: any|forward|backward }`, în unități de 1/256. La aplicare toate punctele ajung în „ahead”. `stored_gps_waypoints_history` și listele de multiplayer (`stored_online_*`) nu se modifică.

## Poziția camionului
`player.truck_placement: (x, y, z) (w; x, y, z)` în metri și cuaternion; numerele neîntregi sunt biții float-ului (`&xxxxxxxx`). `(0, 0, 0) (1; 0, 0, 0)` înseamnă „fără poziție”. La mutare, `trailer_placement` și `slave_trailer_placements[]` se resetează, iar jocul repune remorcile.

## Pachet de convoi (fișier JSON, nu parte din salvare)
`{ format: "trucksim-convoy-pack", version: 1, name, game, route, position }`; `route` și `position` au formatul din paginile GPS și Poziție, iar unul dintre ele poate fi `null`.
