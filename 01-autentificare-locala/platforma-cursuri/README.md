# Platforma de cursuri (Cursuri)

Platforma de cursuri online a universității de laborator, a treia aplicație alături de Secretariat și Biblioteca din [`../../02-identitate-federata-keycloak/`](../../02-identitate-federata-keycloak/). Este o aplicație ASP.NET Core MVC (.NET 10), cu datele ținute în memorie. Pe ramura `keycloak` platforma nu mai are parole și nici înregistrare: este al treilea client OpenID Connect (`cursuri`) al realm-ului `universitate` din Keycloak. Aspectul vine din foaia de stil comună `universitate.css`, cu tema `app-cursuri`.

Este starea finală a exercițiilor 1-16 din cursul **Tehnologii pentru Asigurarea Securității și Confidențialității Datelor**: fiecare exercițiu corespunde unui pas (un commit), de la proiectul gol până la administrarea utilizatorilor.

| Exercițiile | Ce adaugă |
|---|---|
| 1-3 | proiectul, tema universității, log-ul cererilor (middleware) |
| 4-5 | catalogul cursurilor (`/Courses`) și serviciul `ICourseCatalog` |
| 6-9 | modelul identității, registrul platformei (`/People`), registrul simulat al secretariatului (`/Secretariat`), aceeași persoană în două contexte |
| 10 | căutarea după numele de utilizator (identificarea) |
| 11-14 | formularul de autentificare, parola verificată de aplicație, cookie-ul de autentificare, pagina „Who am I" (`/Account/Me`), sign-out-ul și paginile care cer autentificare |
| 15 | înregistrarea (`/Account/Register`): conturi create de utilizatori, cu numele și matricolul declarate de ei (issuer `Self-asserted`) |
| 16 | rolurile `student`, `profesor`, `administrator` și pagina „Users" (`/Admin/Users`, doar pentru administratori): schimbarea rolului, resetarea parolei, ștergerea contului și verificarea cu registrul secretariatului |
| ramura `keycloak` | autentificarea prin Keycloak (OIDC, authorization code + PKCE), legarea identității Keycloak de contul platformei, eliminarea înregistrării și a parolelor, pagina „Users" read-only |

## Pornire

Cerințe: SDK-ul .NET 10, certificatul de dezvoltare HTTPS (`dotnet dev-certs https --trust`) și Keycloak pornit din `../../02-identitate-federata-keycloak/deploy` (`docker compose up -d`), cu clientul `cursuri` configurat. Secretul clientului se păstrează în user-secrets, niciodată într-un fișier versionat. Din folderul `Cursuri`:

```bash
dotnet user-secrets set "Keycloak:ClientSecret" "<secretul din Keycloak: Clients > cursuri > Credentials>"
```

Apoi, din acest folder:

```bash
dotnet run --project Cursuri --launch-profile https
```

Aplicația ascultă pe https://localhost:7101 (și pe http://localhost:5101, redirecționat spre HTTPS).

## Conturile platformei

Autentificarea, parolele, al doilea factor și rolurile sunt în Keycloak. Platforma păstrează doar registrul conturilor ei și leagă fiecare identitate Keycloak de un cont: studenții după matricol (claim-ul `student_id`), personalul după `preferred_username`.

| Cont pe platformă | Nume | Matricol | Utilizatorul Keycloak |
|---|---|---|---|
| `ana.popescu` | Ana Popescu | `S2026001` | `s2026001` (grupul `studenti`) |
| `mihai.dumitrescu` | Mihai Dumitrescu | `S2026002` | `s2026002` (grupul `studenti`) |
| `elena.dumitru` | Elena Dumitru | `S2024017` (înmatricularea a expirat) | nu există |
| `andreea.vasile` | Andreea Vasile | - | `andreea.vasile` (grupul `profesori`) |
| `victor.neagu` | Victor Neagu | - | nu există |
| `ioana.marin` | Ioana Marin | - | `ioana.marin` (rolul `cursuri:administrator`, direct) |

O identitate Keycloak fără cont pe platformă (de exemplu, studenta Ioana Stan, `S2026003`) ajunge pe pagina „No account", fără sesiune pe platformă.

Secretariatul este simulat în aceeași aplicație (`InMemorySecretariatRegistry`); toate datele, inclusiv CNP-urile, sunt inventate. Paginile Courses, People și Secretariat cer doar un utilizator autentificat, oricare ar fi rolul lui: Ana, studentă, vede și ea registrul secretariatului, intenționat, ca punct de plecare pentru discuția despre autorizare din curs. Singura pagină protejată pe rol este „Users", cu `[Authorize(Roles = "administrator")]`.
