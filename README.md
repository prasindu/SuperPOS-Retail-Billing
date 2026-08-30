# SuperPOS – Retail Billing System

A desktop Point-of-Sale (POS) application for retail shops, built with **C# WPF** and **Entity Framework Core**. Supports single-PC use or multiple terminals billing over the same LAN against one central SQL Server database.

## Features

- 🔐 **Login & PIN Authentication** — role-based login with a quick PIN unlock for cashiers
- 🛒 **Sales / Billing** — fast checkout window for daily sales
- ↩️ **Sales Returns** — process returns against past sales
- 📦 **Item Registration** — add and manage products, with barcode generation (via BarcodeLib)
- 📊 **Reports** — sales analytics with charts (LiveCharts.Wpf)
- 🕒 **Shift Management** — start/end shift sessions with shift summaries
- 🧾 **Sales History** — browse and search past transactions
- 👤 **User Management** — manage cashier/admin accounts and roles
- ⚙️ **Settings** — configure shop details (name, address, phone, receipt greeting)
- 💾 **Backup** — built-in database backup manager
- 🌐 **LAN Billing** — multiple POS terminals can connect to one shared SQL Server instance over the network

## Tech Stack

- **Language:** C#
- **UI Framework:** WPF (.NET 8, `net8.0-windows`)
- **ORM:** Entity Framework Core 8 (`Microsoft.EntityFrameworkCore.SqlServer`)
- **Database:** SQL Server (LocalDB by default, or a network SQL Server instance)
- **Charts:** LiveCharts.Wpf
- **Barcode Generation:** BarcodeLib

## Project Structure

```
SuperPOS/
├── Data/
│   └── PosDbContext.cs        # EF Core DbContext + connection config
├── Migrations/                # EF Core migrations
├── Models/                    # Item, Sale, SalesDetail, User, ShiftSession, ShopSetting, CartItem, AppState, BackupManager
├── Views/                     # LoginWindow, PinAuthWindow, SalesWindow, SalesReturnWindow,
│                               # ItemRegistrationWindow, ReportsWindow, SalesHistoryWindow,
│                               # UserManagementWindow, SettingsWindow, EndShiftWindow
├── App.xaml / App.xaml.cs
├── MainWindow.xaml / .xaml.cs
└── SuperPOS.csproj
```

## Getting Started

### Prerequisites

- Windows OS
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2022 (recommended)
- SQL Server (LocalDB, Express, or a full instance)

### Installation

```bash
git clone https://github.com/prasindu/SuperPOS-Retail-Billing.git
cd SuperPOS-Retail-Billing
```

1. Open `SuperPOS.sln` in Visual Studio.
2. Restore NuGet packages.
3. By default the app connects to `(localdb)\mssqllocaldb`. To point it at a different SQL Server instance (e.g. for LAN billing), create a `server_config.txt` file next to the executable containing the server IP/name, e.g.:
   ```
   192.168.1.10
   ```
4. Apply EF Core migrations to create the database:
   ```bash
   dotnet ef database update
   ```
5. Build and run the project (default admin login is seeded on first run).

### LAN / Multi-Terminal Setup

To bill from multiple PCs against one shared database:
1. Install SQL Server on one machine (the "server" PC) and enable network/TCP connections.
2. On each POS terminal, set `server_config.txt` to the server PC's local IP address.
3. Make sure all terminals are on the same network and the SQL Server port is open on the server's firewall.

## Default Login

- **Username:** `admin`
- **Password:** `admin123`
- **PIN:** `1234`

> ⚠️ Change these credentials after first login in production use.

## Screenshots

_Add screenshots here_

## License

_Add license_
