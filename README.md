[README.md](https://github.com/user-attachments/files/25894286/README.md)
# 🎫 C300 — IT Helpdesk Ticketing System

> A full-stack IT support portal built with **ASP.NET Core MVC**, **Razor (CSHTML)**, and **Microsoft Azure SQL**. Enables students and staff to log IT support tickets, track their progress, and receive resolutions — with a dedicated admin and helpdesk management layer.

---

## 📌 Table of Contents

- [Features](#-features)
- [Tech Stack](#-tech-stack)
- [System Architecture](#-system-architecture)
- [Database Schema](#-database-schema)
- [User Roles](#-user-roles)
- [Getting Started](#-getting-started)
- [Test Accounts](#-test-accounts)
- [Project Structure](#-project-structure)
- [Known Limitations](#-known-limitations)

---

## ✨ Features

- 🔐 **Cookie-based authentication** with role-based access control (Admin / Helpdesk / User)
- 🎫 **Full ticket lifecycle** — Submit → Assign → Pending → Resolved → Close
- 🤖 **Auto-assignment algorithm** — randomly assigns available helpdesk staff on ticket creation, respecting leave schedules
- 📊 **Analytics dashboard** — pie and bar charts for ticket status and category breakdown (Default / Monthly / Quarterly / Yearly)
- ❓ **FAQ system** — admins can create, edit, delete FAQs; all users can browse
- 📅 **Leave of Absence (LOA)** — helpdesk staff submit leave; system excludes on-leave staff from ticket assignments
- 📢 **Ad-Hoc Notifications** — admins broadcast system announcements visible on the home dashboard
- 📧 **Email integration** — registration welcome emails and password reset links via Outlook SMTP
- 🔍 **DataTables** — searchable, sortable, paginated tables across all list views

---

## 🛠 Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC (.NET 7) |
| Frontend | Razor (CSHTML), Bootstrap 5, jQuery |
| Charts | Chart.js |
| Tables | DataTables.js |
| Backend | C# |
| Database | Microsoft SQL Server (Azure SQL) |
| Auth | ASP.NET Cookie Authentication + Claims |
| Email | Outlook SMTP via `System.Net.Mail` |

---

## 🏗 System Architecture

This project follows the **MVC (Model-View-Controller)** pattern:

```
┌────────────────────────────────────────────────────────────┐
│                      Browser (Client)                      │
└──────────────────────────┬─────────────────────────────────┘
                           │ HTTP Request
                           ▼
┌────────────────────────────────────────────────────────────┐
│                   ASP.NET Core MVC App                     │
│                                                            │
│  ┌──────────────┐   ┌─────────────────┐   ┌────────────┐  │
│  │  Controllers │──▶│     Models      │──▶│   Views    │  │
│  │              │   │  (Validation)   │   │  (CSHTML)  │  │
│  │  Account     │   │  TicketModel    │   │  Ticket/   │  │
│  │  Ticket      │   │  UserModel      │   │  Account/  │  │
│  │  Faq         │   │  LeaveModel     │   │  Faq/      │  │
│  │  Chart       │   │  FaqModel       │   │  Chart/    │  │
│  └──────┬───────┘   │  AdHocModel     │   └────────────┘  │
│         │           └─────────────────┘                    │
│  ┌──────▼──────────────────────────┐                       │
│  │             Utils               │                       │
│  │   DBUtl    EmailUtl  ValidUtil  │                       │
│  └──────┬──────────────────────────┘                       │
└─────────┼──────────────────────────────────────────────────┘
          │ SQL Queries
          ▼
┌──────────────────────────┐
│    Microsoft Azure SQL   │
│  ITuser  │  Ticket       │
│  FAQ     │  Leave        │
│  Adhoc   │               │
└──────────────────────────┘
```

**Role-based navigation** — the shared `_Ticket.cshtml` layout dynamically renders one of four nav partials based on the authenticated user's role:

```
_Ticket.cshtml
├── TicketAdminNav.cshtml     (admin)
├── TicketHelpdeskNav.cshtml  (helpdesk)
├── TicketUserNav.cshtml      (user)
└── TicketGuestNav.cshtml     (not logged in)
```

---

## 🗄 Database Schema

```
ITuser
──────────────────────────────────────────────────────
Pid           INT IDENTITY  PRIMARY KEY
UserId        VARCHAR(8)    NOT NULL
UserPw        VARBINARY(50) NOT NULL   ← SHA1 hashed
MobileNo      VARCHAR(8)    NOT NULL
Email         VARCHAR(50)   NOT NULL
UserRole      VARCHAR(10)   NOT NULL   ← 'admin' | 'helpdesk' | 'user'
School        VARCHAR(3)    NOT NULL
LastLogin     DATE
IsAvailable   BIT                      ← helpdesk availability flag

Ticket
──────────────────────────────────────────────────────
Pid           INT IDENTITY  PRIMARY KEY
Title         VARCHAR(50)   NOT NULL
Reason        VARCHAR(200)  NOT NULL
Threat        VARCHAR(10)   NOT NULL   ← 'High' | 'Medium' | 'Low'
Category      VARCHAR(20)   NOT NULL   ← 'Hardware' | 'Software' | 'Service request' | 'Others'
Condition     VARCHAR(8)    NOT NULL   ← 'Submit' | 'Pending' | 'Resolved' | 'Close'
Submission    INT           NOT NULL   ← submitting user's ID
DateTime      DATETIME      NOT NULL
Assigned      VARCHAR(8)    NOT NULL   ← assigned helpdesk's UserId
Solution      VARCHAR(2000) NOT NULL

FAQ
──────────────────────────────────────────────────────
FaqID         INT IDENTITY  PRIMARY KEY
FaqTitle      VARCHAR(50)   NOT NULL
FaqDescription VARCHAR(150) NOT NULL
FaqAnswer     VARCHAR(150)  NOT NULL

Leave
──────────────────────────────────────────────────────
LeaveID       INT IDENTITY  PRIMARY KEY
LeaveStartDate DATETIME
LeaveEndDate   DATETIME
Reason        VARCHAR(50)   NOT NULL
SubmittedBy   VARCHAR(8)    NOT NULL   ← helpdesk UserId

Adhoc
──────────────────────────────────────────────────────
ID            INT IDENTITY  PRIMARY KEY
Title         VARCHAR(200)
NotifDate     DATE
NotifDesc     VARCHAR(1000) NOT NULL
```

---

## 👥 User Roles

| Role | Access |
|---|---|
| **Admin** | Full access — manage users, all tickets, charts, FAQs, notifications, leave records |
| **Helpdesk** | View/update assigned tickets, add solutions, manage own leave, view charts and FAQs |
| **User** | Submit tickets, view own ticket status and solutions, browse FAQs |
| **Guest** | Register an account, request a password reset only |

---

## 🚀 Getting Started

### Prerequisites

- [.NET 7 SDK](https://dotnet.microsoft.com/download/dotnet/7.0)
- Microsoft SQL Server (local) or an Azure SQL database
- Visual Studio 2022 or VS Code with the C# extension

### 1. Clone the repository

```bash
git clone https://github.com/YOUR_USERNAME/C300.git
cd C300
```

### 2. Set up the database

Run the included schema and seed script against your SQL Server instance:

```bash
sqlcmd -S YOUR_SERVER -d YOUR_DATABASE -i DBfinal.txt
```

This creates all 5 tables and seeds sample users and ticket data.

### 3. Configure connection string and email

Edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=YOUR_DB;User Id=YOUR_USER;Password=YOUR_PASSWORD;"
  },
  "EmailSettings": {
    "OutlookID": "your-email@outlook.com",
    "OutlookPW":  "your-app-password"
  }
}
```

> ⚠️ **Never commit `appsettings.json` with real credentials.** Use `appsettings.Development.json` locally, and ensure your `.gitignore` excludes it.

### 4. Run the application

```bash
dotnet run
```

Navigate to `https://localhost:5001` (or the port shown in your terminal).

---

## 🔑 Test Accounts

| User ID | Password | Role |
|---|---|---|
| `22019137` | `password` | User |
| `21019209` | `1029384756` | Admin |
| `21041616` | `tianhao` | Helpdesk |
| `21019206` | `FYP0072` | Helpdesk |

> Remove or change these before deploying anywhere public.

---

## 📁 Project Structure

```
C300/
├── Controllers/
│   ├── AccountController.cs   ← Auth, users, LOA, notifications
│   ├── TicketController.cs    ← Ticket CRUD + helpdesk assignment algorithm
│   ├── FaqController.cs       ← FAQ CRUD
│   ├── ChartController.cs     ← Analytics data collection
│   └── HomeController.cs
├── Models/
│   ├── TicketModel.cs
│   ├── UserModel.cs
│   ├── LeaveModel.cs
│   ├── LoginModel.cs
│   ├── AdminModel.cs
│   ├── FaqModel.cs
│   └── AdHocModel.cs
├── Views/
│   ├── Shared/
│   │   ├── _Ticket.cshtml             ← Main layout with role-based nav
│   │   ├── TicketAdminNav.cshtml
│   │   ├── TicketHelpdeskNav.cshtml
│   │   ├── TicketUserNav.cshtml
│   │   └── TicketGuestNav.cshtml
│   ├── Account/               ← Login, Register, LOA, Reset Password, Users
│   ├── Ticket/                ← Index, Create, Update, Solution
│   ├── Faq/                   ← Faq list, FaqDesc, Create, Edit
│   └── Chart/                 ← Summary (pie/bar charts)
├── Utils/
│   ├── DBUtl.cs               ← Database helper (GetTable, GetList, ExecSQL)
│   ├── EmailUtl.cs            ← Outlook SMTP email helper
│   └── ValidUtil.cs           ← Custom DateGreaterThan validation attribute
├── wwwroot/                   ← Static assets (Bootstrap, jQuery, DataTables)
├── DBfinal.txt                ← Full SQL schema + seed data
├── Program.cs                 ← App setup, auth config, routing
└── appsettings.json           ← Connection string + email config
```

---

## ⚠️ Known Limitations

These are recognised areas for improvement if taken to production:

| Area | Current State | Recommended Improvement |
|---|---|---|
| **Password hashing** | SHA1 (weak by modern standards) | Use ASP.NET Identity with PBKDF2 / bcrypt |
| **Credentials in config** | Connection string and email password stored in `appsettings.json` | Use Azure Key Vault or environment variables |
| **Password reset link** | Hardcoded to `localhost:19011` | Generate a dynamic token-based reset URL |
| **No email on ticket update** | Users are not notified when their ticket is resolved | Trigger `EmailUtl.SendEmail()` on status change to `Resolved` |
| **No file attachments** | Tickets cannot include screenshots or log files | Add `IFormFile` upload handling |
| **HTTPS not enforced** | HTTP allowed in development | Add `app.UseHttpsRedirection()` in `Program.cs` |

---

## 👨‍💻 Authors

-Marcus Tan, 2024 (Student)
-Marcus Tan, 2024 - 2026 (Graduate)
