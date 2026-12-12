# Cerințe (rezumat al specificațiilor primite pe 12.12.2026)

C#, .NET 10, WPF, MVVM, offline, fără Python/Electron. ETS2 și ATS 1.62+, DLC-uri și moduri. Paritate completă cu TS SE Tool v0.3.11.0.
Reguli: backup obligatoriu, scriere sigură, nimic inventat, fără butoane nefuncționale, „gata” numai cu dovadă din joc.

## Ordinea de prioritate
1. Motor de salvare. 2. Orașe. 3. Garaje. 4. Camioane. 5. Remorci. 6. Jucător și skill-uri. 7. Economie.
8. Freight Market. 9. Cargo Market. 10. Restul.

## Selecție în masă (toate listele)
Checkbox, Select All (tot), Select Filtered, Deselect, Invert, căutare, sortare, filtre, contor, meniu contextual,
raport real după operațiune (selectate / modificate / deja așa / sărite / eșuate).

## Editare
- Orașe: toate, inclusiv nevizitate; Visit/Unvisit. Țară, DLC/mod.
- Garaje: toate; Buy, Upgrade, Max, Buy & Max, sediu; „Free Edit” implicit, „Deduct Cost” opțional.
- Camioane/remorci: Repair pe componente, wear, permanent wear, refill (%, cantitate, AdBlue), Full Restore; remorci în combinații.
- Șoferi: angajare, concediere, atribuire, mutare, skill-uri individual și în masă.
- Jucător: nivel, XP, puncte de skill, skill-uri. Economie: set/add/remove, preset-uri.
- Freight Market, Cargo Market, culori, profiluri (redenumire, clonare, import/export), GPS/convoi (experimental).
- Quick Actions cu preset-uri, preview, un singur backup și un singur commit.
- Backup/recuperare, editor SII avansat, setări, 10 limbi (EN și RO obligatorii), installer, ZIP portabil.

## Descoperirea hărții (etapă separată, cere scanner de hartă)
- Drumuri, prefab-uri, zone: UID-uri reale din `.scs`/`.base`, `discovered_items`, 100% verificat în joc.
- Dealeri, agenții de recrutare, companii, puncte de vedere, repere foto, stații de autobuz, Quick Travel.
- Catalog în cache, invalidat la update, DLC, mod sau ordine de încărcare; export/import JSON versionat.
- Referințe (verifică licențele): TS-SE-Tool, Yasser5711/ets2-ats-save-editor, ySergi/ETS2SE-CLI, sk-zk/TruckLib.
