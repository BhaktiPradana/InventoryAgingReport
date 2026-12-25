# Inventory Aging Report Dashboard

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core%209-CC2927?style=flat-square&logo=microsoftsqlserver)

An enterprise **Finished Goods (FG) / PCBA Inventory Aging Analytics Dashboard** built with ASP.NET Core 9 MVC. Provides automated Excel ingestion, aging bucket visualization, headless browser dashboard snapshots, and scheduled executive email notifications.

## Key Features

- **Interactive Aging Analytics:** Real-time customer-level and aging-bucket breakdowns for finished goods inventory.
- **Excel Ingestion & Upload History:** Automated workbook parsing (`ClosedXML`) with full historical audit logs (`HistoryController`).
- **Automated Dashboard Snapshots:** Captures high-resolution dashboard images via headless Chromium (`PuppeteerSharp`) for inline email embedding.
- **Scheduled Notification Engine:** Dispatches daily update confirmations or missing-upload alerts via SMTP with inline visual snapshots.
- **FTP Archival Integration:** Archives uploaded source spreadsheets automatically to FTP storage.
- **Secure Authentication:** Cookie-based authentication with HMAC-SHA512 salted password hashing.

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Backend** | ASP.NET Core 9.0 MVC (C#) |
| **Database & ORM** | Microsoft SQL Server, Entity Framework Core 9 |
| **Reporting & Automation** | ClosedXML, PuppeteerSharp, SMTP, FTP |
| **Logging** | Serilog |
| **Frontend** | Razor Views, Charting, Bootstrap |

## Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server instance

### Configuration
Set your database, FTP, SMTP, and recipient settings using `dotnet user-secrets` or `appsettings.json`:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=InventoryDB;User ID=YOUR_USER;Password=YOUR_PASS;Encrypt=True;TrustServerCertificate=True;"
```

### Run Locally

```bash
dotnet restore
dotnet ef database update
dotnet run
```

## Author

**Bhakti Pradana** — Full-Stack Software Engineer
