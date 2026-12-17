# Victory Hotel Management System

A desktop hotel management application for **Victory Hotel, Hossana, Central Ethiopia Regional State, Ethiopia**.
It replaces manual record keeping with one secure, centralized system for reservations, check-in and check-out, billing, staff and reporting.

Built with **C# Windows Forms (.NET 9)**, **SQL Server** and **ADO.NET**.

---

## Table of contents

1. [Features](#features)
2. [Technology](#technology)
3. [Architecture](#architecture)
4. [Project structure](#project-structure)
5. [Roles and permissions](#roles-and-permissions)
6. [Business rules](#business-rules)
7. [Security](#security)
8. [Getting started](#getting-started)
9. [Default test accounts](#default-test-accounts)
10. [Backup and restore](#backup-and-restore)
11. [Deployment](#deployment)
12. [Troubleshooting](#troubleshooting)
13. [Roadmap](#roadmap)
14. [Author and license](#author-and-license)

---

## Features

| Module | What it does |
|---|---|
| **Login** | Hashed passwords, role-based access, temporary lock after 5 failed attempts, change password |
| **Dashboard** | Live summary cards (rooms, guests, check-ins, check-outs, revenue), revenue chart, occupancy chart, recent reservations, recent transactions, upcoming check-outs |
| **Rooms** | Add, edit, delete when safe, search, filter by type and status, maintenance mode, calculated *Reserved* status |
| **Guests** | Register, edit, search by name, ID or phone, reservation and payment history |
| **Reservations** | Create with only free rooms listed, edit, cancel, automatic night and price calculation, double-booking prevention |
| **Check-In / Check-Out** | Verifies the guest, records the real arrival and departure time, updates room and reservation status, shows the final bill |
| **Billing and Payments** | Automatic room charges, extra services (laundry, meals...), partial payments, invoices and receipts, outstanding balances |
| **Employees** | Add, edit, activate, deactivate, responsibilities, salary visible to administrators only |
| **User Management** | Create accounts, edit, enable, disable, delete, reset passwords, password generator |
| **Reports** | 13 reports with date filters, print preview, PDF export and CSV (Excel) export |
| **Settings** | Hotel name, address, currency, tax rate, database backup and restore |

## Technology

| Item | Choice |
|---|---|
| Language and framework | C#, Windows Forms, .NET 9 |
| IDE | Visual Studio 2022 |
| Database | Microsoft SQL Server (Express is enough) |
| Data access | ADO.NET with `Microsoft.Data.SqlClient` 5.2.2 |
| Password hashing | PBKDF2-SHA256, 210,000 iterations, random salt per user |
| Charts | Drawn with GDI+ (no chart package needed) |
| Printing and PDF | `PrintDocument`, print preview, Windows "Microsoft Print to PDF" |

The only NuGet package is `Microsoft.Data.SqlClient`.

## Architecture

The code is split into four layers. A layer only talks to the layer below it.

```
Presentation  (UI/)             Forms and user controls. No SQL.
      |
Business logic (BusinessLogic/) Validation, permission checks, calculations.
      |
Data access   (DataAccess/)     Parameterized SQL and stored procedures only.
      |
Database      (SQL Server)      Tables, constraints, indexes, stored procedures, transactions.
```

Important rules are enforced twice: in the service layer (friendly messages) and in the database (constraints and stored procedures).

## Project structure

```
VictoryHotelManagementSystem/
├── Models/            Data classes (Room, Guest, Reservation, Bill, Employee, ...)
├── DataAccess/        Repositories and DbConnectionFactory
├── BusinessLogic/     Services (Auth, Room, Guest, Reservation, Stay, Billing,
│                      Employee, User, Report, Settings, Backup)
├── Security/          PasswordHasher, PasswordPolicy, PermissionMap, SessionManager
├── Helpers/           AppConfig, DocumentPrinter, ReportExporter
├── UI/
│   ├── Controls/      One screen per module (RoomsView, GuestsView, ...)
│   ├── Theme/         Colors
│   ├── LoginForm.cs
│   └── MainForm.cs    Sidebar, top bar, content area
├── Database/          SQL scripts (see Getting started)
├── appsettings.example.json
└── Program.cs
```

## Roles and permissions

| Module | Administrator | Receptionist | Accountant | Manager |
|---|:-:|:-:|:-:|:-:|
| Dashboard | Full | Limited (no finance) | Finance | Full |
| Rooms | Add / edit / delete | View | - | View |
| Guests | Full (delete: admin only) | Add / edit | - | View |
| Reservations | Full | Full | - | View |
| Check-In / Check-Out | Yes | Yes | - | View |
| Billing | Full | Invoice and receipt | Full | View |
| Payments | Full | - | Full | View |
| Employees | Full | - | - | View (no salary) |
| User Management | Full | - | - | - |
| Reports | All 13 | Operational (6) | Financial (6) | All 13 |
| Settings and backup | Yes | - | - | - |

Permissions are checked twice: the sidebar hides modules, and every service re-checks the role.

## Business rules

- A guest can have many reservations; every reservation has one guest and one room.
- A room cannot have overlapping active reservations (back-to-back stays are allowed).
- Every reservation has one stay record and one bill, handled by an employee.
- An employee can have at most one login account.
- A room cannot be checked in by two guests at the same time.
- A guest cannot check out before checking in.
- A room cannot become available while it is still occupied.
- A bill is **Paid** only when fully paid; partial payments are recorded as **Partially Paid**; overpayment is rejected.
- Records with history are never hard-deleted; they are deactivated instead.

## Security

- Passwords are stored only as salted PBKDF2 hashes, compared in constant time.
- Password policy: at least 8 characters with upper case, lower case and a digit.
- All SQL is parameterized; search wildcards are escaped.
- CSV export neutralizes spreadsheet formulas.
- Database errors are shown as safe messages, never raw SQL text.
- The last active administrator cannot be disabled, deleted or demoted.
- The connection string lives in `appsettings.json`, which is **not** committed to Git.

## Getting started

### Prerequisites

- Windows 10 or 11
- [Visual Studio 2022](https://visualstudio.microsoft.com/) with the **.NET desktop development** workload
- [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads) and SQL Server Management Studio (SSMS)

### 1. Create the database

Open SSMS, connect to your server (for example `localhost\SQLEXPRESS`), create an empty database and run the scripts in the `Database/` folder **in this order**:

1. `CREATE DATABASE VictoryHotelDB;`
2. The main script, part 1: tables and indexes
3. The main script, part 2: stored procedures
4. The main script, part 3: sample data
5. `02_Reservation_Update.sql`
6. `03_Billing_Update.sql`
7. `04_Employee_Update.sql`

Check the result:

```sql
SELECT COUNT(*) FROM VictoryHotelDB.sys.tables;   -- expect 11
```

### 2. Configure the connection

Copy `appsettings.example.json` to `appsettings.json` and set your server name:

```json
{
  "ConnectionStrings": {
    "VictoryHotelDB": "Server=localhost\\SQLEXPRESS;Database=VictoryHotelDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

In Visual Studio, set `appsettings.json` to **Copy to Output Directory: Copy if newer**.

### 3. Run

Open the `.sln` file, restore NuGet packages and press **F5**.
On first start the program replaces the placeholder passwords with real hashes.

## Default test accounts

| Username | Role | Password |
|---|---|---|
| `admin` | Administrator | `Admin@123` |
| `reception1` | Receptionist | `Recept@123` |
| `accountant1` | Accountant | `Account@123` |
| `manager1` | Manager | `Manager@123` |

> **These are for testing only. Change every password (User Management, Reset Password) before real use.**

## Backup and restore

An administrator can back up and restore the database in **Settings**.

- SQL Server writes the `.bak` file, so the folder must be accessible to the SQL Server service. The default is SQL Server's own Backup folder.
- Before every restore the program saves a safety copy of the current data automatically.
- After a restore the program returns to the login screen.
- Make a backup every day and copy it to another disk or USB drive.

## Deployment

1. In Visual Studio choose **Release**, then **Publish** to a folder (target runtime `win-x64`).
2. Copy the publish folder to the hotel computer (for example `C:\VictoryHotel`).
3. Make sure `appsettings.json` is in that folder with the correct server name.
4. Create a desktop shortcut to `VictoryHotelManagementSystem.exe`.
5. Set the service **SQL Server (SQLEXPRESS)** to start **Automatic**.

**Several computers:** keep one shared database on a server computer, enable TCP/IP (port 1433) and SQL authentication there, and give each client an `appsettings.json` that points to the server with a restricted SQL login.

**Updating later:** take a backup, publish the new version, replace the program files (but not `appsettings.json`), and run any new SQL update scripts. The data stays in SQL Server, so nothing is lost.

## Troubleshooting

| Problem | Fix |
|---|---|
| `appsettings.json was not found` | Set **Copy to Output Directory** to **Copy if newer** |
| `error: 26 - Error Locating Server/Instance` | Start the service **SQL Server (SQLEXPRESS)** and set it to **Automatic**; wait 1 to 2 minutes after switching the computer on |
| `MSB3021` file locked while building | The program is still running; press Stop or end it in Task Manager |
| Login fails for every user | Check the server name in `appsettings.json` and that the database has the sample users |
| PDF export unavailable | Install or enable the Windows printer **Microsoft Print to PDF**, or use print preview or CSV |
| Restore says the database is in use | Close other programs that use the database and try again |

## Roadmap

- Customer ID or passport number field
- Forced password change at first login
- Refunds and early check-out adjustments
- VAT shown on invoices by default
- Audit log of who changed what
- Multi-branch support and online booking

## Author and license

Developed for Victory Hotel, Hossana, Ethiopia.

Author: Enbakom Enbakom
License: No Licence
