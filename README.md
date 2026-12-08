# RCLasertag-api

## Kør
```
dotnet run --launch-profile http --urls http://0.0.0.0:5187
```
`0.0.0.0` gør at Raspberry Pi'erne kan nå API'en på PC'ens IP-adresse.

## Endpoints
| Metode | URL | Bruges af |
|---|---|---|
| GET | `/api/players`, `/api/players/{brugernavn}` | Frontend |
| POST | `/api/players` `{ username, email, password, truckName }` | Frontend (registrering) |
| PUT | `/api/players/{brugernavn}/username` `{ newUsername, currentPassword }` | Frontend (profil) |
| PUT | `/api/players/{brugernavn}/password` `{ currentPassword, newPassword }` | Frontend (profil) |
| GET | `/api/trucks` | Frontend |
| POST | `/api/matches` `{ inviterUsername, opponentUsername }` | Frontend (opret kamp) |
| GET | `/api/matches/{id}` | Frontend (live kamp) |
| GET | `/api/matches/active` | - |
| POST | `/api/matches/active/state` `{ round, phase, hp1, hp2, winner, maxHp }` | Pi 1 |

Spiller 1 (den der inviterer) = Pi 1 = venstre side. Spiller 2 = Pi 2 = højre side.
Der kan kun være én aktiv kamp ad gangen; en ny kamp annullerer den gamle.
Kampe og spillere ligger i hukommelsen og forsvinder ved genstart.

Passwords gemmes kun som hash (`Security/PasswordHelper.cs`). Alle mock-spillere har passwordet `torque123`.
Ændring af brugernavn/password kræver det nuværende password (401 hvis det er forkert).
Når en spiller skifter navn, opdateres navnet også i eksisterende kampe.
