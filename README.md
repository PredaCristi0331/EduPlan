# EduPlan

EduPlan este o aplicație web ASP.NET Core MVC pentru publicarea, cumpărarea și descărcarea materialelor didactice. Utilizatorii se pot înregistra, autentifica, căuta materiale, le pot adăuga în coș și pot plăti prin Stripe. Autorii pot publica materiale, iar administratorii gestionează utilizatori, materiale și comenzi.

## Tehnologii și arhitectură

- ASP.NET Core MVC și Razor Pages
- .NET 10
- Entity Framework Core și PostgreSQL
- ASP.NET Core Identity cu roluri `User`, `Author`, `Admin`
- Stripe Checkout și webhook-uri
- Bootstrap 5, CSS responsive și JavaScript
- Serilog pentru jurnalizare
- xUnit, FluentAssertions și SQLite pentru teste
- GitHub Actions pentru build și teste

Structura principală:

```text
EduPlan/
├── Controllers/       # Controller-e MVC
├── Models/            # Entități și enum-uri
├── ViewModels/        # Modele pentru formulare și pagini
├── Services/          # Logica aplicației
├── Services/Interfaces # Contracte pentru Dependency Injection
├── Data/              # DbContext și inițializarea datelor
├── Migrations/        # Migrații PostgreSQL
├── Views/             # Interfața Razor
├── Areas/Identity/    # Login, Register și Logout
├── wwwroot/           # CSS, JavaScript și imagini
└── .github/workflows/ # CI/CD
```

## Funcționalități

1. Înregistrare, autentificare și deconectare.
2. Gestionarea rolurilor și autorizarea accesului.
3. Căutarea și filtrarea materialelor.
4. Publicarea, editarea și dezactivarea materialelor.
5. Upload securizat de documente PDF, DOC, DOCX, XLS și XLSX.
6. Coș de cumpărături și creare de comenzi.
7. Plată online prin Stripe Checkout.
8. Istoric separat al plăților în `PaymentHistories`.
9. Descărcarea materialelor cumpărate.
10. Recenzii pentru materiale.
11. Panou de administrare pentru utilizatori, materiale și comenzi.
12. Carusel de imagini, animații și interfață responsive.

## Publicare pe GitHub Pages

Repository-ul include o pagină statică de prezentare în `docs/`, publicată
automat prin `.github/workflows/deploy-pages.yml` la fiecare push pe branch-ul
`master`. Workflow-ul copiază imaginile existente, încarcă artifact-ul Pages
și îl publică.

Pentru prima publicare, activează GitHub Pages din **Settings → Pages**, apoi
selectează **GitHub Actions** ca sursă de build/deployment. După primul run
reușit, pagina va fi disponibilă la:

`https://predacristi0331.github.io/EduPlan/`

GitHub Pages găzduiește doar această prezentare statică. Backend-ul ASP.NET
Core, PostgreSQL, autentificarea și plățile Stripe necesită hosting separat și
nu vor funcționa pe această adresă.

## Instalare și rulare

Este necesar .NET 10 SDK și PostgreSQL.

### Pornire rapidă PostgreSQL cu Docker

Dacă PostgreSQL nu este instalat sau serviciul nu rulează, pornește baza de
date din rădăcina repository-ului:

```bash
docker compose up -d postgres
```

Configurația din `docker-compose.yml` folosește baza `edu_plan`, utilizatorul
`postgres`, parola `CHANGE_ME` și portul `5432`, conform configurației locale.

Verifică serviciul:

```bash
docker compose ps
```

Oprire:

```bash
docker compose down
```

```bash
git clone https://github.com/PredaCristi0331/EduPlan.git
cd EduPlan
dotnet restore
docker compose up -d postgres
dotnet build
dotnet test
dotnet run --project EduPlan/EduPlan.csproj
```

Aplicația folosește, conform `EduPlan/Properties/launchSettings.json`,
`http://localhost:5090` și `https://localhost:7135`. Utilizează URL-ul afișat
în terminal după mesajul `Now listening on:`.

La pornire, conexiunea și migrațiile PostgreSQL sunt reîncercate automat pentru
ca aplicația să poată porni și atunci când containerul este încă în curs de
inițializare. Numărul de încercări și întârzierea se pot modifica prin
`DatabaseStartup:MaxAttempts` și `DatabaseStartup:RetryDelaySeconds`.

Configurează datele sensibile prin User Secrets:

```bash
cd EduPlan
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=edu_plan;Username=postgres;Password=parola"
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
dotnet user-secrets set "SeedAdmin:Password" "o-parola-puternica"
```

Pentru a reseta parola unui cont administrator existent, păstrează baza de date
și pornește aplicația o singură dată cu opțiunea temporară:

```bash
cd EduPlan
dotnet user-secrets set "SeedAdmin:Password" "ParolaNouaPuternica2026!"
dotnet user-secrets set "SeedAdmin:ResetPassword" "true"
dotnet run --project EduPlan.csproj
dotnet user-secrets set "SeedAdmin:ResetPassword" "false"
```

Aplicarea migrațiilor:

```bash
dotnet tool install --global dotnet-ef --version 10.0.13
dotnet ef database update --project EduPlan/EduPlan.csproj --startup-project EduPlan/EduPlan.csproj
```

### Reduceri și discounturi

Administratorul poate accesa `Admin/Discounts` pentru a crea reduceri cu:

- procentul reducerii;
- data și ora de început;
- data și ora de sfârșit;
- aplicare pentru toți utilizatorii sau doar pentru studenții care urmează
  carieră didactică împreună cu masterul.

La înregistrare, utilizatorul poate declara eligibilitatea. La checkout,
aplicația verifică automat perioada activă și aplică cel mai mare discount
eligibil. În `OrderItems` se păstrează atât `OriginalPrice`, cât și `Price`,
iar `Orders.DiscountAmount` și istoricul plății reflectă suma redusă.


## Testare

```bash
dotnet test --configuration Release
```

Workflow-ul CI rulează automat restore, build și test la push și pull request pe branch-urile `main` și `master`.

## Notă despre hosting și servicii externe

Stripe, PostgreSQL, URL-ul public, Security Headers Inspector și regulile `.htaccess` trebuie configurate în mediul de publicare. Codul repository-ului conține integrarea și demonstrațiile necesare, dar rezultatul final al acestor criterii depinde de configurația serverului.
