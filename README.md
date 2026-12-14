# Bankapp

Bankapp är ett administrationssystem byggt med ASP.NET Core Razor Pages och EF Core. Startsidan visar statistik från BankAppData per land. Efter inloggning söker kassören upp kunder och konton och registrerar insättningar, uttag och överföringar. Administratören har en behörighetsskyddad sida för användaradministration.

## Starta lokalt

1. Installera .NET 10 SDK och använd SQL Server med SQL Server Management Studio (SSMS).
2. Återställ uppgiftens `BankAppDatav2.bak` via **Databases → Restore Database → Device**. Skriv ner databasnamnet du väljer, exempelvis `BankAppData`. Om SQL Server-tjänsten saknar åtkomst till Hämtade filer, placera backupen i en katalog som tjänsten kan läsa.
3. Om ägarbytet behövs enligt uppgiften kör du `ALTER AUTHORIZATION ON DATABASE::[BankAppData] TO [sa];` med ett konto som har rätt att ändra databasägaren.
4. Utvecklingsprofilen använder den lokala standardinstansen `.` och databasen `BankAppData` med Windows-inloggning. Om du valde en annan instans eller ett annat databasnamn, ange din anslutningssträng från lösningens rot.

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Bank" "Server=localhost;Database=BankAppData;Integrated Security=True;TrustServerCertificate=True;" --project Bankapp
   ```

   För SQL Server Express kan servern exempelvis heta `localhost\SQLEXPRESS`. Kontot som appen använder ska kunna läsa banktabellerna, uppdatera konton, skapa transaktioner och vid första start skapa Identity-tabeller. Sätt vid behov `ConnectionStrings:Staff` om Identity ska använda en separat databas.

5. Om du kör en debugbyggnad direkt från `Program.cs` utan startprofil använder den `http://localhost:5107`. Öppna annars `Bankapp.sln`, välj `Bankapp` och startprofilen **https**, och tryck F5. Öppna `https://localhost:7216`, eller välj HTTP-profilen för `http://localhost:5107` om utvecklingscertifikatet saknas. Från terminalen kan du köra `dotnet run --project Bankapp --launch-profile https`. Vid första start kör appen Identity-migreringen och lägger in roller och testkonton.

| Roll | E-post | Lokalt testlösenord |
| --- | --- | --- |
| Cashier | robert.johansson@cashier.se | `Abc123#` |
| Admin | robert.johansson@admin.se | `Abc123#` |

## Följ koden från vy till databas

- `Bankapp/Pages` innehåller Razor-vyer och deras PageModels. En PageModel tar emot en förfrågan, validerar formuläret och anropar servicen.
- `Bankapp/Services/BankService.cs` använder AutoMapper för att omvandla databasentiteter till ViewModels.
- `Bankapp.Data/BankRepository.cs` innehåller LINQ-frågor och pengaflöden. `BankContext.cs` mappar de befintliga tabeller som appen använder. `Dispositions` kopplar kunder till konton.
- `Bankapp/Services/StaffSetup.cs` startar Identity-migreringen och seedar personalens konton. Rollkontrollen sker på serversidan.
- `Bankapp/wwwroot/js/account.js` hämtar nästa 20 transaktioner med `fetch`. Servern använder datum och transaktionsnummer för stabil sortering, även om flera transaktioner har samma datum.

Börja gärna i `Pages/Accounts/Details.cshtml.cs` och följ `OnPostAsync` vidare till `MoveMoneyAsync`. Överföringen uppdaterar båda saldona och skriver båda transaktionsraderna i samma databastransaktion.

Layouten bygger på [Bootstraps fria Dashboard-exempel](https://getbootstrap.com/docs/5.3/examples/dashboard/). AutoMapper läser en eventuell licensnyckel från miljövariabeln `AUTOMAPPER_LICENSE_KEY`.

## Prova funktionerna

1. Öppna startsidan utan att logga in. Kontrollera kunder, konton och saldo per land.
2. Logga in som Cashier. Sök på namn och stad, prova nästa och föregående sida och öppna en kund med kundnummer.
3. Öppna ett konto med fler än 20 transaktioner. Kontrollera datumordningen och klicka flera gånger på **Visa fler transaktioner**.
4. Gör en insättning, ett uttag och en överföring på testdata. Kontrollera att saldot och transaktionslistan uppdateras på båda kontona vid överföring. Prova ett för stort uttag, ett negativt belopp och ett ogiltigt mottagarkonto.
5. Öppna `/Admin` som Cashier och `/Customers` som Admin för att kontrollera behörigheterna.

## Publicera och lämna in

1. Skapa ett privat GitHub-repository, lägg till det som `origin` och pusha projektets brancher. Bjud in Robert Johansson via **Settings → Collaborators** med adressen i uppgiften. Lämna in en textfil med GitHub-länken i skolportalen.
2. Exportera den återställda databasen som `.bacpac` från SSMS eller SqlPackage och importera den i Azure SQL Database. Använd en testdatabas som skolan har godkänt för molndrift. [Import av BACPAC](https://learn.microsoft.com/en-us/azure/azure-sql/database/database-import?view=azuresql)
3. Publicera `Bankapp` till Azure App Service med .NET 10. Lägg anslutningen till Azure SQL i App Service-konfigurationen under `ConnectionStrings__Bank`. Ange egna testlösenord i `StaffSeed__AdminPassword` och `StaffSeed__CashierPassword` före första produktionsstart. Om Identity-tabellerna redan finns följer befintliga lösenord med databasen. [ASP.NET Core och Azure SQL i App Service](https://learn.microsoft.com/azure/app-service/tutorial-dotnetcore-sqldb-app)
4. Öppna Azure-adressen och prova startsidan, inloggningen och en transaktion. Skriv sedan in den verifierade länken nedan.

**Azure-länk:** Väntar på publicering.
