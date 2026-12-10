# RCLasertag-api

## Det skal du bruge
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (følger med Visual Studio)

## Installation
1. Hent koden:
   ```
   git clone https://github.com/PaxonPM/RCLasertag-api.git
   cd RCLasertag-api
   ```
2. Valgfrit: tilføj en nøgle fra [API Ninjas](https://api-ninjas.com), så forsiden kan vise jokes:
   ```
   dotnet user-secrets set "ApiNinjas:ApiKey" "<din nøgle>"
   ```
3. Start API'en:
   ```
   dotnet run --launch-profile http
   ```
   Første gang opretter den selv databasen og 12 testspillere.

Bruger du en anden SQL Server end LocalDB, så sæt forbindelsen før trin 3:
```
dotnet user-secrets set "ConnectionStrings:Database" "<forbindelse>"
```

## Se API'en i Swagger
1. Start API'en som i trin 3 ovenfor.
2. Åbn http://localhost:5187/swagger i browseren.
3. Klik på et endpoint, derefter **Try it out** og **Execute** for at prøve det.

Nogle endpoints har en hængelås og bruger et login:
1. Kør `POST /api/auth/login` med en testspiller, fx `frederik` og adgangskoden `torque123`.
2. Kopiér `token` fra svaret.
3. Klik på **Authorize** øverst på siden, indsæt tokenet, og klik på **Authorize** igen.

Vil du se dokumentationen uden at starte API'en, så åbn https://editor.swagger.io,
og indsæt indholdet af [docs/swagger.yaml](docs/swagger.yaml).
