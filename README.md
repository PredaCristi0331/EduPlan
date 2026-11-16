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

## Instalare și rulare

Este necesar .NET 10 SDK și PostgreSQL.

```bash
git clone https://github.com/PredaCristi0331/EduPlan.git
cd EduPlan
dotnet restore
dotnet build
dotnet test
dotnet run --project EduPlan/EduPlan.csproj
```

Configurează datele sensibile prin User Secrets:

```bash
cd EduPlan
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=edu_plan;Username=postgres;Password=parola"
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
dotnet user-secrets set "SeedAdmin:Password" "o-parola-puternica"
```

Aplicarea migrațiilor:

```bash
dotnet tool install --global dotnet-ef --version 10.0.13
dotnet ef database update --project EduPlan/EduPlan.csproj --startup-project EduPlan/EduPlan.csproj
```

## Barem de evaluare și demonstrație

Legendă:

- **Implementat** – există în cod și poate fi demonstrat.
- **Parțial / necesită configurare** – mecanismul există, dar punctajul depinde de verificarea în mediul de prezentare.
- **De configurat** – depinde de hosting sau de un serviciu extern.

### NOTA 2 – Funcționalități de bază și arhitectura aplicației

| Criteriu | Cod / locație | Demonstrație în site |
|---|---|---|
| Baza de date în 3NF | `Data/ApplicationDbContext.cs`, `Models/`, `Migrations/`, `Documentation/database-design.md` | Se prezintă tabelele `Materials`, `Orders`, `OrderItems`, `Payments`, `PaymentHistories`, `Reviews` și relațiile lor în PostgreSQL. |
| Minimum 4 scenarii funcționale | `Controllers/`, `Services/`, `Views/` | Se demonstrează: autentificare, publicare material, căutare/vizualizare, coș/comandă, plată și descărcare. |
| Arhitectură MVC/Repository-like | `Controllers/`, `Models/`, `Views/`, `Services/Interfaces/` | Se explică fluxul `View → Controller → Service → DbContext → PostgreSQL`. |
| Text, imagini, tabele și linkuri | `Views/Home/Index.cshtml`, `Views/Admin/`, `wwwroot/images/`, `_Layout.cshtml` | Se deschid Home, navbar-ul, caruselul, tabelele de administrare și paginile de comenzi. |

### NOTA 3 – OOP și controlul accesului

| Criteriu | Cod / locație | Demonstrație în site |
|---|---|---|
| Minimum 3 clase | `Models/Material.cs`, `Order.cs`, `Payment.cs`, `ApplicationUser.cs` | Se prezintă clasele și proprietățile lor. |
| Interfață | `Services/Interfaces/IMaterialService.cs`, `IPaymentService.cs`, `IFileStorageService.cs` | Se arată injectarea interfețelor în controller-e și servicii. |
| Autentificare | `Areas/Identity/Pages/Account/`, `Program.cs` | Se execută Register, Login și Logout. |
| Autorizare | `[Authorize]`, `[Authorize(Roles = "Admin")]`, politicile din `Program.cs` | Utilizatorul normal nu poate deschide zona Admin; Author poate publica, User nu. |

### NOTA 4 – Concepte OOP și elemente interactive

| Criteriu | Cod / locație | Demonstrație în site |
|---|---|---|
| Moștenire | `Models/ApplicationUser.cs` moștenește `IdentityUser`; `Data/ApplicationDbContext.cs` moștenește `IdentityDbContext` | Se prezintă declarațiile claselor. |
| Gestionarea excepțiilor | `MaterialsController.cs`, `FileStorageService.cs`, `PaymentController.cs` | Se încearcă upload cu extensie invalidă sau fișier prea mare și se arată mesajul de eroare. |
| Carusel de imagini | `Views/Home/Index.cshtml`, `wwwroot/images/education-1.jpg` până la `education-3.jpg` | Se schimbă manual și automat slide-urile pe Home. |
| Animație | `wwwroot/css/site.css` – `fadeIn`, `fadeInUp`, tranziții hover | Se arată apariția animată și efectul hover pe carduri. |

### NOTA 5 – Stilizare și design responsive

| Criteriu | Cod / locație | Demonstrație în site |
|---|---|---|
| Minimum 2 CSS și 10 proprietăți | `wwwroot/css/site.css`, `materials.css`, `cart.css`, `admin.css` | Se prezintă fișierele CSS și proprietăți precum `display`, `flex`, `margin`, `padding`, `color`, `background`, `border-radius`, `box-shadow`, `animation`, `transition`. |
| Design responsive | `site.css` – media queries la `768px` și `576px` | În DevTools se selectează desktop, tabletă și telefon și se reîncarcă pagina. |

### NOTA 6 – Testare și automatizarea dezvoltării

| Criteriu | Cod / locație | Demonstrație |
|---|---|---|
| Minimum 5 teste unitare | `EduPlan.Tests/Services/`, `EduPlan.Tests/ViewModels/` | Se rulează `dotnet test`; proiectul conține teste pentru materiale, comenzi, upload, checkout și servicii. |
| Versionare Git | Repository-ul GitHub și istoricul commiturilor | Se prezintă branch-ul, commiturile și repository-ul public. |
| GitHub Actions | `.github/workflows/build.yml` | Se deschide workflow-ul și se arată pașii `restore`, `build`, `test`. |

### NOTA 7 – Monitorizare și publicare

| Criteriu | Cod / locație | Demonstrație |
|---|---|---|
| Logging | `Program.cs`, configurarea Serilog, controller-ele cu `_logger` | Se efectuează o acțiune și se prezintă fișierul `Logs/eduplan-YYYYMMDD.log`. |
| Hosting | Configurația platformei de hosting | Se prezintă URL-ul public și se deschide aplicația dintr-un browser extern. Acest punct necesită publicarea aplicației. |

### NOTA 8 – Optimizare și servicii externe

| Criteriu | Cod / locație | Demonstrație |
|---|---|---|
| SEO | `Views/Shared/_Layout.cshtml`, `wwwroot/robots.txt`, `wwwroot/sitemap.xml` | Se inspectează HTML-ul pentru `description`, `keywords`, `robots` și `canonical`. |
| Plăți online | `Controllers/PaymentController.cs`, `Services/PaymentService.cs`, `Models/PaymentHistory.cs` | Se creează o comandă, se deschide Stripe Checkout, se folosește cardul de test `4242 4242 4242 4242`, apoi se prezintă istoricul plății. |

### NOTA 9 – Securitatea aplicației, nivelul I

| Criteriu | Cod / locație | Demonstrație |
|---|---|---|
| Protecție CSRF | `[ValidateAntiForgeryToken]` pe acțiunile POST | Se inspectează formularul și token-ul antiforgery generat. |
| Protecție XSS | Razor HTML encoding, CSP în `Program.cs` | Se introduce text HTML într-un material și se verifică faptul că nu este executat. |
| Protecție SQL Injection | Interogări EF Core LINQ din `Services/` | Se explică faptul că input-ul este parametrizat și nu se concatenează SQL. |
| Limită fișiere | `FileStorageService.cs`, `FileUpload:MaxFileSizeBytes` | Se încearcă upload peste 12 MB și se observă respingerea. |
| Extensii aprobate | `FileStorageService.cs` – extensii, MIME type și semnătură binară | Se încearcă upload `.exe` sau fișier cu extensie falsă. |

### NOTA 10 – Securitatea aplicației, nivelul II

| Criteriu | Cod / locație | Demonstrație / limită |
|---|---|---|
| Rate limiting | `Program.cs`, `AddRateLimiter()` | Peste 100 de cereri/minut/IP se primește HTTP 429. |
| CAPTCHA | `Areas/Identity/Pages/Account/Register.cshtml.cs` | Formularul de înregistrare cere rezolvarea unei operații matematice. Pentru punctaj strict se poate integra Google reCAPTCHA sau Cloudflare Turnstile. |
| Protecție steganografie | `FileStorageService.cs` verifică extensia, MIME type-ul și semnătura | Mecanismul reduce riscul fișierelor mascate; o scanare antivirus dedicată poate fi adăugată pentru verificare completă. |
| Antete de securitate | `Program.cs` – CSP, HSTS, X-Frame-Options, Referrer-Policy și alte antete | Site-ul public trebuie verificat în Security Headers Inspector; calificativul A depinde de hosting și CSP-ul final. |
| `.htaccess` | `EduPlan/Uploads/.htaccess`, `EduPlan/wwwroot/.htaccess` | Se prezintă fișierele și se verifică blocarea accesului direct pe un hosting Apache. Kestrel/IIS necesită reguli echivalente de server. |

## Istoricul separat al plăților

Aplicația nu mai persistă totalul în `Orders.TotalAmount` și nu mai persistă suma curentă în `Payments.Amount`. Totalul unei comenzi este calculat din prețurile fixe din `OrderItems`, iar fiecare eveniment financiar este memorat în `PaymentHistories`.

Evenimentele urmărite sunt:

- `created`
- `checkout_created`
- `paid`
- `failed`
- `cancelled`
- `refunded`
- `legacy_import`

Migrarea `Migrations/20261114093022_MoveOrderTotalToPaymentHistory.cs` creează tabelul, importă valorile istorice și elimină coloanele vechi.

## Checklist pentru prezentare

1. Deschideți Home și demonstrați caruselul, animația, imaginile și linkurile.
2. Înregistrați un utilizator și demonstrați CAPTCHA, Login și Logout.
3. Demonstrați rolurile User, Author și Admin.
4. Publicați un material, căutați-l și afișați detaliile.
5. Adăugați materialul în coș, creați comanda și efectuați plata Stripe.
6. Arătați `Orders`, `OrderItems`, `Payments` și `PaymentHistories` în PostgreSQL.
7. Demonstrați descărcarea și recenzia.
8. Deschideți dashboard-ul Admin și istoricul plății.
9. Rulați `dotnet test` și prezentați GitHub Actions.
10. Verificați logurile, antetele HTTP, rate limiting-ul și fișierele `.htaccess`.

## Testare

```bash
dotnet test --configuration Release
```

Workflow-ul CI rulează automat restore, build și test la push și pull request pe branch-urile `main` și `master`.

## Notă despre hosting și servicii externe

Stripe, PostgreSQL, URL-ul public, Security Headers Inspector și regulile `.htaccess` trebuie configurate în mediul de publicare. Codul repository-ului conține integrarea și demonstrațiile necesare, dar rezultatul final al acestor criterii depinde de configurația serverului.
