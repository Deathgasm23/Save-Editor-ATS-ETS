# Paritate cu TS SaveEditor Tool v0.3.11.0

Referință: `reference/TS-SE-Tool` (commit `64e1912`, licență Apache 2.0).
Inventar făcut din numele controalelor și ale handlerelor din sursă, **nu** din rularea aplicației.
Stadiu: PASS / FAIL / WARNING / PENDING / BLOCKED. Nivelul se editează deocamdată doar prin XP.

| Zonă | Funcție originală | Stadiu |
|---|---|---|
| Profiluri | Comutare ETS2 / ATS | WARNING (ATS netestat) |
| Profiluri | Listă profiluri și salvări | PASS |
| Profiluri | Foldere personalizate (adăugare, editare, tip root/profile/save, joc) | PENDING |
| Profiluri | Deschide folderul salvării | PENDING |
| Profiluri | Redenumire profil | PENDING |
| Profiluri | Clonare profil (completă, profiluri multiple, backup .zip) | PENDING |
| Profiluri | Import / export setări între profiluri (gameplay, audio, controale, shifter layouts) | PENDING |
| Profiluri | Backup profil și restaurare | PENDING |
| Salvare | Încărcare, închidere, scriere | PASS |
| Salvare | Decriptare în fișier (buton Decrypt) | PENDING |
| Salvare | Reîmprospătare | WARNING (netestat manual) |
| Jucător | Nivel: MIN, -10, -1, +1, +10, MAX | PENDING |
| Jucător | Skill-uri | WARNING (neverificate în joc) |
| Jucător | Culori utilizator: adăugare slot, picker, ștergere | PENDING |
| Jucător | Partajare culori: import / export | PENDING |
| Companie | Bani, împrumuturi, sediu (HQ) | WARNING (doar banii; verificați în joc) |
| Garaje | Cumpărare, upgrade, downgrade, vânzare | WARNING (cumpărare și upgrade verificate în joc; downgrade și vânzare PENDING) |
| Garaje | Mutare camioane și șoferi între garaje | PENDING |
| Garaje | Relocare conținut la vânzare | PENDING |
| Garaje | Selectare toate / niciunul | PASS |
| Șoferi | Angajare, concediere | PENDING |
| Șoferi | Editor șofer AI (skill-uri) | PENDING |
| Orașe | Vizitare / anulare vizitare, selectare toate | WARNING (vizitarea verificată în joc; anularea nu) |
| Camion | Selectare și setare camion curent | PENDING |
| Camion | Reparare completă și pe componente | WARNING (pe tip de uzură, nu pe componentă; verificată în joc) |
| Camion | Realimentare | WARNING (doar 100%; verificată în joc) |
| Camion | Plăcuță de înmatriculare (cu taguri) | PENDING |
| Camion | Editor vehicul (accesorii: editare, copiere, lipire, ștergere) | PENDING |
| Camion | Copiere / lipire vopsea, detalii, setări complete | PENDING |
| Remorcă | Selectare și setare remorcă curentă | PENDING |
| Remorcă | Reparare completă și pe componente | WARNING (pe tip de uzură; verificată în joc) |
| Remorcă | Plăcuță de înmatriculare | PENDING |
| Remorcă | Copiere / lipire vopsea, detalii, setări complete | PENDING |
| Freight Market | Adăugare, editare, ștergere cursă, golire listă | PENDING |
| Freight Market | Filtre sursă / destinație, destinație și marfă aleatorii | PENDING |
| Cargo Market | Randomizare și resetare listă (pe companie și pe oraș) | PENDING |
| Convoi / GPS | Copiere / lipire poziție curentă | WARNING (butoanele neîncercate) |
| Convoi / GPS | Copiere / lipire traseu GPS | WARNING (butoanele neîncercate) |
| Convoi / GPS | Poziții din mai multe salvări; creare salvări multiple | PENDING |
| Convoi / GPS | Nume și miniaturi personalizate pentru salvările create | PENDING |
| Program | Setări, limbă | PENDING |
| Program | Verificare actualizări | PENDING |
| Program | About, ajutor (PDF, YouTube, forumuri) | PENDING |

Butoanele de donație către autorul original nu se reproduc; atribuirea rămâne în `THIRD_PARTY_NOTICES.md`.

## Module adăugate
| Modul | Funcție | Stare |
|---|---|---|
| Hartă | Descoperire drumuri | PASS (verificat în joc) |
| Reprezentanțe | Detectare și descoperire | PASS (verificat în joc) |
| Agenții | Detectare și descoperire | PASS (verificat în joc) |
| Șoferi | Abilități, experiență, mutare în garaj | WARNING (neverificat în joc) |
| Șoferi | Angajare, concediere, atribuire camion, antrenament, nume | PENDING |
| Poziție | Bibliotecă, mutarea camionului, copiere și lipire | PASS (mutare verificată în joc) |
| Convoi | Pachet cu traseu și poziție de start | PASS (verificat în joc) |
| Convoi | Participanți, formații, curse comune | PENDING |
| GPS | Bibliotecă, preluare, aplicare | PASS (verificat în joc) |
| GPS | Import și export (fișier, text) | WARNING (butoanele neîncercate) |
| GPS | Editare de puncte, hartă interactivă | PENDING |
