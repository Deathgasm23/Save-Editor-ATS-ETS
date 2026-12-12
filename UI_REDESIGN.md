# Redesign interfață

## Structură
- Bară laterală cu grupuri (restrângere la iconițe, stare păstrată), bară de lucru (joc, profil, salvare, reîmprospătare, modificări nesalvate, renunță, salvează), bară de stare.
- Teme: `Themes/Dark.xaml`, `Themes/Light.xaml` (culori) și `Themes/Styles.xaml` (carduri, titluri, statistici). Controalele de bază sunt cele Fluent din WPF. Tema se schimbă fără restart.
- Iconițe: Segoe Fluent Icons. Font: Segoe UI Variable.
- Toate listele folosesc același șablon (`BulkList.xaml`): statistici, căutare, filtru, selecție în masă, tabel virtualizat, bară de acțiuni afișată doar când există selecție.

## Pagini
Panou principal, Salvări și backup, Acțiuni rapide, Jucător, Șoferi, Descoperirea hărții, Orașe, Garaje, Reprezentanțe, Agenții, Trasee GPS, Poziția camionului, Convoi, Camioane, Remorci, Setări/Despre.

## Decizii
- Bara de titlu este cea nativă Windows (cu joc și profil în titlu): maximizarea, redimensionarea și snap layouts rămân intacte.
- Nu există pagini pentru funcții neimplementate (piețe de marfă, vopsea, editor avansat, centru de compatibilitate).

## Capturi
Capturile nu sunt incluse în depozit.

## Nefăcut din specificație
Bară de titlu proprie, ascundere coloane, filtre avansate combinate, progres pe pași la salvare (există doar indicatorul de activitate), carduri pentru abilitățile jucătorului, editare direct în tabel.

## Neverificat
DPI 125–200%, rezoluții peste 1400×860, cititor de ecran real, navigare completă din tastatură.

## Adăugat în a doua rundă
- Ecran de început cu profilurile; acțiuni frecvente pe panoul principal.
- Șoferi, camioane, remorci și garaje ca și carduri, cu panou de detalii și acțiuni pentru un singur element; tabelul rămâne disponibil.
- Fereastră de revizuire înaintea salvării, dialoguri proprii, notificări, grupuri pliabile, trecere lină între pagini (oprită dacă Windows are animațiile dezactivate).
- Limită: cardurile nu sunt virtualizate (cel mult câteva sute de garaje).
