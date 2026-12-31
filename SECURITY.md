# Security Notes — C300

Scope: local/development IT helpdesk prototype. This file records the security-relevant design and the residual risks; it is not a production hardening checklist.

## Authentication and passwords

- Current passwords use BCrypt (`Utils/PasswordHasher.cs`) for new/reset passwords.
- Legacy SQL Server seed/`DBfinal.txt` uses SHA1 (`HASHBYTES('SHA1', ...)`) for the old schema/reference path. Do not use those hashes for new accounts.
- Cookie authentication, role claims, authorization policies, and antiforgery tokens protect the current routes. Ticket/leave/notification/reset actions check both authentication and role/ownership.
- Password reset tokens are stored as hashes, are single-use (`passwordresettoken.isused`), expire (`expiresat`), and record the used IP. The reset form requires the token/email pair.
- The local forgot-password flow can display a reset link when SMTP is not configured. That is a development convenience only; remove/disable it for any public deployment.

## Data and secrets

- Runtime data is PostgreSQL (`c300`) via Npgsql/Dapper.
- `appsettings.json` / `appsettings.Development.json` contain local/placeholder connection strings. Use `dotnet user-secrets` or environment variables for real credentials, and keep real secrets out of git.
- The PostgreSQL application user should have least privilege (the schema/seed uses a local `c300` user). Use backups and restricted access for any real data.
- SMTP credentials, if configured, should use app-specific secrets/environment variables, not source control.

## Transport and browser protections

- The development app is served over HTTP. For anything beyond localhost, enforce HTTPS, HSTS, secure/same-site cookie attributes, and a reverse proxy; configure `UseHttpsRedirection`/HSTS in `Program.cs` for the target environment.
- Cookies, authorization, and CSRF are application-level concerns; validate the production hosting configuration rather than assuming the local defaults are sufficient.

## Dependencies and residual risks

- `System.Data.SqlClient` 4.8.5 is referenced by the legacy SQL Server path and carries a high-severity NuGet advisory (GHSA-98g6-xh36-x2p7). The PostgreSQL runtime uses Npgsql, but the package remains in the build. Remove/isolate the legacy path or migrate to a supported SQL client, then run `dotnet list package --vulnerable`.
- SLA targets are displayed as due/overdue; there is no automatic escalation, time-based closure, or compliance enforcement.
- Attachments are stored locally under `TicketAttachments/`, with type/size validation in the app. There is no malware scanning, object storage, retention policy, or separate storage access control in the prototype.
- The app is not hardened for public internet exposure (rate limiting, audit log retention, WAF, monitoring, and deployment hardening are out of scope for this prototype).
- Seeded test credentials are known; rotate them and remove demo accounts before any non-local use.

## Before production

1. Remove/isolate the legacy SQL Server path and resolve the `System.Data.SqlClient` advisory.
2. Configure HTTPS/HSTS/secure cookies and a reverse proxy; disable the development reset-link display.
3. Configure real SMTP with app-specific credentials, or remove email features if not needed.
4. Replace test credentials/seed data; restrict DB access; enable backups and monitoring.
5. Add malware scanning/retention for attachments and a rate limit/authentication monitoring policy.