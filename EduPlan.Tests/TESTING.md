# Ghid de testare EduPlan

## Teste automate

Comanda principală:

```bash
dotnet test
```

Testele verifică:

- crearea materialelor;
- filtrarea materialelor;
- dezactivarea materialelor;
- crearea comenzilor;
- calcularea totalului;
- blocarea cumpărării duplicate;
- verificarea dreptului de download;
- uploadul de fișiere;
- validarea extensiilor;
- limitarea dimensiunii;
- prevenirea path traversal;
- calcularea totalului checkout-ului.

## Teste Stripe

Pornește aplicația:

```bash
dotnet run
```

În alt terminal:

```bash
stripe listen --forward-to https://localhost:PORT/Payment/Webhook
```

Efectuează plata folosind cardul Stripe de test:

```text
4242 4242 4242 4242
```

Folosește o dată viitoare și orice CVC de trei cifre.

Verifică în baza de date:

```text
Payments.Status = Paid
Orders.Status = Paid
Payments.PaidAt != null
Orders.PaidAt != null
```

## Teste de securitate

Verifică următoarele:

1. Un utilizator neautentificat nu poate accesa comenzile.
2. Un utilizator normal nu poate accesa Admin.
3. Un utilizator nu poate modifica materialul altui autor.
4. Un utilizator nu poate descărca un material necumpărat.
5. Un fișier `.exe` este respins.
6. Un fișier mai mare de 12 MB este respins.
7. O cale `../../appsettings.json` este respinsă.
8. Un webhook fără `Stripe-Signature` este respins.
9. Un webhook cu semnătură invalidă este respins.
10. Prețul modificat în browser nu este folosit pentru comandă.

## Teste de regresie

După fiecare modificare importantă rulează:

```bash
dotnet clean
dotnet restore
dotnet build
dotnet test
```

## Criterii de acceptare

Aplicația este considerată funcțională dacă:

- proiectul se compilează fără erori;
- toate testele automate trec;
- utilizatorul se poate înregistra și autentifica;
- autorul poate publica un material;
- materialul poate fi adăugat în coș;
- comanda poate fi creată;
- Stripe poate confirma plata prin webhook;
- materialul poate fi descărcat după plată;
- administratorul poate gestiona utilizatorii, materialele și comenzile.