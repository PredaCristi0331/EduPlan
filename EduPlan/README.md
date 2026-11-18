# EduPlan

EduPlan este o platformă web pentru materiale și planificări didactice.

Aplicația permite:

- înregistrarea și autentificarea utilizatorilor;
- gestionarea rolurilor User, Author și Admin;
- publicarea materialelor didactice;
- upload de fișiere PDF, DOC, DOCX, XLS și XLSX;
- căutarea și filtrarea materialelor;
- coș de cumpărături;
- comenzi și plăți online prin Stripe;
- descărcarea materialelor cumpărate;
- recenzii;
- administrarea utilizatorilor, materialelor și comenzilor.

## Tehnologii

- ASP.NET Core MVC
- .NET 10
- Entity Framework Core
- PostgreSQL
- Npgsql
- ASP.NET Core Identity
- Stripe Checkout
- Bootstrap 5
- xUnit
- SQLite in-memory pentru teste

## Cerințe

Instalează:

- .NET 8 SDK
- PostgreSQL
- pgAdmin 4
- Visual Studio 2022 sau JetBrains Rider
- Stripe CLI, pentru testarea webhook-urilor

## Configurare PostgreSQL

Creează baza de date:

```sql
CREATE DATABASE edu_plan;
```

Configurează `appsettings.json` sau, recomandat, User Secrets:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=edu_plan;Username=postgres;Password=parola_ta"
  }
}
```

Nu publica parola PostgreSQL în repository.

Pentru dezvoltare poți folosi:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=edu_plan;Username=postgres;Password=parola_ta"
dotnet user-secrets set "SeedAdmin:Password" "o-parola-puternica"
```

## Configurare Stripe

În dezvoltare, folosește User Secrets:

```powershell
dotnet user-secrets init
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
dotnet user-secrets set "Stripe:Currency" "RON"
```

Stripe se folosește în modul test. Nu utiliza chei `sk_live_...` în dezvoltare.

## Instalare

Clonează proiectul și rulează:

```powershell
dotnet restore
dotnet build
```

Aplică migrațiile:

```powershell
dotnet ef database update
```

Pornește aplicația:

```powershell
dotnet run
```

## Administrator inițial

Administratorul este creat de `DbInitializer` pe baza configurației:

```json
"SeedAdmin": {
  "Email": "admin@eduplan.ro",
  "Password": "EduPlan2026!",
  "FullName": "Administrator EduPlan"
}
```

Schimbă parola înainte de utilizarea aplicației într-un mediu real.

## Stripe webhook local

Pornește Stripe CLI:

```powershell
stripe login
stripe listen --forward-to https://localhost:PORT/Payment/Webhook
```

Copiază secretul `whsec_...` în User Secrets.

## Testarea aplicației

Rulează toate testele:

```powershell
dotnet test
```

Rulează testele cu afișarea detaliilor:

```powershell
dotnet test --logger "console;verbosity=detailed"
```

## Roluri

### User

- poate vedea materiale;
- poate adăuga materiale în coș;
- poate plasa comenzi;
- poate descărca materialele cumpărate;
- poate lăsa recenzii.

### Author

- are permisiunile unui User;
- poate publica materiale;
- poate modifica propriile materiale.

### Admin

- are acces la dashboard;
- gestionează utilizatori;
- gestionează roluri;
- activează sau dezactivează materiale;
- vizualizează comenzile;
- poate procesa rambursări.

## Structura aplicației

```text
Controllers/
Data/
Models/
Services/
ViewModels/
Views/
wwwroot/
Uploads/
Migrations/
Tests/
```

## Securitate

- parolele sunt gestionate de ASP.NET Core Identity;
- rolurile sunt validate pe server;
- fișierele sunt salvate în afara `wwwroot`;
- fișierele au nume interne generate cu GUID;
- extensiile și dimensiunea fișierelor sunt validate;
- descărcarea verifică existența unei comenzi plătite;
- webhook-ul Stripe verifică semnătura;
- formularele POST folosesc antiforgery tokens;
- prețurile sunt calculate pe server.

## Limitări cunoscute

- fișierele sunt stocate local;
- pentru producție este recomandat un storage dedicat;
- scanarea antivirus trebuie adăugată pentru fișiere încărcate;
- webhook-ul Stripe necesită un endpoint HTTPS accesibil;
- refund-ul depinde de existența unui PaymentIntent valid.

## Licență

Proiect educațional. Adaugă aici licența dorită.