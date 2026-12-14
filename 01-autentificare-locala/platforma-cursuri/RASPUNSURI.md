# Platforma de cursuri trece la Keycloak

Am lucrat pe ramura `keycloak`, pornită din `main`. `main` a rămas cum era. Codul e în `Cursuri/`. Aici am trecut configurarea din Keycloak (care nu ajunge în `realm-universitate.json`, deci altfel s-ar pierde) și răspunsurile la întrebări.

## Ce am configurat în Keycloak (cerințele 1-3)

În realm-ul `universitate` am creat clientul `cursuri`. E un client OpenID Connect confidențial (*Client authentication* pornit) și are activ doar *Standard flow*. *Direct access grants* l-am debifat, iar PKCE e pe S256. Adresele sunt toate pe `https://localhost:7101`:

- redirect URI: `/signin-oidc`;
- post logout: `/signout-callback-oidc`;
- web origin: adresa de bază.

În `cursuri-dedicated` am oprit *Full scope allowed*, ca să nu ajungă în token rolurile altor clienți.

Pe client am definit trei roluri: `student`, `profesor` și `administrator`. Rolul `student` l-am dat grupului `studenti`, așa că îl primesc dintr-o dată toți studenții, inclusiv cei pe care Secretariatul îi va înscrie de acum înainte. Pentru profesori am făcut grupul `profesori`, cu rolul `profesor`, și am pus-o pe Andreea Vasile în el.

Rolul de administrator i l-am dat Ioanei Marin direct, nu printr-un grup. Motivul: e un drept pe care îl primește o persoană anume, nu o categorie de oameni. Când e atribuit direct, se vede imediat pe pagina ei. La un grup, oricine ar fi adăugat mai târziu ar deveni administrator, fără ca cineva să fi decis asta explicit pentru el. Tot pentru personal, și mai ales pentru administrator, aș cere și al doilea factor (*Configure OTP*). Dacă un cont de administrator e compromis, sunt afectați toți utilizatorii.

Ca să apară ce trebuie în ID token, am adăugat două mappere în `cursuri-dedicated`:

- un *User Client Role* pe clientul `cursuri`, cu claim-ul `roles` (multivalued);
- un *User Attribute* pentru `student_id`.

Am verificat apoi în *Evaluate*:

- Ana are `roles: ["student"]` și `student_id: "S2026001"`;
- Andreea are doar `roles: ["profesor"]`;
- Ioana Marin are doar `roles: ["administrator"]`.

Nu mai apar nici `reader` de la Bibliotecă, nici rolul `student` al Secretariatului.

## Autentificarea și legarea conturilor (cerințele 4-5)

Secretul clientului l-am pus în user-secrets (`Keycloak:ClientSecret`), deci nu e în niciun fișier din repo.

După ce Keycloak validează token-ul, în `OnTokenValidated` (fișierul `Services/AccountMapping.cs`) caut contul de pe platformă. Studenții îi caut după `student_id`, iar personalul după `preferred_username`. Sesiunea o construiesc în `UserPrincipal.Create(account, token)`, unde se vede de unde vine fiecare informație:

- contul, numele și matricolul au issuer `Cursuri`;
- `sub` și rolurile au issuer-ul Keycloak-ului.

Rolul îl iau acum din token, nu din atributul `rol` al contului.

Cel mai mult am stat pe decizia pentru cazul în care cineva se autentifică în Keycloak, dar nu are cont pe platformă. Am ales să opresc procesarea cu `HandleResponse` și să-l trimit pe o pagină „No account”, fără să-i creez sesiune pe platformă. Am respins celelalte două variante:

- să-i creez contul automat ar fi însemnat să aduc înapoi, pe ascuns, exact înregistrarea pe care o scoteam;
- `context.Fail` ar fi afișat o pagină de eroare din care utilizatorul n-ar fi înțeles nimic.

Pentru că sesiunea din Keycloak rămâne deschisă, pe pagină am pus și un buton de deconectare din Keycloak.

Am testat cele cinci cazuri cerute:

- **Ana** (`s2026001`) intră în contul `ana.popescu`, găsit după matricol, și are rolul `student`.
- **Andreea** intră ca profesor, fără matricol. Pe `/Admin/Users` primește *Access denied*.
- **Ioana Marin** intră ca administrator și vede pagina Users.
- **Ioana Stan** (`S2026003`) există la Secretariat și în Keycloak, dar nu și pe platformă, așa că ajunge pe pagina „No account”.
- **Elena Dumitru** nici nu ajunge la platformă: Keycloak îi răspunde „Invalid username or password”, pentru că ea nu există acolo.

Cazul Elenei mi s-a părut cel mai interesant. Contul ei de pe platformă există în continuare, dar nimeni nu mai poate intra în el, deci e un cont orfan. Până acum, platforma îi verifica singură parola. De acum, singura cale de intrare e prin Keycloak, iar acolo ajung doar studenții din registrul Secretariatului. Înmatricularea ei a expirat, deci nu e acolo. Contul ar trebui șters sau arhivat de cineva de la platformă.

## Identitate declarată vs. identitate centralizată (cerința 6)

În exercițiul 15, oricine își putea face un cont, de exemplu `ana.p`, și își scria singur numele și matricolul. Acestea aveau issuer `Self-asserted` și nu le verifica nimeni. Acum studentul nu mai declară nimic. Numele și matricolul vin din registrul Secretariatului, care l-a creat în Keycloak și i-a trimis invitația. Înainte, Ioana Marin putea cel mult să compare ulterior, în coloana „Secretariat check”, ce scrisese utilizatorul cu registrul, dar contul exista deja și putea fi folosit. Acum verificarea se face înainte de prima autentificare, când Secretariatul îl înscrie. Keycloak garantează că cel care se autentifică e chiar persoana înscrisă: a dovedit prin linkul de invitație că are acces la emailul din registru și are parolă și al doilea factor. Studentului îi rămâne doar să aibă grijă de parolă și de telefonul cu TOTP. Am verificat că înregistrarea e oprită și în Keycloak (*Realm settings > Login > User registration*), iar `/Account/Register` dă acum 404.

## Ce a dat platforma la schimb (cerința 7)

Comanda `git grep -n -E "Parola.2026|PasswordHasher|VerifyPassword|ResetPassword|AdminPassword"`, rulată în folderul platformei, nu mai găsește nimic.

**Responsabilități de care platforma a scăpat:**

- păstrarea parolelor și a hash-urilor;
- formularul de login și verificarea parolei;
- apărarea împotriva ghicirii parolelor și a încercărilor repetate (brute force, credential stuffing);
- resetarea parolelor și parola de administrator din configurare;
- al doilea factor;
- crearea conturilor și verificarea identității la înscriere;
- gestionarea rolurilor.

**Responsabilități care au rămas la platformă:**

- cookie-ul ei de sesiune (`cursuri.session`): cât durează, când expiră, deconectarea;
- registrul propriu de conturi și legătura dintre o identitate din Keycloak și un cont local;
- secretul clientului, care trebuie ținut în siguranță;
- verificarea corectă a răspunsului OIDC (PKCE, redirect URI, `returnUrl` doar local);
- autorizarea pe pagini, cu `[Authorize]`;
- decizia pentru cei care nu au cont.

## Pagina Users și consola Keycloak (cerința 8)

Am făcut pagina Users read-only. Am scos schimbarea rolului, resetarea parolei și ștergerea, atât din registru, cât și din controller și view. Pagina arată acum conturile platformei și, pentru fiecare utilizator care s-a logat de la pornire, rolurile din ultimul token și ora logării.

Coloana „Secretariat check” am păstrat-o. Ea scoate la iveală conturi pe care Keycloak nu le vede, cum e cel al Elenei, cu matricolul expirat.

`[Authorize(Roles = "administrator")]` a rămas neschimbat și funcționează:

- Ana și Andreea primesc *Access denied*;
- Ioana Marin vede pagina;
- cine nu e logat e trimis la Keycloak.

| Operația | Înainte, pe pagina Users | Acum, în consola Keycloak |
|---|---|---|
| Creare cont | nu exista pe pagină: conturile erau create la pornire sau se înregistra oricine singur | *Users > Add user*, sau Secretariatul prin Admin REST API; doar administratorii realm-ului; rămâne urmă în *Admin events* |
| Schimbare rol | lista de roluri de pe pagină, la îndemâna oricărui administrator al platformei; nu rămânea nicio urmă, doar un mesaj de confirmare | *Role mapping* sau grupurile `studenti` / `profesori`; doar administratorii realm-ului; *Admin events* |
| Resetare parolă | butonul „Reset password”, care afișa o parolă temporară; fără jurnal | *Credentials > Reset password* sau acțiunea *Update Password*, prin care utilizatorul își alege singur parola; *Admin events* |
| Ștergere | butonul „Delete”, ireversibil și fără jurnal | comutatorul *Enabled* (dezactivare reversibilă) sau ștergerea propriu-zisă; *Admin events* |

Pe scurt, înainte fiecare aplicație își administra singură utilizatorii și nu rămânea nicio urmă a modificărilor. Acum totul se face într-un singur loc, de către oameni cu drepturi separate, și fiecare operație apare în *Admin events*.

## Copii și surse autoritare (cerința 9)

Uitându-mă la „Who am I”, toate claim-urile sunt de fapt copii:

- `nameidentifier` și `name` sunt copiate din registrul platformei, care rămâne sursa lor;
- `matricol` vine, în original, din registrul Secretariatului;
- `sub` și rolurile sunt copiate din Keycloak în momentul în care m-am logat.

Pentru rolul Anei, sursa autoritară e acum Keycloak, prin faptul că e în grupul `studenti`. Atributul `rol` din registrul platformei nu mai e folosit nicăieri în sesiune. Cred că ar trebui scos: o copie pe care nu o citește și nu o actualizează nimeni ajunge, mai devreme sau mai târziu, să contrazică sursa și să încurce pe cineva. Problema e că platforma ține rolurile în cookie și nu le mai cere niciodată din nou, așa că rolul din sesiune rămâne o fotografie de la momentul logării.

Experimentele au confirmat exact asta.

**Experimentul 1.** Cu Ana logată, am scos-o din grupul `studenti` în Keycloak. La reîncărcarea paginii „Who am I” avea tot rolul `student`, pentru că cookie-ul păstrase copia de la login. După logout și login din nou, rolul a dispărut complet: pe pagina Users apărea `none`. Contul, numele, matricolul și `sub` au rămas, pentru că legarea se face după matricol, nu după rol. La final am pus-o înapoi în grup.

**Experimentul 2.** Am repetat cu Ioana Marin, care avea deschisă pagina Users. După ce i-am scos rolul `cursuri:administrator` în Keycloak, a putut în continuare să reîncarce pagina Users și să o folosească, deci administra cu un drept pe care nu-l mai avea. Abia după un login nou a dispărut linkul Users din meniu, iar `/Admin/Users` i-a dat *Access denied*. La final i-am redat rolul.

**Concluzia mea.** Când retrag un drept în Keycloak, platforma află abia la următoarea autentificare a utilizatorului. Până atunci e o fereastră în care cineva poate folosi un drept care i-a fost retras. Fereastra durează cât sesiunea platformei, care expiră după 30 de minute de inactivitate, dar se prelungește cât timp utilizatorul e activ. Pentru o aplicație reală aș scurta sesiunea, aș reîmprospăta token-urile sau aș folosi back-channel logout, ca la Bibliotecă, unde Keycloak anunță singur aplicația când închide o sesiune.
