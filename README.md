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

## Index de linii pentru barem

Numerele de mai jos se referă la versiunea curentă a repository-ului. Dacă
fișierele sunt modificate, liniile pot fi actualizate cu `nl -ba <fișier>`.

### Nota 2

1. **Baza de date 3NF:** `EduPlan/Documentation/database-design.md:3-26`,
   `EduPlan/Data/ApplicationDbContext.cs:7-35, 91-253`,
   `EduPlan/Migrations/20261114093022_MoveOrderTotalToPaymentHistory.cs:13-111`.
2. **Funcționalități principale:** `EduPlan/Controllers/MaterialsController.cs:31-365`,
   `EduPlan/Controllers/CartController.cs:1-143`,
   `EduPlan/Controllers/OrdersController.cs:30-187`,
   `EduPlan/Controllers/DownloadsController.cs:1-125`.
3. **MVC și servicii:** `EduPlan/Program.cs:74-96`,
   `EduPlan/Services/Interfaces/IMaterialService.cs:5-23`,
   `EduPlan/Services/MaterialService.cs:8-145`.
4. **Text, imagini, tabele și linkuri:** `EduPlan/Views/Home/Index.cshtml:1-91`,
   `EduPlan/Views/Shared/_Layout.cshtml:30-146`,
   `EduPlan/Views/Admin/Orders.cshtml:1-125`,
   `EduPlan/wwwroot/images/`.

### Nota 3

1. **Clase OOP:** `EduPlan/Models/Material.cs:6-61`,
   `EduPlan/Models/Order.cs:7-31`,
   `EduPlan/Models/Payment.cs:6-31`.
2. **Interfețe:** `EduPlan/Services/Interfaces/IMaterialService.cs:5-23`,
   `EduPlan/Services/Interfaces/IPaymentService.cs:5-27`,
   `EduPlan/Services/Interfaces/IFileStorageService.cs:5-35`.
3. **Autentificare:** `EduPlan/Program.cs:41-59`,
   `EduPlan/Areas/Identity/Pages/Account/Login.cshtml.cs:10-107`,
   `EduPlan/Areas/Identity/Pages/Account/Register.cshtml.cs:11-166`.
4. **Autorizare:** `EduPlan/Program.cs:61-72`,
   `EduPlan/Controllers/AdminController.cs:12-13`,
   `EduPlan/Controllers/MaterialsController.cs:87-96, 190-217`.

### Nota 4

1. **Moștenire:** `EduPlan/Models/ApplicationUser.cs:7`,
   `EduPlan/Data/ApplicationDbContext.cs:7-8`.
2. **Excepții:** `EduPlan/Services/FileStorageService.cs:35-86, 288-338`,
   `EduPlan/Controllers/MaterialsController.cs:140-181`,
   `EduPlan/Controllers/PaymentController.cs:98-107, 232-247`.
3. **Carusel:** `EduPlan/Views/Home/Index.cshtml:6-85`.
4. **Animații:** `EduPlan/wwwroot/css/site.css:60, 102, 210-230`.

### Nota 5

1. **CSS:** `EduPlan/wwwroot/css/site.css:1-276`,
   `EduPlan/wwwroot/css/materials.css`,
   `EduPlan/wwwroot/css/cart.css`,
   `EduPlan/wwwroot/css/admin.css`;
   fișierele sunt încărcate în `EduPlan/Views/Shared/_Layout.cshtml:26-45`.
2. **Responsive:** `EduPlan/wwwroot/css/site.css:232-276`.

### Nota 6

1. **Teste unitare:** `EduPlan.Tests/Services/MaterialServiceTests.cs:7-144`,
   `EduPlan.Tests/Services/OrderServiceTests.cs:7-202`,
   `EduPlan.Tests/Services/FileStorageServiceTests.cs:45-202`,
   `EduPlan.Tests/ViewModels/CheckoutViewModelTests.cs:5-40`.
2. **Git:** istoricul commiturilor este în repository-ul GitHub; fișierele sunt
   urmărite de Git.
3. **CI/CD:** `.github/workflows/build.yml:1-36`, în special restore la
   liniile `29-30`, build la `32-33` și test la `35-36`.

### Nota 7

1. **Logging:** `EduPlan/Program.cs:14-28`,
   `EduPlan/Controllers/MaterialsController.cs:58, 135-181, 289-325`,
   `EduPlan/Controllers/AdminController.cs:48-82` pentru activități administrative.
2. **Hosting:** nu există o linie de cod care să înlocuiască publicarea;
   URL-ul public și configurația serverului trebuie prezentate separat.

### Nota 8

1. **SEO:** `EduPlan/Views/Shared/_Layout.cshtml:9-22`,
   `EduPlan/wwwroot/robots.txt:1-4`,
   `EduPlan/wwwroot/sitemap.xml:1-15`.
2. **Plăți Stripe:** `EduPlan/Controllers/PaymentController.cs:11-101`
   pentru Checkout și `:192-307` pentru webhook;
   `EduPlan/Services/PaymentService.cs:13-32, 108-230` pentru sesiune.

### Nota 9

1. **CSRF:** `EduPlan/Controllers/MaterialsController.cs:94-96, 214-217,
   341-343`; acțiuni suplimentare sunt în
   `EduPlan/Controllers/AdminController.cs:115-116, 164-165, 292-293`.
2. **XSS:** encoding-ul Razor este folosit în
   `EduPlan/Views/Shared/_Layout.cshtml:50-146`, iar CSP este setat în
   `EduPlan/Program.cs:177-207`.
3. **SQL Injection:** interogările LINQ parametrizate sunt în
   `EduPlan/Services/MaterialService.cs:35-93` și
   `EduPlan/Services/OrderService.cs:20-58`.
4. **Limită de 12 MB:** `EduPlan/Controllers/MaterialsController.cs:13-16,
   96, 217`; validarea efectivă este în
   `EduPlan/Services/FileStorageService.cs:40-58`.
5. **Extensii și semnătură:** `EduPlan/Services/FileStorageService.cs:9-20,
   66-86, 288-338`.

### Nota 10

1. **Rate limiting:** `EduPlan/Program.cs:119-151`.
2. **CAPTCHA:** `EduPlan/Areas/Identity/Pages/Account/Register.cshtml.cs:31-49,
   55-78, 141-165` și formularul din
   `EduPlan/Areas/Identity/Pages/Account/Register.cshtml:55-72`.
3. **Protecție fișiere mascate/steganografie:** verificările de extensie,
   MIME și semnătură sunt în `EduPlan/Services/FileStorageService.cs:66-86,
   223-338`. Pentru protecție completă este recomandată și scanarea antivirus.
4. **Antete de securitate:** `EduPlan/Program.cs:157-207`, inclusiv HSTS la
   `157`, `X-Content-Type-Options` la `177`, `X-Frame-Options` la `180`,
   `Referrer-Policy` la `183` și CSP la `195`.
5. **`.htaccess`:** `EduPlan/Uploads/.htaccess:1-10` și
   `EduPlan/wwwroot/.htaccess:1-5`.

## Testare

```bash
dotnet test --configuration Release
```

Workflow-ul CI rulează automat restore, build și test la push și pull request pe branch-urile `main` și `master`.

## Notă despre hosting și servicii externe

Stripe, PostgreSQL, URL-ul public, Security Headers Inspector și regulile `.htaccess` trebuie configurate în mediul de publicare. Codul repository-ului conține integrarea și demonstrațiile necesare, dar rezultatul final al acestor criterii depinde de configurația serverului.
