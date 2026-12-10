# RCLasertag-api

## Kør
```
dotnet run --launch-profile http --urls http://0.0.0.0:5187
```
`0.0.0.0` gør at Raspberry Pi'erne kan nå API'en på PC'ens IP-adresse.

## Swagger
Under udvikling kan alle endpoints ses og prøves på http://localhost:5187/swagger.
Log ind med `POST /api/auth/login`, tryk på **Authorize**, og indsæt `token` fra svaret.

## Endpoints
Skift af ikon, sletning af brugere (kun administrator) og logout kræver headeren `Authorization: Bearer <token>` fra login. Et login udløber efter 7 dage.
Nye endpoints, der kræver login, skal bare have `[Authorize]`. `User.Identity.Name` er så brugernavnet.

### Spillere og login
| Metode | URL | Bruges af |
|---|---|---|
| GET | `/api/players`, `/api/players/{brugernavn}` | Frontend (profil og statistik) |
| POST | `/api/players` `{ username, email, password, truckName, avatar? }` | Frontend (registrering) |
| PUT | `/api/players/{brugernavn}/username` `{ newUsername, currentPassword }` | Frontend (profil) |
| PUT | `/api/players/{brugernavn}/password` `{ currentPassword, newPassword }` | Frontend (profil) |
| PUT | `/api/players/{brugernavn}/avatar` `{ avatar }` | Frontend (skift profilikon, kun eget) |
| DELETE | `/api/players/{brugernavn}` | Frontend (administrator fjerner en bruger: 204, 401 uden login, 403 hvis ikke admin, 404 ukendt, 400 hvis målet er admin) |
| POST | `/api/auth/login` `{ username, password }` | Frontend (log ind, giver et token) |
| POST | `/api/auth/logout` | Frontend (log ud) |
| GET | `/api/avatars` | Frontend (de ikoner man kan vælge) |
| GET | `/api/trucks` | Frontend |
| GET | `/api/leaderboard` | Frontend (rangliste, sorteret efter sejre) |
| GET | `/api/jokes` | Frontend (tilfældig joke på forsiden) |

### Kampe
| Metode | URL | Bruges af |
|---|---|---|
| POST | `/api/matches` `{ inviterUsername, opponentUsername }` | Frontend (opret kamp) |
| GET | `/api/matches/{id}` | Frontend (live kamp) |
| GET | `/api/matches/active` | Pi 1 (finder den aktive kamp) |
| POST | `/api/matches/active/state` `{ round, phase, hp1, hp2, winner, maxHp }` | Pi 1 |

Spiller 1 (den der inviterer) = Pi 1 = venstre side. Spiller 2 = Pi 2 = højre side.
Der kan kun være én aktiv kamp ad gangen; en ny kamp annullerer den gamle.
Kampe og spillere ligger i hukommelsen og forsvinder ved genstart.

Passwords gemmes kun som hash (`Security/PasswordHelper.cs`). Alle mock-spillere (`MockData/MockPlayers.cs`) har passwordet `torque123`.
Mock-administratoren er `RubberDuck` (password `torque123`). Login-svaret indeholder `isAdmin`. En fjernet spiller forsvinder fra leaderboardet, kan ikke logge ind, og alle spillerens logins bliver ugyldige.
Ændring af brugernavn/password kræver det nuværende password (401 hvis det er forkert).
Et nyt password logger spilleren ud alle andre steder. Det token, der sendes med i `Authorization`, bliver ved med at virke.
Kampe gemmer spillernes id, så et nyt navn også vises i gamle kampe. Er spilleren slettet, vises "Slettet spiller".
Når Pi 1 sender `RESULT` med en vinder, får vinderen en sejr, den anden et nederlag, og begge får deres træffere lagt til (træffere = det HP modstanderen mistede). En kamp tælles kun med én gang.

## Konfiguration
Jokes hentes fra API Ninjas. Sæt nøglen som user secret, så den ikke ender i git:
```
dotnet user-secrets set "ApiNinjas:ApiKey" "<din nøgle>"
```
Uden nøglen svarer `/api/jokes` med 503.
