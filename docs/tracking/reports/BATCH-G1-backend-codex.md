Status: Implemented; ready for Claude review. 56 local checks passed; changes uncommitted on `roy`.

Date: 2026-12-01. Backend only. No commit, push, browser testing, production connection, production deployment, or new repository package dependency.

## Files changed

- `.env.example`
- `DOKPLOY.md`
- `DOKPLOY_PROD_CHECKLIST.md`
- `README.md`
- `deploy.env.example`
- `docker-compose.yml`
- `docs/tracking/STATUS.md`
- `docs/tracking/reports/BATCH-G1-backend-codex.md`
- `src/CleanArchitecture.Shared/Models/Setting/SmtpSettingsInput.cs`
- `src/CleanArchitecture/Application/Common/AppSettings.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IMailService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/ISmtpSettingsService.cs`
- `src/CleanArchitecture/Application/Common/Utilities/SmtpSecretProtector.cs`
- `src/CleanArchitecture/Application/ConfigureServices.cs`
- `src/CleanArchitecture/Application/Services/MailService.cs`
- `src/CleanArchitecture/Application/Services/SmtpSettingsService.cs`
- `src/CleanArchitecture/Domain/Entities/Setting.cs`
- `src/CleanArchitecture/Infrastructure/Data/Configurations/SettingConfiguration.cs`
- `src/CleanArchitecture/Infrastructure/Migrations/20261201154131_AddSmtpSettings.Designer.cs`
- `src/CleanArchitecture/Infrastructure/Migrations/20261201154131_AddSmtpSettings.cs`
- `src/CleanArchitecture/Infrastructure/Migrations/ApplicationDbContextModelSnapshot.cs`
- `src/CleanArchitecture/Web/Controller/SmtpSettingsController.cs`
- `src/CleanArchitecture/Web/Middlewares/LoggingMiddleware.cs`
- `src/CleanArchitecture/Web/Validations/SmtpSettingsValidation.cs`
- `src/CleanArchitecture/Web/Validations/ValidatorInterceptor.cs`
- `src/CleanArchitecture/appsettings.Development.json`
- `src/CleanArchitecture/appsettings.docker.json`

## Migration

Generated with:

```powershell
dotnet ef migrations add AddSmtpSettings --project src/CleanArchitecture --context ApplicationDbContext --output-dir Infrastructure/Migrations
dotnet ef migrations script 20261126200820_AddBulkAttachmentLimits AddSmtpSettings --project src/CleanArchitecture --context ApplicationDbContext --no-build --output $env:TEMP/ardh-g1-migration.sql
```

The explicit context is necessary because this application also registers a health-check DbContext. Migration `20261201154131_AddSmtpSettings` has seven `AddColumn` operations on `settings` only. Required lengths/defaults match the prompt. `Down` only drops those seven columns. The snapshot contains no unrelated model changes.

Generated `Up`:

```csharp
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SmtpDisplayName",
                table: "settings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "Ardh Property Management");

            migrationBuilder.AddColumn<string>(
                name: "SmtpFrom",
                table: "settings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SmtpHost",
                table: "settings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SmtpPasswordEncrypted",
                table: "settings",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SmtpPort",
                table: "settings",
                type: "int",
                nullable: false,
                defaultValue: 465);

            migrationBuilder.AddColumn<bool>(
                name: "SmtpUseSsl",
                table: "settings",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "SmtpUsername",
                table: "settings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");
        }
```

Generated SQL:

```sql
BEGIN TRANSACTION;
GO

ALTER TABLE [settings] ADD [SmtpDisplayName] nvarchar(255) NOT NULL DEFAULT N'Ardh Property Management';
GO

ALTER TABLE [settings] ADD [SmtpFrom] nvarchar(255) NOT NULL DEFAULT N'';
GO

ALTER TABLE [settings] ADD [SmtpHost] nvarchar(255) NOT NULL DEFAULT N'';
GO

ALTER TABLE [settings] ADD [SmtpPasswordEncrypted] nvarchar(1000) NOT NULL DEFAULT N'';
GO

ALTER TABLE [settings] ADD [SmtpPort] int NOT NULL DEFAULT 465;
GO

ALTER TABLE [settings] ADD [SmtpUseSsl] bit NOT NULL DEFAULT CAST(1 AS bit);
GO

ALTER TABLE [settings] ADD [SmtpUsername] nvarchar(255) NOT NULL DEFAULT N'';
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261201154131_AddSmtpSettings', N'8.0.0');
GO

COMMIT;
GO
```

All application-table SQL is `ALTER TABLE [settings] ADD`. EF also emits its standard transaction statements and migration-history INSERT, shown above; there is no application-data INSERT/UPDATE/DELETE or other application-table change. Applied automatically on startup to local `localhost\SQLEXPRESS` / `ArdhDb`. A pre-migration snapshot verified all 13 pre-existing settings columns retained their exact values; all seven new columns have the specified defaults.

## Encryption

- `SmtpSecretProtector`: AES-GCM with a 256-bit SHA-256 key derived from `ardh-smtp-password-v1:` + `AppSettings.Identity.Key`.
- Stored format: `v1:` + Base64(12-byte random nonce + 16-byte tag + ciphertext). A new nonce is generated per encryption. Empty/whitespace-only passwords store an empty string.
- Decryption rejects malformed, tampered, unsupported-version and wrong-key ciphertext without exposing an exception. Empty storage decrypts to an empty string.
- Passwords preserve their exact contents, including Unicode and leading/trailing spaces. SMTP-specific property converters override the existing global trimming converter for both SMTP and admin passwords.
- Validation limits passwords to 719 UTF-8 bytes so nonce/tag/Base64/version overhead fits `nvarchar(1000)`; other field validation follows the prompt.
- Changing `IDENTITY_KEY` makes previously saved passwords unreadable; an admin must enter the SMTP password again. Current deployment instructions now explain this.

## MailService changes

Each send reads `IUnitOfWork.SettingRepository` and decrypts the database password. There is no SMTP environment/appsettings fallback. Missing configuration and unreadable secrets raise the exact requested plain messages. Existing From/DisplayName behavior, HTML wrapper, SSL-on-connect versus STARTTLS selection, connect/authenticate/send/disconnect flow and all callers are preserved.

SMTP exceptions are replaced with fixed, readable messages without the original exception or inner exception, because server-provided text can contain credentials. Authentication, TLS, unreachable host/port, timeout and general failures are mapped separately. Server text is deliberately not interpolated into general failures.

`TestConnectionAsync` connects, authenticates and disconnects only; code review confirms it never constructs/sends a message and never calls `SendAsync`. Its linked cancellation deadline is 15 seconds, with a matching socket timeout. Wrapped transport timeouts are recognized before TLS failure mapping. A silent local TCP server produced the timeout message at 15.00 seconds.

## Endpoints

All five routes have controller-level `[Authorize(Roles = "admin")]`, Swagger summaries and no-store response caching:

| Method | Route | Behavior |
|---|---|---|
| GET | `/api/settings/smtp` | Settings, masked/empty password, `hasPassword`, update time and updater name. |
| PUT | `/api/settings/smtp` | Verifies admin password, encrypts a supplied password; null/absent preserves exact ciphertext; empty clears it. Records updater/time and creates the requested notification. |
| POST | `/api/settings/smtp/reveal` | Verifies admin password, returns exact plaintext, rejects absent/unreadable storage with 400, creates the requested named-user audit notification. |
| POST | `/api/settings/smtp/test` | Tests on-screen values; null password uses saved storage; saves nothing and sends nothing. Returns literal `{ success, message }`. |
| POST | `/api/settings/smtp/test-email` | Saved settings only; recipient resolved from the current user's DB record, with no recipient input. Returns literal `{ success, message }`. |

SMTP success responses use `JsonResult` with explicit web JSON options. This keeps the requested shapes intact: the existing global ObjectResult wrapper otherwise moves `message` into its envelope and obscures the connection result behind an outer success flag. It also avoids global trimming of the revealed password. Existing endpoint response wrapping remains unchanged; SMTP failures/validation use the existing error format.

The body-logging middleware bypasses the entire SMTP route subtree, including reveal, validation and error paths. The validation interceptor additionally redacts SMTP credential attempted values before shared error formatting; existing formatting currently exposes field names only. No credential, decrypted or encrypted, is logged by the new services. The general `SettingViewModel`, `SettingService`, and existing settings controller were not changed.

## Removed config

SMTP configuration/binding removed from every active runtime source:

- `src/CleanArchitecture/Application/Common/AppSettings.cs`: binding property and `MailConfigurations` class.
- `src/CleanArchitecture/appsettings.Development.json`: SMTP section.
- `src/CleanArchitecture/appsettings.docker.json`: SMTP section.
- `docker-compose.yml`: all six SMTP environment mappings.
- `.env.example`: all six `MAIL_*` entries and their comment.
- `deploy.env.example`: all six `MAIL_*` entries and their comment.

`README.md`, `DOKPLOY.md`, and `DOKPLOY_PROD_CHECKLIST.md` were corrected to describe database-managed SMTP. Search of `src` plus active compose, examples and these instructions finds no remaining `MailConfigurations` / `MAIL_*` references. Historical tracking prompts/reports and VPS records were retained. The gitignored local `.env` was not changed; any old SMTP variables in it are now ignored. `ADMIN_PANEL_PASSWORD` required no code changes.

## Checks run and results

- Confirmed `roy` and clean working tree before edits. Final changes remain uncommitted and unstaged.
- Full `dotnet build --no-restore -t:Rebuild`: **0 errors, 28 pre-existing nullable warnings, no new warnings** (5 in Shared, 23 in the API). The original baseline also had these warnings. Builds attempted while the API held its DLL/apphost encountered file locks; stopping the verified local API resolved them. Final full rebuild passed and the API was restarted afterwards.
- `dotnet ef migrations has-pending-model-changes --project src/CleanArchitecture --context ApplicationDbContext --no-build`: no changes since the generated migration. EF emits the existing query-filter relationship diagnostics.
- `git diff --check`: clean.
- Generated SQL inspected as above. Startup migration verified against the existing settings row.
- Swagger JSON read over HTTP (no browser): all five route/method summaries are present.
- Temporary C# harness outside the repository: **56/56 assertions passed** against `http://localhost:5240`, local `ArdhDb`, encryption and services. It used locally signed tokens to avoid changing any user's login password.
- Assertions cover all old values/defaults; AES-GCM roundtrip, nonce uniqueness, corruption/version/key failures; 401 for anonymous and 403 for a non-admin on all five endpoints; masked/empty GET; wrong admin password for PUT/reveal; exact Unicode/space-preserving save and reveal; versioned SQL ciphertext; omitted/null preservation and explicit clearing; unreadable secret handling; update audit fields; update/reveal notifications; invalid input and secret-free validation responses; no SMTP fields on general settings; unreachable port and no save on connection testing; 15-second timeout; sanitized authentication/TLS/IO/general mappings; readable test-email failures; forgot-password OTP persistence despite empty SMTP; and reminder send failure caught/logged without crashing.
- Test-email success/recipient routing was checked with a recording `IMailService` stub: only the logged-in admin's own DB email was supplied. No real email was sent.
- The actual reminder background scan also started and completed without crashing with empty SMTP; the direct reminder helper test verified the caught warning path.
- API log scan: **zero matches across 15 representations** of the test SMTP/admin/wrong-admin passwords and saved ciphertext, including plaintext, trimmed, JSON-escaped and Base64 forms. SMTP request/response bodies are absent. Existing OTP logging (tracked S-01) remains unchanged as required by scope.
- All test-modified local settings were restored, including the original admin-password hash, update metadata and SMTP defaults. Test-created SMTP audit notifications/recipients and forgot-password rows were removed. The schema migration remains applied locally. No original local users or their login hashes were modified. The API is running again at `http://localhost:5240`.

Test harness, snapshots, credentials and raw logs are under the system temporary directory, outside git. They are intentionally excluded from this report and repository. The report contains no secret values or client data.

## Anything left undone

No implementation items remain. Successful connection/login and actual email delivery against a real SMTP server were **not run** because no local SMTP credentials/server were available. TLS/authentication message mappings were checked with synthetic exceptions; successful test-email routing used a stub. Claude review and the G2 frontend remain next. Production was never contacted or changed.

## Claude review (2026-12-01): passed

- Migration: 7 `AddColumn` on `settings` only, defaults as specified; `Down` drops the same 7. Build OK (0 errors). No `MailConfigurations` left in `src`.
- Encryption, masking, admin-password checks, reveal audit notification, and the no-send test path all checked in code. Failure messages are fixed text (no server output, no secrets).
- Extra changes outside the prompt, accepted: `LoggingMiddleware` skips `/api/settings/smtp`; `ValidatorInterceptor` redacts `*Password` attempted values on that route only. Other endpoints are unaffected. SMTP endpoints return their own JSON shape (no global wrapper); the G2 frontend prompt must account for this.
- Minor, accepted: the SMTP `AdminPassword` is not trimmed, unlike other requests. Only an admin password with leading or trailing spaces would behave differently.
- New finding, tracked as **S-02**: `LoggingMiddleware` logs all other request/response bodies, including passwords.
