# Secure Metadata Review System

Secure Metadata Review System är en .NET-baserad webbapplikation för säker granskning, hantering och export av bibliografisk metadata.

Projektet är byggt som en portfolioapplikation med fokus på säker systemutveckling, spårbarhet, mänsklig granskning, rollbaserad behörighet och kontrollerad hantering av AI- eller regelbaserade metadataförslag.

## Funktioner

- Skapa metadataärenden från rå bibliografisk text
- Extrahera författare, titel, år, utgivningsort och förlag
- Visa säkerhetsnivå för varje metadatafält
- Redigera och granska metadatafält
- Logga alla viktiga ändringar i en auditlogg
- Upptäcka instruktionsliknande och misstänkt text
- Kräva separat säkerhetsgranskning av flaggade poster
- Blockera godkännande innan alla fält är granskade
- Godkänna färdiggranskade poster
- Exportera endast godkänd metadata som JSON
- Hämta och lista befintliga poster
- Söka efter titel och författare
- Mjuk radering av poster
- Logga in och logga ut via ASP.NET Core Identity
- Hämta aktuell användare och roller via API
- Visa eller dölja frontendknappar beroende på användarens roll
- Visa UTC-tider som svensk lokal tid i gränssnittet

## Teknik

- C#
- .NET Web API
- ASP.NET Core Identity
- Entity Framework Core
- SQLite
- HTML
- CSS
- Vanilla JavaScript
- Swagger
- xUnit
- Entity Framework InMemory för tester
- User Secrets för utvecklingshemligheter

## Säkerhetsfunktioner

### Autentisering

Systemet använder ASP.NET Core Identity för inloggning och användarhantering.

En första administratörsanvändare skapas automatiskt från development user secrets. Det gör att lösenordet inte behöver ligga direkt i källkoden.

Exempel på development user secrets:

    Admin:Email
    Admin:Password

### Rollbaserad behörighet

Systemet använder rollbaserad behörighet för att styra vad olika användare får göra.

Följande roller skapas automatiskt när applikationen startar:

- Administrator
- Reviewer
- SecurityReviewer

API:t använder authorization-regler:

- Alla metadata-endpoints kräver inloggad användare
- Granskning och uppdatering av metadatafält kräver Reviewer eller Administrator
- Godkännande av metadata kräver Reviewer eller Administrator
- Export av godkänd metadata kräver Reviewer eller Administrator
- Säkerhetsgranskning kräver SecurityReviewer eller Administrator
- Mjuk radering kräver Administrator

Frontend hämtar aktuell användare och roller från:

    /api/Auth/me

Knappar visas eller döljs beroende på användarens roll. Backend kontrollerar dock fortfarande behörigheten, vilket är den viktiga säkerhetsdelen.

### Inputvalidering

API:t kontrollerar att obligatoriska värden finns innan data sparas eller ändras.

### Mänsklig granskning

Automatiskt extraherad metadata behandlas som ett förslag. Varje fält måste granskas innan hela posten kan godkännas.

### Instruktionsliknande innehåll

Systemet söker efter misstänkta fraser som kan vara relevanta vid prompt injection eller osäker AI-inmatning.

Flaggade poster kan inte godkännas förrän de har säkerhetsgranskats.

### Auditlogg

Systemet loggar bland annat:

- vilken post som ändrades
- vilken användare som gjorde ändringen
- vilken åtgärd som utfördes
- vilket fält som ändrades
- tidigare värde
- nytt värde
- tidpunkt i UTC

Auditloggen använder den inloggade backend-användaren i stället för ett användar-id som klienten själv skickar. Det innebär att frontend inte kan påstå att en ändring gjordes av någon annan användare.

### Kontrollerad export

Endast godkända poster kan exporteras.

### Mjuk radering

Poster markeras som raderade i stället för att tas bort permanent. Ett globalt query filter döljer raderade poster från vanliga databasfrågor.

## Projektstruktur

    SecureMetadataReviewSystem/
    ├── Controllers/
    │   ├── AuthController.cs
    │   └── MetadataRecordsController.cs
    ├── Data/
    │   ├── AppDbContext.cs
    │   └── IdentitySeeder.cs
    ├── Migrations/
    ├── Models/
    ├── Services/
    ├── wwwroot/
    │   ├── css/
    │   ├── js/
    │   └── index.html
    ├── Program.cs
    ├── appsettings.json
    ├── README.md
    └── SecureMetadataReviewSystem.csproj

## Datamodell

Projektet använder flera centrala modeller:

- MetadataRecord
- MetadataField
- AuditLog
- ApplicationUser

MetadataRecord är huvudposten. Den innehåller rå bibliografisk text, status, säkerhetsflaggor och relationer till metadatafält och auditloggar.

MetadataField representerar ett extraherat metadatafält, till exempel titel, författare eller år.

AuditLog sparar historik över viktiga ändringar.

ApplicationUser används av ASP.NET Core Identity för inloggade användare.

## API-flöde

Ett typiskt flöde ser ut så här:

    Frontend
    → HTTP-anrop
    → Controller
    → Service
    → AppDbContext
    → SQLite
    → JSON-svar tillbaka till frontend

Exempel:

1. Användaren klistrar in rå bibliografisk text.
2. Frontend skickar texten till API:t.
3. Controllern tar emot requesten.
4. MetadataExtractionService föreslår metadatafält.
5. SecurityTextInspectionService kontrollerar misstänkt text.
6. AppDbContext sparar posten i SQLite.
7. API:t returnerar JSON.
8. Frontend visar posten för mänsklig granskning.

## Tester

Projektet innehåller automatiska tester med xUnit.

Tester finns bland annat för:

- extraktion av metadatafält
- upptäckt av misstänkt text
- blockerat godkännande om fält inte är granskade
- krav på säkerhetsgranskning vid misstänkt text
- export endast efter godkännande
- auditlogg vid fältuppdatering
- auditlogg med backend-användare i stället för klientens användar-id
- mjuk radering
- authorization-attribut på controller och känsliga endpoints

Tester körs med:

    dotnet test SecureMetadataReviewSystem.slnx

## Köra projektet lokalt

Skapa databasen och kör migrationer:

    dotnet ef database update

Starta applikationen:

    dotnet run

Öppna sedan den lokala adressen som visas i terminalen.

## Development user secrets

För att skapa administratörsanvändaren lokalt används user secrets.

Initiera user secrets:

    dotnet user-secrets init

Sätt administratörens e-postadress:

    dotnet user-secrets set "Admin:Email" "admin@localhost"

Sätt administratörens lösenord:

    dotnet user-secrets set "Admin:Password" "BytDetta!12345"

I Git Bash kan lösenord med utropstecken behöva enkla citattecken:

    dotnet user-secrets set "Admin:Password" 'BytDetta!12345'

## Begränsningar

- Metadataextraktionen är regelbaserad och förenklad.
- Systemet är byggt som ett portfolio- och utbildningsprojekt, inte som ett färdigt produktionssystem.
- Frontendens rollstyrning är endast för användarupplevelse. Den verkliga säkerheten ligger i backendens authorization-regler.
- Den första administratören skapas automatiskt för utvecklingsmiljö.

## Möjlig vidareutveckling

- Mer avancerad metadataextraktion
- Bättre validering av bibliografiska format
- Separat administrationsvy för användare och roller
- Mer detaljerad auditlogg
- Integration med externa katalog- eller bibliotekssystem
- Mer omfattande integrationstester
- Produktionsanpassad hantering av hemligheter och deployment