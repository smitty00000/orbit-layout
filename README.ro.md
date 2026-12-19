# Orbit Layout · beta

[Русский](README.ru.md) · **Română** · [English](README.md)

Un utilitar mic pentru zona de notificare Windows, care corectează textul introdus folosind aranjamentul greșit al tastaturii. Apăsați **Shift din dreapta de trei ori** pentru a converti fragmentul tastat continuu și a schimba aranjamentul pentru introducerea următoare.

`ghbdtn vbh` → `привет мир`

## Descărcare și utilizare

Descărcați arhiva ZIP din secțiunea **Releases** a acestui depozit, dezarhivați-o într-un dosar permanent și porniți `OrbitLayout.exe`. Pictograma albastră **Я** apare lângă ceas, eventual sub săgeata pictogramelor ascunse. Interfața aplicației este deocamdată în rusă.

Eliberați tastele și apăsați scurt **Shift din dreapta de trei ori**, la intervale de cel mult aproximativ o jumătate de secundă. Sunt incluse mai multe cuvinte, spațiile și semnele de punctuație. Repetarea gestului convertește din nou fragmentul urmărit.

- Rusă → engleză (SUA).
- Engleză → rusă.
- Română → rusă. Din rusă se trece întotdeauna în engleză, nu în română.

Sunt necesare Windows 10/11 și .NET Framework 4.8. Corectarea textului funcționează offline; verificarea opțională a actualizărilor folosește GitHub. Executabilul beta nu are semnătură digitală.

## Repornire și jurnal

Orbit Layout repornește automat după o închidere neașteptată. În Managerul de activități apar două procese OrbitLayout.exe. Al doilea îl monitorizează pe primul și nu urmărește tastatura. Pentru a le opri pe ambele, alegeți **Выход** din meniul pictogramei.

Pictograma „Я” este inclusă în executabil. **Открыть журнал** afișează pornirile, opririle și erorile. Jurnalul nu conține textul introdus, tastele apăsate sau conținutul clipboardului.

După două încercări, repornirea automată se oprește. Contorul se resetează după 10 minute de funcționare continuă. Nu se repornește în pauză sau după o ieșire normală. Jurnalul local se află în **%LOCALAPPDATA%\Orbit Layout\OrbitLayout.log**.

## ЯR · 1.5.4 beta

Noua pictogramă „ЯR” a fost creată de Oleg. Orbit Layout reînnoiește periodic conexiunea la tastatură și mouse în pauzele de tastare. Dacă trei apăsări pe Shift dreapta nu au efect, selectați **Восстановить обработку клавиш** din meniul pictogramei și tastați din nou cuvântul.

În Chrome prin Radmin, corectarea a funcționat după pornirea directă ca administrator. Cauza problemei la pornirea prin Task Scheduler rămâne necunoscută.

## Radmin

Am verificat funcția prin Radmin. Acum puteți corecta textul și la distanță apăsând de trei ori tasta Shift din dreapta.

În **Preferences / Настройки**, bifați **„Разрешить программный ввод (Radmin и другие программы)”** și apăsați **„Применить”**. Opțiunea este dezactivată implicit. Windows marchează la fel și apăsările de taste simulate de alte programe, așa că activați opțiunea doar când aveți nevoie de ea.

## Pornire automată și drepturi de administrator

Clic dreapta pe pictogramă → **Preferences / Настройки…** → activați **Запускать вместе с Windows** (pornire odată cu Windows). Pentru aplicații cu drepturi sporite, de exemplu FAR pornit ca administrator, activați și **С правами администратора (для FAR)**. Apăsați **Применить** (Aplicare).

Windows poate solicita o confirmare de administrator la configurare. Pornirea cu drepturi sporite folosește o activitate programată pentru utilizatorul curent, la aproximativ trei secunde după autentificare. Nu se salvează parola. La autentificările următoare nu mai este necesară repornirea manuală sau o nouă confirmare. Instanța deja deschisă nu primește automat drepturi sporite; pentru sesiunea curentă puteți folosi o dată **Перезапустить от администратора…** (Repornire ca administrator).

Sunt gestionate doar activitatea proprie `OrbitLayout-<SID utilizator>` și valoarea `OrbitLayout` din cheia Run a utilizatorului curent. Dezactivați pornirea automată și aplicați setarea înainte de ștergere. După mutarea programului, aplicați setările din noua locație.

## Ce text este urmărit?

Este urmărit un fragment tastat continuu în câmpul curent, de până la 12 000 de caractere. Backspace obișnuit este luat în calcul. Clicul, derularea, deplasarea cursorului, Delete, Enter, Tab, Escape, tastele funcționale, majoritatea combinațiilor Ctrl/Alt/Win și schimbarea câmpului resetează fragmentul. Textul existent anterior și textul lipit nu sunt urmărite. Așteptați aproximativ o jumătate de secundă după selectarea unui câmp nou înainte de a tasta.

Înainte de înlocuire, textul de lângă cursor este copiat și verificat. O nepotrivire anulează operația. Nu tastați și nu mișcați mouse-ul în timpul înlocuirii, care durează de obicei aproximativ o secundă. Formatarea și anularea depind de editor; anularea editării nu schimbă aranjamentul înapoi.

FAR Manager 3 are o cale separată pentru linia de comandă, editor și câmpurile de dialog. Utilitarul nu trimite Ctrl+U, combinația care ar inversa panourile. Căutarea rapidă Alt+literă este tratată separat. Dacă FAR a respins deja caractere pentru că niciun nume de fișier nu corespundea, conversia poate fi anulată. Pluginurile și macrocomenzile pot modifica compatibilitatea.

## Confidențialitate și limitări

Programul folosește mecanisme globale de interceptare a tastaturii și mouse-ului în timpul funcționării. Textul urmărit este păstrat în memorie; la utilizare normală nu este scris într-un jurnal și nu este transmis prin rețea. **Clipboardul este folosit temporar** pentru verificare și, în FAR, pentru lipire, apoi programul încearcă să-i restabilească conținutul. Istoricul Windows și aplicațiile de gestionare a clipboardului pot păstra copiile intermediare. Conținutul mai nou nu este suprascris intenționat la restaurare. Formatele nesuportate sau un clipboard ocupat pot anula operația. Formatele interne OLE nu sunt restaurate ca date de utilizator.

Câmpurile de parole sunt omise când Windows/UI Automation le identifică corect. Identificarea **nu este garantată în toate aplicațiile**, mai ales în controale de consolă sau nestandardizate. Dacă aveți dubii, suspendați utilitarul înainte de introducerea datelor sensibile. Meniul conține **Приостановить** (Pauză) și **Выход** (Ieșire); ieșirea elimină interceptările.

IME, codurile Alt, AltGr, tastele moarte, desktopurile la distanță, alte terminale, completarea automată și controalele nestandardizate nu sunt suportate integral. Un proces obișnuit nu poate trimite introducere către o aplicație cu privilegii mai mari. Folosiți modul de administrator numai când este necesar.

## Stadiul beta, compilare și raportarea problemelor

Aceasta este prima versiune beta publică, derivată dintr-un utilitar testat într-un mediu de lucru privat. Stabilitatea pe termen lung și compatibilitatea pe alte calculatoare sunt încă în evaluare. Ultima modificare elimină `OleFlushClipboard` din restaurarea clipboardului, după o eroare nativă observată în versiunea anterioară; nu este o garanție că orice posibilă eroare a fost eliminată.

Versiunea de bază a fost verificată în câmpuri Windows TextBox și FAR Manager 3.0.6542 x64. Testele clipboardului includ text, mai multe formate, imagini și păstrarea datelor mai noi. Consultați [CHANGELOG.md](CHANGELOG.md) și [instrucțiunile de compilare în engleză](README.md#build-and-tests).

În PowerShell: `./build.ps1`, apoi `./test.ps1`. Rezultatul este în `dist/`; nu sunt necesare pachete NuGet. Rulați `./test.ps1 -Clipboard` **numai într-o sesiune Windows de test de unică folosință**: modifică repetat clipboardul, poate afecta istoricul și doar încearcă să restabilească datele inițiale.

În Issues, indicați versiunea Windows și a aplicației, aranjamentele, modul de privilegii și pașii de reproducere cu text fictiv. Nu publicați parole, conținut privat din clipboard sau dumpuri neanonimizate. Dacă programul se închide, jurnalul Application din Event Viewer poate indica modulul defect.

Dezvoltat cu asistență AI. Licență [MIT](LICENSE).

## Actualizări opționale de pe GitHub (1.5 beta)

În Preferences, activați **Разрешить проверку обновлений на GitHub** și apăsați **Применить**. Verificarea este dezactivată implicit. După activare, utilitarul verifică acest depozit la pornire și zilnic, inclusiv versiunile beta publicate. Deschideți **Обновления…** din meniul pictogramei pentru a verifica manual sau a instala versiunea găsită prin **Обновить**. Detectarea unei versiuni noi nu pornește instalarea.

Este înlocuit doar OrbitLayout.exe; dosarul și setările de pornire automată sunt păstrate. Sunt verificate SHA-256 al ZIP-ului, suma API dacă există și produsul/versiunea executabilului. Versiunea anterioară rămâne în OrbitLayout.exe.previous.exe. Dacă noul proces nu confirmă pornirea, utilitarul restabilește și pornește versiunea veche. Aceasta nu este o verificare a stabilității pe termen lung. Pentru revenire manuală, închideți aplicația și copiați fișierul de rezervă peste OrbitLayout.exe. Dosarele protejate pot necesita repornirea aplicației ca administrator.

Cu permisiunea activată, sunt trimise cereri HTTPS obișnuite către GitHub, care primește IP-ul și un User-Agent cu versiunea aplicației. Textul tastat și clipboardul nu sunt incluse. Suma de control verifică integritatea, nu o semnătură independentă a autorului: actualizările se bazează pe acest cont GitHub și pe versiunile publicate. Debifarea opțiunii și aplicarea opresc verificările în fundal. Corectarea textului funcționează offline.

Preferences include și About: idee și testare — Oleg; programare — Orbit (ChatGPT, OpenAI).