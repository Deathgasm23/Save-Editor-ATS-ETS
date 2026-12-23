# Redesign interfață (1.2.0, după imaginea de referință)

## Structură
- Bară de titlu proprie (WindowChrome), portocalie: mutare, redimensionare și maximizare rămân ale Windows.
- Bară de lucru: ETS2/ATS, profil, salvare, deschide folderul jocului, reîmprospătare.
- Stânga: Vizitează, Cumpără, Extinde maxim, Repară, Alimentează, Descoperă 100%. Lucrează doar pe elementele bifate; fără bife deschid lista potrivită.
- Dreapta: navigare grupată, joc/profil/salvare, modificări nesalvate, Renunță și Salvează.
- Teme: `Themes/Light.xaml` (crem, implicită) și `Themes/Dark.xaml` (închisă, din Setări).
- Toate listele folosesc `BulkList.xaml`: căutare, filtre, resetare, selecție, acțiuni active doar cu bife, tabel virtualizat.
- Orașe: carduri Garaje și Camion condus, procent de hartă și orașe vizitate, coloane garaj / reprezentanță / agenție.

## Diferențe față de specificație (nefăcute)
- Poze de garaj și camion: nu există asset-uri aprobate, sunt pictograme.
- Steaguri de țară, coloana „Discovered” pe oraș (salvarea nu are această informație), filtru DLC/Mod.
- Piețe de marfă, Paint Studio, editor avansat, centru de compatibilitate, angajare/concediere șoferi: funcțiile nu există, deci nu au pagini.
- Paginile din afara listei de orașe au primit tema și cadrul, nu și un layout nou (Jucător, Skills și Economy rămân o singură pagină; dialogurile au doar culorile noi).
- Progres pe pași la salvare.

## Neverificat
DPI 125–200%, 1920×1080 și peste, maximizare, tema închisă, cititor de ecran, tastatură. Snap layouts din butonul de maximizare (Windows 11) probabil nu mai apar cu bara proprie.
