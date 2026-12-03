# ARDH Property Management — Backend API

REST API behind the ARDH property management app (buildings, flats, tenants, owners, income, expenses, maintenance, equipment, vendors, AMC contracts, reports). The React frontend lives in the separate `ardh-frontend` repo.

- **Production:** `https://api.ardh.co.in` (Dokploy). Read [DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md) before touching it.
- **Test server:** `https://api.ardh.techreion.com` (dummy data only).
- **Work tracking:** [docs/tracking/STATUS.md](docs/tracking/STATUS.md).

---

## Contents

1. [Tech stack](#tech-stack)
2. [Repository layout](#repository-layout)
3. [Run locally](#run-locally)
4. [Configuration](#configuration)
5. [How the API works](#how-the-api-works)
6. [API overview](#api-overview)
7. [Database and migrations](#database-and-migrations)
8. [Deployment](#deployment)
9. [Further documentation](#further-documentation)
10. [Known issues](#known-issues)

---

## Tech stack

| Area | Technology |
|---|---|
| Runtime | .NET 8 (ASP.NET Core Web API) |
| Database | SQL Server 2022 (Express in production) via EF Core 8 |
| Auth | JWT in an HttpOnly cookie (`token_key`), BCrypt password hashes |
| Validation | FluentValidation |
| Excel | ClosedXML (exports, bulk-upload templates and imports) |
| Email | MailKit, SMTP settings stored in the database |
| API docs | Swagger (Swashbuckle) at `/swagger` |
| Hosting | Docker (API + SQL Server) on Dokploy, behind Traefik |

NuGet versions are pinned centrally in [Directory.Packages.props](Directory.Packages.props).

---

## Repository layout

```
ARDH-Backend/
├── src/
│   ├── CleanArchitecture/              # The API project
│   │   ├── Domain/                     # Entities, constants, authorization types
│   │   ├── Application/                # Services (business logic), repositories, reference lists, utilities
│   │   ├── Infrastructure/             # EF Core DbContext, entity configurations, migrations
│   │   └── Web/                        # Controllers, filters, middlewares, validators, startup extensions
│   └── CleanArchitecture.Shared/       # Request/response models, enums, JSON converters
├── deploy/dokploy/                     # Server scripts: backup, restore, first test admin (see DOKPLOY.md)
├── docs/                               # Feature notes + docs/tracking (status, issues, specs, reviews)
├── postman/                            # Postman collection + a sample bulk-upload workbook
├── vps/                                # Production deployment log
├── tools/                              # nuget.exe
├── docker-compose.yml, Dockerfile      # Container build used by Dokploy
├── run, run.bat                        # Start the API locally (macOS/Linux, Windows)
└── AGENTS.md, CLAUDE.md                # Rules for AI agents working in this repo
```

The API follows a layered "clean architecture" layout inside one project: controllers call services in `Application/Services`, which use repositories and the unit of work in `Application/Repositories` over the EF Core context in `Infrastructure/Data`.

---

## Run locally

**Prerequisites:** .NET 8 SDK and a SQL Server instance (SQL Server Express or a Docker container).

1. Create a `.env` file in the repo root (gitignored). The app loads it at startup before reading configuration:
   ```ini
   ConnectionStrings__DefaultConnection=Server=localhost\SQLEXPRESS;Database=ArdhDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
   Identity__Key=<random string, e.g. openssl rand -base64 32>
   ```
2. Start the API:
   ```bash
   ./run          # macOS / Linux
   run.bat        # Windows
   ```
3. Open Swagger at <http://localhost:5240/swagger>. Health check: <http://localhost:5240/healthz>.

On startup the API applies all pending EF Core migrations, so an empty database gets the full schema automatically.

**First login.** The app never seeds data or creates accounts. A fresh database has no users, so either restore a backup or insert an admin yourself. [deploy/dokploy/test-create-admin.sh](deploy/dokploy/test-create-admin.sh) shows the exact SQL (user row + Settings row with bcrypt hashes); on a Docker stack you can run it directly.

**Frontend against a local API.** In `ardh-frontend/.env` set `VITE_PROXY_TARGET=http://localhost:5240` and run `npm run dev`.

**Password-reset codes.** Until SMTP is configured in Settings, OTP codes can only be read from the API log (see [Known issues](#known-issues)).

---

## Configuration

Configuration comes from `appsettings*.json`, overridden by environment variables (and the local `.env`). Nested keys use `__` in environment variables.

| Setting | Env variable | Purpose |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | SQL Server connection string. **Required.** |
| `Identity:Key` | `Identity__Key` | JWT signing key; also the key the stored SMTP password is encrypted with. **Required.** Changing it logs everyone out and makes the saved SMTP password unreadable until an admin re-enters it. |
| `BaseURL` | `BaseURL` | Public API URL used to build file links (`<BaseURL>/document/<file>`). |
| `cors` | `cors__0`, `cors__1`, … | Browser origins allowed to call the API (the frontend domains). |
| `AppUrl` | `AppUrl` | The API's own address, used by Swagger and the internal health check. |
| `FileStorageSettings` | — | Upload folder names: `image`, `document`, `bulk-upload`. |

Environment-specific files: `appsettings.Development.json` (local `dotnet run`) and `appsettings.docker.json` (containers, `ASPNETCORE_ENVIRONMENT=docker`).

**Docker / Dokploy.** [docker-compose.yml](docker-compose.yml) builds the connection string and the settings above from these variables (template: [.env.example](.env.example)):

| Variable | Purpose |
|---|---|
| `MSSQL_SA_PASSWORD` | SQL Server `sa` password |
| `IDENTITY_KEY` | → `Identity__Key` |
| `BASE_URL` | → `BaseURL` |
| `CORS_ORIGIN_1`, `CORS_ORIGIN_2` | → `cors__0`, `cors__1` |

**SMTP** is not configured through files or environment variables. An admin sets it in the app under **Settings → Email (SMTP)** (`/api/settings/smtp`).

---

## How the API works

### Responses

Successful responses are wrapped by `ResponseWrapperFilter`:

```json
{ "success": true, "message": "Request processed successfully.", "data": { } }
```

Errors return `success: false`, a `message` and an `errors` array (`code`, `message`). Lists are paginated (`items`, `page`, `pageSize`, `totalCount`). File downloads (Excel, PDF) are returned as plain files.

### Authentication

- `POST /api/auth/sign-in` checks the BCrypt hash and sets the JWT in the `token_key` cookie (HttpOnly; `Secure` + `SameSite=None` over HTTPS, `Lax` over HTTP). The body only contains a message.
- Token and cookie last **24 hours**, or **30 days** with `rememberMe`.
- The token is read from the `Authorization: Bearer` header first, then from the cookie, so Swagger and Postman can use a bearer token.
- `DELETE /api/auth/logout` deletes the cookie.
- Password reset: `forgot-password` → `verify-otp` → `reset-password` (6-digit OTP, emailed through the database SMTP settings).

### Roles and permissions

Each user has a role and a comma-separated `permissions` list. The token carries both, and [PermissionAuthorizationFilter](src/CleanArchitecture/Web/Filters/PermissionAuthorizationFilter.cs) enforces them per route.

| Role | Default permissions |
|---|---|
| `admin` | everything |
| `property_manager` | dashboard, vendors, equipment, amc_contracts, maintenance, expenses |
| `accountant` | dashboard, income, reports, expenses |
| `viewer` | none (read-only; cannot POST/PUT/PATCH/DELETE anywhere) |

Admins can grant extra modules to any user. Module permissions: `dashboard`, `buildings`, `owners`, `apartments`, `tenants`, `vendors`, `equipment`, `amc_contracts`, `maintenance`, `income`, `reports`, `expenses`, `occupancy_reports`, `admin`. Startup fills in each user's role defaults.

Rules applied by the filter:

- **Data modules** (buildings … occupancy reports): any signed-in user can read (GET); changes need the module permission.
- **Users, settings, deleted history:** admin only, including reads.
- **Dashboard and activities:** need `dashboard`.
- **Uploads and notifications:** any signed-in user (viewers still cannot write).

### Deleting records

- Deletes are **soft deletes**: the record is hidden and listed in **Deleted History** (`/api/deleted-history`), where an admin can restore it or delete it permanently.
- Every delete needs the **admin (delete) password** stored in Settings: single deletes send it in the `X-Admin-Password` header; bulk deletes (`POST …/bulk-delete`, for income, expenses, maintenance, equipment and AMC contracts) send `{ "ids": [...], "password": "..." }`.
- A record that is already deleted cannot be deleted again.

### Files

- Uploads go through `/api/upload/*` and are stored on disk in `image/`, `document/` and `bulk-upload/` (Docker volumes in production). Records store the full URL, e.g. `https://api.ardh.co.in/document/<guid>.pdf`, and the files are served as static files.
- Images: `.png .jpg .jpeg .webp`. Documents: `.pdf .doc .docx .xls .xlsx .txt .csv`.

### Bulk upload

- Excel bulk upload for apartments, tenants, owners, income, expenses, maintenance and equipment (`/api/bulk-upload`). Templates (`GET /api/bulk-upload/template`) include a sheet of valid values.
- Rows are checked by the same validators as the Add/Edit forms and must use the app's lists ([ReferenceLists.cs](src/CleanArchitecture/Application/Common/ReferenceData/ReferenceLists.cs) plus the enums). Processing runs in a background queue; progress is polled through `/api/bulk-upload/status`.
- An optional zip of attachments can go with the Excel file; its limits are set by an admin in Settings. Details: [docs/bulk-upload-attachments.md](docs/bulk-upload-attachments.md).

### Background jobs

| Job | What it does |
|---|---|
| `BulkUploadBackgroundService` | Processes queued Excel uploads. |
| `ReminderBackgroundService` (every 24 h) | Creates the next cycle of recurring maintenance, moves due items to Pending, sends a daily pending-maintenance email, and warns about AMC contracts expiring within a month and leases ending within a week. Emails go only to users with email notifications on and the matching permission. |

### Health check

`GET /healthz` checks the database. Docker and Traefik use it to decide whether the API is healthy.

---

## API overview

Swagger (`/swagger`) is the full, always-current reference. Summary by route prefix:

| Prefix | Module | Highlights |
|---|---|---|
| `/api/auth` | Sign-in and own account | sign-in, logout, profile, forgot/verify/reset password, resend OTP, update password and profile picture |
| `/api/users` | User management (admin) | CRUD, toggle active |
| `/api/buildings` | Buildings | CRUD, per-building stats |
| `/api/owners` | Owners | CRUD, Excel export |
| `/api/apartments` | Flats | CRUD, charge history, Excel export |
| `/api/tenants` | Tenants | CRUD, move-out (create / view / edit / delete), Excel export |
| `/api/income` | Income | CRUD, status, bulk delete, receipt PDF, Excel export |
| `/api/expenses` | Expenses | CRUD, status, bulk delete, Excel export |
| `/api/maintenance` | Maintenance | CRUD, status, assign vendor, stats, bulk delete, Excel export |
| `/api/equipment` | Equipment | CRUD, status, bulk delete, Excel export |
| `/api/vendors` | Vendors | CRUD |
| `/api/amc-contracts` | AMC contracts | CRUD, stats, bulk delete |
| `/api/reports` | Income/expense reports | income, expenses, stats, export |
| `/api/occupancy-reports` | Occupancy report | list, summary, export (`fromDate`/`toDate` required); see [docs/occupancy-report.md](docs/occupancy-report.md) |
| `/api/dashboard` | Dashboard | stats, occupancy, expense breakdown, recent payments, open maintenance, income/expense charts |
| `/api/activities` | Activity feed | list |
| `/api/notifications` | In-app notifications | list, count, mark read, clear |
| `/api/upload` | Files | image, document, xlsx, id-proof, attachments zip (+ limits), delete |
| `/api/bulk-upload` | Excel bulk upload | upload, status, track, template |
| `/api/deleted-history` | Deleted records (admin) | list, restore, permanent delete |
| `/api/settings` | Company settings (admin) | get, public info, update, change delete password |
| `/api/settings/smtp` | Email settings (admin) | view (masked), save, reveal, test connection, send test email |

A Postman collection is in [postman/](postman/); it may lag behind Swagger.

---

## Database and migrations

- EF Core code-first. Entities are in `Domain/Entities`, mappings in `Infrastructure/Data/Configurations`, migrations in `Infrastructure/Migrations`.
- Migrations run automatically when the API starts.
- Enum columns are stored as their C# names (e.g. `MovedOut`, `PendingPayment`).
- Add a migration (uses the repo-local `dotnet-ef` tool):
  ```bash
  dotnet tool restore
  dotnet ef migrations add <Name> --project src/CleanArchitecture --output-dir Infrastructure/Migrations
  ```
- **Production rule:** migrations must be schema-only and approved before release; no data changes. See [DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md).

Feature notes: [apartment charge history](docs/apartment-charge-history.md), [occupancy report](docs/occupancy-report.md).

---

## Deployment

Production and test both run on **Dokploy** as one Compose service (`db` + `api`) built from [docker-compose.yml](docker-compose.yml). Data lives in named volumes: the database (`mssql-data`) and uploads (`api-uploads`, `api-documents`, `api-bulk-uploads`).

| Document | Use it for |
|---|---|
| [DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md) | **Mandatory** rules and the release procedure for production (backup first, never touch client data or volumes) |
| [DOKPLOY.md](DOKPLOY.md) | Setting up and testing a Dokploy deployment, and the scripts in `deploy/dokploy/` |
| [DOKPLOY_PROD_CHECKLIST.md](DOKPLOY_PROD_CHECKLIST.md) | Checklist used for the production move to Dokploy |
| [vps/production_deployment_log.md](vps/production_deployment_log.md) | Log of every production deployment |

Server scripts ([deploy/dokploy/](deploy/dokploy/)): `backup.sh` (verified DB backup + upload files), `restore-db.sh`, `restore-files.sh`, `test-create-admin.sh` (test servers only).

Git: work happens on the `roy` branch; the developer merges into `main`, which production deploys from.

---

## Further documentation

| Path | Contents |
|---|---|
| [docs/tracking/STATUS.md](docs/tracking/STATUS.md) | Current work, issue status and change log |
| [docs/tracking/ISSUES.md](docs/tracking/ISSUES.md) | Client issues: root cause and agreed fix |
| `docs/tracking/specs`, `prompts`, `reports` | Implementation specs, build prompts and review reports per batch |
| [AGENTS.md](AGENTS.md) | Rules for AI agents working in this repo |

---

## Known issues

- **S-01:** password-reset OTP codes are written to the API log in plain text.
- **S-02:** `LoggingMiddleware` logs request and response bodies for `/api` routes, including passwords (only `/api/settings/smtp` is excluded).
- Swagger is enabled in every environment, production included.

Both security issues are tracked in [STATUS.md](docs/tracking/STATUS.md).
