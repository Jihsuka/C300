# 🎫 C300 — IT Helpdesk Ticketing System

A full-stack IT support portal built with **ASP.NET Core MVC**, **Razor (CSHTML)**, and **PostgreSQL**. Students and staff can log IT support tickets, track their progress, and receive resolutions, with an admin/helpdesk management layer.

> Migration status: the runtime data path is **PostgreSQL** (`c300`, Npgsql/Dapper). The original SQL Server helpers and schema remain in the tree as legacy/reference code; the current app routes and repositories use PostgreSQL. `DBfinal.txt` is the old SQL Server script and is not used by the current runtime.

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
- [Security Notes](#-security-notes)
- [Known Limitations](#-known-limitations)
- [Authors](#-authors)

---

## ✨ Features

- 🔐 **Cookie-based authentication** with role-based access control (Admin / Helpdesk / User) and BCrypt password hashing for new passwords.
- 🎫 **Full ticket lifecycle** — Submit → Open → Pending → Resolved → Closed, with an enforced transition table.
- 💬 **Comments and attachments** — public/internal comments, file uploads with type/size limits, and per-ticket history.
- 📎 **Ticket history** — status changes, assignments, comments, and resolutions are recorded.
- 🤖 **Least-loaded assignment** — new tickets are assigned to the available helpdesk member with the fewest open tickets, excluding staff on leave.
- ⏱️ **SLA engine** — priority/category policies, business hours/holidays, first-response tracking, breach/escalation, and background in-app notifications; due/overdue states are shown on ticket lists and detail pages.
- 🗂️ **Queues, saved views and routing** — per-user saved ticket filters, bulk reassign/unassign/status with history, reassign/unassign from the ticket page, and category routing rules with least-loaded fallback.
- 🧪 **Intake/triage** — impact/urgency triage with an advisory priority matrix, location/asset/CI fields, free-form custom Key: Value fields, duplicate merge (attachments move, comments/links copied), related links, and category-specific status workflows.
- 📚 **Knowledge base** — article drafts/published states, search/category filtering, ticket linking, and relevance suggestions shown on ticket pages.
- 📬 **Communication channels** — seeded outbound email templates with ticket-aware placeholders, an inbound mailbox simulation that creates tickets and appends threaded replies (Message-ID/In-Reply-To), and ticket attachments for inbound mail.
- 🧾 **Audit & operations** — audit events for ticket/status/comment/email/CSAT actions, a staff audit log with CSV export, and an operations report (status/category/CSAT counts).
- 🏢 **Enterprise / ITIL groundwork** — ticket types, service catalog, assets, problems, change requests, maintenance windows and automation rules, with seeded data, a staff portal page and a key-protected `/api/enterprise` JSON endpoint.
- 📅 **Leave of Absence (LOA)** — helpdesk staff submit leave; admins approve/reject; on-leave staff are excluded from assignment.
- 📢 **Notifications** — admin announcements, ticket updates, leave decisions, and assignment notices; users can mark notifications read.
- 🔑 **Password reset tokens** — hashed, single-use, expiring tokens; the reset flow is wired end to end.
- ❓ **FAQ system** — admins can create/edit/delete FAQs; all users can browse.
- 📊 **Analytics dashboard** — status/category charts and helpdesk workload.
- 📧 **Email integration** — optional SMTP email for welcome/reset notifications. Without SMTP configuration the local dev flow shows a reset link on screen instead of sending mail.

---

## 🛠 Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC (.NET 8) |
| Frontend | Razor (CSHTML), Bootstrap 5, jQuery |
| Charts | Chart.js |
| Tables | DataTables.js |
| Backend | C# |
| Database | PostgreSQL (Npgsql + Dapper) |
| Auth | ASP.NET Cookie Authentication + Claims |
| Tests | xUnit (`C300.Tests`) |
| Email | Optional SMTP via `System.Net.Mail` |

---

## 🏗 System Architecture

The app follows MVC with a repository/data-access layer:

```
Browser (Client)
   │ HTTP
   ▼
ASP.NET Core MVC (C300)
   ├── Controllers (Account, Ticket, Dashboard, Chart, FAQ, Home)
   ├── Models / ViewModels
   ├── Repos (TicketRepository, TicketCommentRepository, TicketAttachmentRepository,
   │         TicketHistoryRepository, LeaveRepository, NotificationRepository,
   │         PasswordResetTokenRepository, UserRepository, FaqRepository)
   └── Db (Npgsql connection + Dapper)
   │
   ▼
PostgreSQL: ituser, ticket, ticketcomment, ticketattachment, tickethistory,
leave, notification, usernotification, passwordresettoken, faq, adhoc
```

**Role-based navigation** — `_SidebarNav.cshtml` renders the links for the authenticated role; the ticket controllers enforce `admin`, `helpdesk`, or user-scoped access.

The legacy SQL Server code (`DBUtl`, old `AccountController`/ticket helpers, `DBfinal.txt`) is retained for reference and does not back the current PostgreSQL routes.

---

## 🗄 Database Schema

Current PostgreSQL tables (full DDL/seed: [`scripts/setup.sql`](scripts/setup.sql)):

| Table | Purpose | Key columns |
|---|---|---|
| `ituser` | Accounts/roles | `userid`, `userpw` (BCrypt hash), `email`, `userrole`, `isavailable`, `mustchangepassword`, `isaccountlocked` |
| `ticket` | Tickets | `pid`, `title`, `description`, `category`, `priority`, `status`, `submittedbyid`, `submittedat`, `assignedto`, `solution`, `resolvedat`, `closedat`, `lastupdatedat` |
| `ticketcomment` | Comments | `ticketid`, `authorid`, `authorname`, `authorrole`, `body`, `postedat`, `isinternal` |
| `ticketattachment` | Attachments metadata | `ticketid`, `filename`, `storedfilename`, `contenttype`, `sizebytes`, `uploadedbyid`, `uploadedat` |
| `tickethistory` | Status/assignment history | `ticketid`, `changedbyid`, `fromstatus`, `tostatus`, `notes`, `solution`, `changedat` |
| `leave` | Leave requests | `submittedbyid`, `leavestartdate`, `leaveenddate`, `reason`, `status`, `reviewedbyid`, `reviewnotes`, `submittedat`, `reviewedat` |
| `notification` | Announcements | `type`, `title`, `body`, `relatedticketid`, `pinpriority`, `startsat`, `expiresat`, `isactive`, `createdbyid` |
| `usernotification` | Per-user notification delivery | `notificationid`, `userid`, `status`, `readat`, `deliveredat` |
| `passwordresettoken` | Reset tokens | `email`, `tokenhash`, `expiresat`, `isused`, `usedbyip` |
| `faq` | FAQ entries | `faqtitle`, `faqdescription`, `faqanswer` |
| `adhoc` | Legacy ad-hoc notices | `title`, `notifdate`, `notifdesc` |

The old SQL Server schema (`DBfinal.txt`, `ITuser/Ticket/FAQ/Leave/Adhoc`) is legacy and is not the current runtime schema.

---

## 👥 User Roles

| Role | Access |
|---|---|
| **Admin** | Full access — manage users, all tickets, charts, FAQs, notifications, leave review |
| **Helpdesk** | View/update assigned tickets, add solutions/comments, manage own leave, view charts/FAQs |
| **User** | Submit tickets, view own ticket status/comments/solutions, browse FAQs, submit leave, view notifications |
| **Guest** | Register an account, request a password reset only |

---

## 🚀 Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- PostgreSQL 14+ (the development DB used here is PostgreSQL)
- psql (for applying the schema/seed)

### 1. Clone / open the repository

```bash
git clone https://github.com/YOUR_USERNAME/C300.git
cd C300
```

### 2. Create the database and apply the schema/seed

```bash
createdb c300
psql -d c300 -f scripts/setup.sql
```

`scripts/setup.sql` creates the PostgreSQL tables and seeds the test accounts. If the database already exists and you only want to reset it, back it up first: the setup script drops/creates objects.

### 3. Configure the connection string

The development connection string is in `appsettings.Development.json` (local PostgreSQL). For any shared/real environment, use user-secrets or environment variables instead of committing credentials:

```bash
dotnet user-secrets init --project C300.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=c300;Username=c300;Password=YOUR_PASSWORD" --project C300.csproj
```

The current local development values use a local placeholder/seed password; replace them before deployment.

### 4. Run the app

```bash
dotnet run --project C300.csproj --urls http://localhost:5275
```

Open `http://localhost:5275`.

### 5. Run the tests

```bash
dotnet test C300.Tests/C300.Tests.csproj
```

The suite covers the ticket state machine, SLA business-hour math/policies/breach-escalation, least-loaded assignment, routing-rule precedence/fallback, triage matrix, category workflows, custom-field parsing/round-tripping, and knowledge relevance ranking.

---

## 🔑 Test Accounts

> These are seeded demo credentials. Change/rotate them before any non-local use.

| User ID | Password | Role |
|---|---|---|
| `22019137` | `password` | User |
| `21019209` | `password` | Admin |
| `21041616` | `tianhao` | Helpdesk |
| `21019206` | `FYP0072` | Helpdesk |

The previous README listed `1029384756` for the admin; that value is no longer the working local seed password.

---

## 📁 Project Structure

```
C300/
├── Controllers/
│   ├── AccountController.cs    ← auth, users, leave, notifications, password reset
│   ├── TicketController.cs     ← tickets, assignment, comments, attachments, status
│   ├── DashboardController.cs  ← dashboard data
│   ├── ChartController.cs      ← chart data
│   ├── FaqController.cs        ← FAQ CRUD
│   └── Homecontroller.cs
├── Models/                     ← ticket/leave/notification/forms/view models
├── Repos/                      ← PostgreSQL repositories (Dapper/Npgsql)
├── Submissions/                ← enums, ticket workflow, assignment service
├── Utils/                      ← Db, TicketSla, PasswordHasher, EmailService, etc.
├── Views/
│   ├── Account/                ← login/register/leave/notifications/reset/users
│   ├── Ticket/                 ← index/create/detail/solution
│   ├── Dashboard/ / Faq/ / Chart/
│   └── Shared/
├── C300.Tests/                 ← xUnit tests (workflow, assignment, SLA)
├── scripts/setup.sql           ← PostgreSQL schema/seed
├── appsettings.json            ← local/default configuration (no production secrets)
├── appsettings.Development.json← local development configuration
└── DBfinal.txt                 ← legacy SQL Server schema (not used by the runtime)
```

---

## 🔒 Security Notes

- Passwords are hashed with BCrypt for new/reset passwords. The legacy SQL Server seed/`DBfinal.txt` uses SHA1 only for the old schema/reference path.
- Password reset tokens are stored as hashes, are single-use, and expire; the reset form requires the token/email.
- Cookie authentication, authorization role checks, and antiforgery tokens are used on the current ticket/leave/notification/reset flows.
- Attachments are validated by type/size and stored under `TicketAttachments/`; they are served through the application, not as predictable public files.
- The local development app is served over HTTP. Use HTTPS, HSTS, secure cookie flags, and a reverse proxy before any public deployment.
- Do not commit real credentials. Use `dotnet user-secrets`/environment variables; the committed `appsettings*.json` contain local/placeholder values.
- The package `System.Data.SqlClient` 4.8.5 still raises a high-severity NuGet advisory because the legacy SQL Server code references it. The PostgreSQL runtime uses Npgsql, but replace/remove the legacy dependency before production and run `dotnet list package --vulnerable`.
- SMTP is optional. Without credentials, the password-reset flow displays a development reset link rather than sending mail. Do not expose that link in production.

See [`SECURITY.md`](SECURITY.md) for the detailed security notes and residual risks.

---

## 🔒 Security / operations

- HTTPS and HSTS are enabled outside Development; cookies are HttpOnly/SameSite=Lax (Secure in production) and security headers (CSP, X-Frame-Options, X-Content-Type-Options, Referrer-Policy, Permissions-Policy) are applied to every response.
- Login is rate limited to 5 attempts/minute per IP; the global policy allows 240 requests/minute per IP. Uploads are capped at 10 MB and restricted to a document/image allow-list, with magic-byte checks for PDF/JPEG/PNG. `FileUploadGuard` is the integration point for an AV/scanning hook (no AV engine is bundled).
- `GET /health` pings PostgreSQL and returns 503 if the database is unavailable.
- Backup/restore: `pg_dump -Fc -d c300 -f c300.dump` then restore with `pg_restore -d c300 c300.dump`; run migrations in numeric order after restoring. CI: `dotnet build` and `dotnet test C300.Tests/C300.Tests.csproj`.

## ⚠️ Known Limitations

| Area | Current State | Recommended Improvement |
|---|---|---|
| Legacy SQL Server paths | Old `DBUtl`/schema/helpers remain and `System.Data.SqlClient` 4.8.5 has a known advisory | Remove/isolate legacy paths; migrate to `Microsoft.Data.SqlClient` or drop the package |
| SMTP | Optional; local dev shows a reset link when no mail is configured | Configure a real SMTP relay/app password and remove the demo link in production |
| TLS/transport | Local HTTP; HTTPS redirection/HSTS not enforced in the dev profile | Enforce HTTPS, HSTS, secure cookies, and a reverse proxy |
| SLA | Policies, business hours/holidays, first response, breach/escalation, and in-app notifications are implemented; email delivery and automatic closure remain manual | Add SMTP delivery and optional auto-closure if required |
| Routing / saved views | Category routing rules and per-user saved views are seeded/available; there is no rule editor or cross-user saved-view sharing | Add a routing-rule editor and shared views if required |
| Triage / duplicates | Custom fields are free-form Key: Value text; asset/CI are free text without a CMDB lookup; duplicate merge closes the source, moves attachments, and copies comments/links | Add CMDB/asset lookups and a merge preview if required |
| Knowledge / email | Knowledge categories are free text (no rich-text/versioning); outbound email depends on SMTP configuration and inbound mail is ingested through the application endpoint/UI | Add rich text/versioning and a real mailbox connector if required |
| Email delivery | SMTP credentials must be supplied in appsettings; the app can build and queue-template/send correctly but will fail with the default empty OutlookID | Add a real SMTP connector/queue if production delivery is required |
| Audit / operations | Audit events cover create/status/comment/email/CSAT actions; retention is unbounded and the CSV has no filters or pagination. The operations report is a current snapshot, not a date-range report | Add retention/TTL, filtered exports, and date-range reporting if required |
| Enterprise / ITIL | Schema, seed data, read-only staff page and API are in place; ticket types are not yet used on tickets, and problem/change/maintenance/automation workflows are not enforced. The API requires `ApiSettings:ApiKey` and returns 401 without it | Add ticket-type validation, workflow transitions, and a full ITIL process layer if required |
| Attachments | Stored locally under `TicketAttachments/`; no virus scanning/object storage | Add malware scanning, object storage, retention, and access controls |
| Test credentials | Seeded demo accounts/passwords | Rotate/seed per environment; remove demo accounts |
| Production hardening | This is a local/helpdesk prototype | Add rate limiting, audit logging, backups, monitoring, and a proper deployment pipeline |

---

## 👨‍💻 Authors

- Marcus Tan, 2024 (Student)
- Marcus Tan, 2024 - 2026 (Graduate)