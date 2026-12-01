# Codex task — Batch G1, BACKEND (SMTP settings in the database, admin-managed)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **One schema-only migration is approved** (adds columns to `settings`, see §2). No new packages.

## Goal
Email (SMTP) settings move from environment variables / appsettings into the `settings` table, editable by admins through new API endpoints. The SMTP password is stored **encrypted**. The API never returns it except through a "reveal" endpoint that requires the admin (delete) password. Admins can test the connection without sending email, and optionally send themselves a test email.

## Background (verified in code)
- `Application/Services/MailService.cs`: `MailService(AppSettings)` reads `appSettings.MailConfigurations` (`From`, `DisplayName`, `Host`, `Port`, `Username`, `Password`, `UseSsl`), uses **MailKit**: `ConnectAsync(host, port, UseSsl ? SslOnConnect : StartTls)`, `AuthenticateAsync`, `SendAsync`, `DisconnectAsync`. Registered `AddTransient<IMailService, MailService>()` (`Application/ConfigureServices.cs:15`).
- Callers: `AuthService` (~line 226, forgot-password OTP), `UserService` (~lines 340, 362, account created/deactivated), `ReminderBackgroundService` (~lines 71, 252, 449; resolves `IMailService` from its own scope). **Every caller already catches send exceptions and only logs a warning.** Keep that behaviour.
- `MailConfigurations` is bound in `Application/Common/AppSettings.cs` (~line 52), set in `appsettings.Development.json` and `appsettings.docker.json` (`"MailConfigurations": {...}`), and fed from env in `docker-compose.yml` lines 44-49 (`MailConfigurations__* : ${MAIL_SMTP_*}`, `${MAIL_FROM}`).
- `Domain/Entities/Setting.cs`: single-row table `settings` (`CompanyName`, …, `AdminPassword` (BCrypt hash), `BulkZip*`, `UpdatedBy`, `UpdatedAt`). Config: `Infrastructure/Data/Configurations/SettingConfiguration.cs`. Columns on this table are PascalCase (see `Infrastructure/Migrations/20261126200820_AddBulkAttachmentLimits.cs`, the latest migration; the model snapshot is `Infrastructure/Migrations/ApplicationDbContextModelSnapshot.cs`).
- `Application/Services/SettingService.cs`: `Update` verifies `request.AdminPassword` with `StringHelper.Verify(..., setting.AdminPassword)` and throws `SettingException.BadRequestException("Invalid Admin password.")`. Then it saves, and calls `_notificationService.CreateNotificationInternal("admin", "Settings Updated", ...)`. `Web/Controller/SettingController.cs` routes `api/settings`; writes use `[Authorize(Roles = "admin")]`.
- The `Identity:Key` (env `IDENTITY_KEY`) is available as `AppSettings.Identity.Key`.
- `ADMIN_PANEL_PASSWORD` is **not used anywhere in code** (removed earlier). Nothing to change for it in code.

## Changes

### 1. Entity
Add to `Setting`: `SmtpHost` (string, default ""), `SmtpPort` (int, default 465), `SmtpUseSsl` (bool, default true), `SmtpUsername` (string, default ""), `SmtpPasswordEncrypted` (string, default ""), `SmtpFrom` (string, default ""), `SmtpDisplayName` (string, default "Ardh Property Management"). Configure lengths in `SettingConfiguration` (host/username/from/display name `nvarchar(255)`, encrypted password `nvarchar(1000)`, all required with the defaults above).

### 2. Migration (approved: schema-only)
`dotnet ef migrations add AddSmtpSettings` into `Infrastructure/Migrations` (same folder and snapshot as the latest migration). It must contain **only `AddColumn` calls** on `settings`, with the defaults from §1 so the existing row gets them. No data updates, no other tables. `Down` drops the columns. Show the generated `Up` in the report.

### 3. Password encryption
New `Application/Common/Utilities/SmtpSecretProtector.cs` (or similar), no new packages:
- AES-GCM (`System.Security.Cryptography.AesGcm`), 256-bit key = SHA-256 of `"ardh-smtp-password-v1:" + AppSettings.Identity.Key`.
- Store as `"v1:" + Base64(nonce ‖ tag ‖ ciphertext)`, random 12-byte nonce per encryption.
- `Encrypt(plain)` / `TryDecrypt(stored, out plain)`. A failure (e.g. the key changed) returns false; it never throws to callers.
- Blank password → store "".

### 4. MailService reads the database
- `MailService` loads the settings row (via `IUnitOfWork.SettingRepository`) on each send, decrypts the password, and sends exactly as today (same From/DisplayName logic, same MailKit flow).
- If host, from, username or password is missing, or the password can't be decrypted, throw `InvalidOperationException("Email is not set up. An admin can set it in Settings → Email (SMTP).")` (the decrypt case: `"The saved SMTP password can't be read. An admin must enter it again in Settings → Email (SMTP)."`). Callers already catch and log.
- Add `Task<SmtpTestResult> TestConnectionAsync(SmtpSettingsInput settings, CancellationToken)` to the mail service: connect + authenticate + disconnect, **never send**, 15-second timeout. Map failures to plain messages, e.g.: cannot reach host/port → `Could not connect to {host}:{port}. Check the host and port.`; TLS/SSL errors → `The secure connection failed. Check the SSL setting for this port (465 = SSL on, 587 = SSL off/STARTTLS).`; `AuthenticationException` → `Login failed. Check the username and password.`; timeout → `The mail server did not respond in time.`; anything else → `Connection test failed: {short message}`. Success → `Connected and logged in successfully. No email was sent.`
- Remove `MailConfigurations` from `AppSettings`, both `appsettings*.json`, and `docker-compose.yml` (lines 44-49), plus the `MAIL_*` lines in `.env.example` and `deploy.env.example` (if present). **SMTP no longer comes from environment variables at all.** Search the solution for any other `MailConfigurations` use and remove/replace it.

### 5. API (all `[Authorize(Roles = "admin")]`, under `api/settings/smtp`)
| Method | Route | Body | Returns |
|---|---|---|---|
| GET | `api/settings/smtp` | | `{ host, port, useSsl, username, from, displayName, hasPassword, password: "••••••••" or "", updatedAt, updatedBy }`. Never the real password. |
| PUT | `api/settings/smtp` | `{ adminPassword, host, port, useSsl, username, from, displayName, password? }` | 200 `{ message }`. `adminPassword` required and verified like `SettingService.Update` ("Invalid Admin password."). `password`: **null/absent = keep the saved one**; a value = encrypt and replace; `""` = clear. |
| POST | `api/settings/smtp/reveal` | `{ adminPassword }` | 200 `{ password }` (decrypted). Wrong admin password → 400 "Invalid Admin password."; nothing saved or the password unreadable → 400 with a plain message. |
| POST | `api/settings/smtp/test` | `{ host, port, useSsl, username, from, displayName, password? }` (the values currently on screen; `password` null = use the saved one) | 200 `{ success, message }`. Nothing is saved. Never sends email. |
| POST | `api/settings/smtp/test-email` | | Sends a short test email **to the logged-in admin's own email** using the **saved** settings. 200 `{ success, message }` (e.g. `Test email sent to {email}.` / the plain failure message). |

- Validation (FluentValidation, readable messages): host required (max 255); port 1-65535; username required (max 255); from = valid email (max 255); display name max 255; `adminPassword` required on PUT/reveal.
- PUT saves `UpdatedBy`/`UpdatedAt` like `Update`, then `CreateNotificationInternal("admin", "Email Settings Updated", "Email (SMTP) settings were updated.")`. Reveal → `CreateNotificationInternal("admin", "SMTP Password Viewed", "The saved SMTP password was viewed by {current user name}.")`.
- **Never log the SMTP password or the admin password**, in any form. Exceptions logged from the mail service must not include them.
- Do not change the existing `GET/PUT api/settings` or `PUT api/settings/password` responses or behaviour (the general `SettingViewModel` must **not** gain SMTP fields).
- Swagger summaries for the new endpoints.

### 6. Do not change
Other modules, auth, the email templates, the callers' error handling, the existing settings endpoints, read/list/report code, other tables. No frontend changes.

## Checks
- `dotnet build`: 0 errors, no new warnings. `dotnet ef migrations script` for the new migration: only `ALTER TABLE [settings] ADD ...` statements (put it in the report).
- Local only (`http://localhost:5240`, local `ArdhDb`), **never production**. Stop the running local API before building if it locks the DLL, and restart it afterwards.
  1. Migration applies on startup; the existing settings row keeps all its old values; new columns have the defaults.
  2. GET returns no real password; `hasPassword` correct.
  3. PUT with a wrong admin password → 400; with the right one → saved; the DB column holds `v1:...` (not the plain text); PUT with `password` absent keeps the old one.
  4. Reveal: wrong admin password → 400; right → the exact password.
  5. Test connection against an unreachable host/port → readable failure; against a real SMTP server only if one is available locally (otherwise state that it was not run). Confirm in code that the test path never calls `SendAsync`.
  6. With SMTP empty: forgot-password still works (OTP generated, warning logged, no crash); the reminder service doesn't crash.
  7. Non-admin user → 403 on all new endpoints.
  8. Grep the logs from the checks: neither password appears.
- Restore any local settings values you changed, or report them.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push. Leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production.

## Report
Write `docs/tracking/reports/BATCH-G1-backend-codex.md`: Status · Files changed · Migration (`Up` + SQL script) · Encryption · MailService changes · Endpoints · Removed config (list every file) · Checks run and results · Anything left undone.
Then reply in chat with just the Status line and the report path.
