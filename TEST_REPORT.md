# Raport de teste — 12.12.2026

`test.ps1 -Saves <Documents ETS2 1.62.3.3>`: **PASS**, 8 din 8, niciunul sărit.

| Acoperit | Stadiu |
|---|---|
| Document neschimbat identic; editare doar pe liniile atinse; documente stricate respinse | PASS |
| Decodare BSII (fișier sintetic) și fișier trunchiat | PASS |
| Toate `game.sii`, `info.sii`, `profile.sii` locale: decodare, dus-întors, bani și XP citibile, referințe rezolvate | PASS |
| Backup, restaurare, refuz (joc pornit, fișier schimbat, backup imposibil) | PASS (pe fișiere de probă) |
| Rollback după o verificare eșuată a fișierului scris | PENDING (netestat) |
| Încărcare în joc a unei salvări modificate | PENDING |
| ATS | BLOCKED (jocul nu e instalat) |

## Actualizare: proba în joc

- Jocul a marcat profilul `Test` „incompatibil”. Din `game.log.txt`: `profile.sii`, linia 30, nume de câmp lipsă (5 linii stricate, scrise la 22:02, înaintea primei scrieri a aplicației).
- Parserul acceptă acum numai linii `nume: valoare`. Rezultat: 8 din 9 teste trec; testul pe salvări reale dă **FAIL** doar pe acest `profile.sii` stricat.
- Încărcarea salvării `PROBA_EDITOR` în joc: PENDING.
- `profile.sii` din `Test` reparat (backup în `backups/`); după reparație **9 din 9 teste trec**. `profile_backup.sii` a rămas stricat, neatins.
- **PASS în joc:** `PROBA_EDITOR` s-a încărcat cu 1.234.567, iar salvarea nouă făcută de joc păstrează suma.
- Prima fereastră WPF: compilare fără avertismente, 12 din 12 teste trec; pornită, a încărcat salvarea `TEST1` cu valorile corecte.

## Editare în masă (12.12.2026)

- 17 din 17 teste trec.
- Pe copii ale două salvări reale: vizitare toate orașele (319/317), cumpărare și maximizare toate garajele (218), reparare și alimentare 5 camioane, reparare 4 remorci; după scriere și recitire nu rămâne nimic nefăcut.
- În fereastră: „Selectează tot” + „Cumpără și îmbunătățește la maximum” pe 218 garaje, fără salvare: PASS.
- Încărcare în joc după operațiuni în masă: PENDING.
- **PASS în joc (confirmat de utilizator, ETS2 1.62):** orașele vizitate și garajele cumpărate și maximizate apar după încărcare.
- **PASS în joc (confirmat de utilizator):** camioanele și remorcile apar reparate după „Restaurare completă”.
- Quick Actions: toate acțiunile aplicate pe `TEST1` în fereastră, fără salvare; raportul corespunde datelor. Încărcarea în joc după Quick Actions: nefăcută separat (folosește aceleași operațiuni).

## Module noi și redesign
- **PASS automat:** 24/24 teste (descoperire hartă, liste mari, șoferi, reprezentanțe, cache de hartă, citirea tuturor salvărilor locale).
- **PASS pe date reale:** scanarea a citit 150.628 elemente explorabile (97.007 drumuri), 128 reprezentanțe, 123 agenții, 328 orașe. Din 3.398 elemente deja descoperite de joc și prezente în hartă, filtrul omite unul. Toate cele 8 orașe cu reprezentanță și 4 cu agenție verificate se regăsesc.
- **WARNING:** 663 de identificatori din salvările unui profil nu există în harta actuală; se păstrează neatinși.
- **PASS pe copie:** salvare cu 151.292 elemente descoperite, 128 reprezentanțe și șoferi la maximum, scrisă și recitită în 0,6 s.
- **PASS în aplicație (fără scriere pe disc):** scanare, preset „profil deblocat” (drumuri, orașe, reprezentanțe, agenții 100%), abilități șoferi, teme, fereastră 1000×620.
- **PASS în joc (confirmat de utilizator):** drumurile, reprezentanțele și agențiile apar descoperite.
- **PENDING în joc:** șoferi (abilități, experiență, mutare).
- **BLOCKED:** ATS (neinstalat).

## Trasee GPS
- **PASS automat:** citire, export, import, aplicare; datele greșite sunt refuzate.
- **PASS pe copii:** un traseu de 4 puncte aplicat și recitit identic pe 56 de salvări locale.
- **PASS în aplicație:** adăugarea în bibliotecă din salvarea încărcată.
- **PASS în joc (confirmat de utilizator):** traseul aplicat în TEST1 apare pe hartă.
- **PENDING:** butoanele de import/export de fișier și copiere/lipire nu au fost apăsate în test.

## Poziția camionului
- **PASS automat:** preluare, mutare, resetarea remorcilor; pozițiile greșite sunt refuzate.
- **PASS pe copii:** o poziție aplicată și recitită identic pe 56 de salvări locale.
- **PASS în aplicație (fără scriere pe disc):** adăugare în bibliotecă și mutare.
- **PASS în joc (confirmat de utilizator):** camionul apare în noul loc, cu remorca după el.
- **PENDING:** butoanele de copiere, lipire și ștergere nu au fost apăsate în test.

## Pachet de convoi
- **PASS automat:** traseul și poziția trec în altă salvare; o salvare care nu poate primi totul nu este modificată; pachetele greșite sunt refuzate.
- **PASS în aplicație (fără scriere pe disc):** creare din salvare și aplicare.
- **PASS în joc (confirmat de utilizator):** camionul apare la start și traseul pe hartă.
- **PASS (utilizator):** export și import de fișier.
- **PENDING:** copiere și lipire nu au fost apăsate în test.

## Versiunea portabilă
- **PASS:** publicare self-contained; scanerul publicat citește harta (150.628 elemente, 128 reprezentanțe, 123 agenții, 328 orașe); aplicația publicată pornește.
- **PASS:** arhiva ZIP (121 MB) conține sursa scanerului și a celor 5 biblioteci GPL; dezarhivată, aplicația și scanerul pornesc.
- **PENDING:** proba pe alt calculator.

## Interfață, runda a doua
- **PASS automat:** 41 de teste trec, unul sărit.
- **PASS în aplicație (fără scriere pe disc):** ecran de început, carduri și detalii, acțiune de pe panou, fereastra de revizuire, notificare, temă deschisă la 1000×620.
- **PENDING:** deschiderea unui profil din ecranul de început, acțiunile din panoul de detalii, o salvare prin noua fereastră, restrângerea grupurilor, tastatură și cititor de ecran.

## Actualizare automată și installer (1.1.0)
- **PASS automat:** 47 de teste trec, unul sărit.
- **PASS pe acest PC:** instalare într-un folder de probă, instalare peste aplicația deschisă (se închide și repornește), dezinstalare, căutarea actualizării pe GitHub fără lansări, rescanarea hărții când lipsește scanarea curentă.
- **PENDING:** descărcarea și instalarea unei lansări reale (necesită două lansări), avertismentul de versiune de joc netestată (nu există un joc mai nou).

## Teleportare (1.1.3)
- **PASS automat:** 54 de teste trec, unul sărit.
- **PASS pe o copie de salvare reală:** camionul condus și un camion liber mutați cu remorca; remorca rămâne la aceeași distanță; camioanele cu șofer angajat sunt refuzate.
- **PASS în joc (confirmat de utilizator):** după teleportare camionul apare la service-ul ales.
- **PENDING:** remorca în joc și alegerea altui camion decât cel condus.

## Redesign (1.2.0)
- **PASS automat:** 54 de teste trec, unul sărit.
- **PASS în aplicație (fără scriere pe disc):** pornire la 1500×900 și 1280×720; Orașe, Garaje, Camioane, Panou principal, Teleportare; butonul „Vizitează” fără bife deschide lista, cu „Selectează tot” marchează orașele în memorie.
- **PENDING:** celelalte butoane din stânga, o salvare prin noua interfață, „Deschide folderul”, butoanele ferestrei, DPI, tema închisă.

## 2.5.0

- Teste: 59 trecute, 1 sărit, 0 eșuate.
- Probat în aplicație, fără salvare pe disc: crearea unei curse (Aalborg → Aarhus), întrebarea de la clic pe hartă, afișarea paginilor noi.
- Probat în memorie pe o salvare reală: angajare, concediere, creare de cursă; documentul se parsează după ele.
- Neverificat: cursele, angajarea și concedierea în joc; copierea setărilor pe profiluri reale (doar teste cu foldere de probă).
