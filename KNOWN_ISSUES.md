# Probleme cunoscute și limite

- Steam Cloud: profilurile din `steam_profiles` sunt doar în citire.
- Nu există Undo/Redo, doar „Renunță la modificări”.
- Ordinea biților ADR (1, 2, 3, 4, 6, 8) nu e verificată în joc.
- Aplicația nu e încă împachetată (self-contained, installer).
- Neverificate în joc: XP, skill-uri, ADR, sediu.
- HMAC-ul din antetul `ScsC` nu e verificat.
- Decodorul cunoaște doar tipurile BSII întâlnite și cele documentate; la un tip necunoscut se oprește cu eroare.
- Jocul e detectat ca pornit după numele proceselor `eurotrucks2` și `amtrucks`.
- Orașe și companii: lista vine din salvare (unitățile `company`); țara, statul și DLC-ul/modul nu sunt afișate, pentru că cer citirea arhivelor jocului.
- Garaje: doar „Free Edit” (nu se scad bani); downgrade și vânzare lipsesc.
- Camioane și remorci: repararea e pe tip de uzură, nu pe componentă; AdBlue, procent ales de combustibil (în interfață), plăcuțe și culori lipsesc. „Uzura permanentă” = `integrity_odometer`, ca în original.
- Piețele de marfă: neimplementate. Quick Actions: fără preset-uri proprii salvate.

## Module noi
- Șoferii apar cu număr (#295), nu cu nume.
- Mutarea unui șofer nu verifică dacă are o cursă în desfășurare; camionul rămâne în garajul vechi.
- Scanarea hărții nu are progres pe sectoare (biblioteca nu îl raportează), doar indicator de activitate.
- Modurile de hartă și hărțile de eveniment nu sunt citite.

## Trasee GPS
- Un traseu depinde de hartă: pe o hartă cu alte moduri punctele pot cădea în afara drumurilor.
- Punctele nu se editează individual.

## Poziția camionului
- O poziție dintr-o hartă cu alte moduri sau DLC-uri poate fi sub teren. Restaurează backupul dacă se întâmplă.
- O salvare în care nu s-a condus niciodată nu are poziție; mutarea acolo poate să nu aibă efect.
