# Batch O1 — backend: email reminder settings (R3-08)

Built and self-reviewed by Claude, 2026-12-19 (no Codex from this batch on). Design: [ISSUES.md → R3-08](../ISSUES.md#r3-08--email-reminders-too-frequent-reminder-settings-batch-o).

## What changed

**Settings storage**
- New entity `ReminderSetting` → table `reminder_settings` (audience, reminder_type, enabled, start_days_before, repeat_every_days, updated_by, updated_at; unique index on audience + reminder_type).
- New nullable column `settings.ReminderSendTime` (`time(0)`).
- No seed rows. `ReminderDefaults` (Domain/Constants) holds the defaults, used when nothing is saved:

  | Rule (both audiences) | Enabled | Start days before | Repeat every |
  |---|---|---|---|
  | Maintenance | yes | — (starts when Pending) | 2 days |
  | AMC | yes | 30 | 7 days |
  | Lease | yes | 30 | 7 days |

  Send time 09:00 IST. IST is a fixed +05:30 offset (no daylight saving), so it doesn't depend on the server's timezone data.

**API (role `admin` only)**: `ReminderSettingsController`, `ReminderSettingsService`
- `GET /api/settings/reminders` returns `sendTime`, `admins` and `others` (each with `maintenance` / `amc` / `lease`: `enabled`, `startDaysBefore`, `repeatEveryDays`), plus `timeZone`, `defaults`, `updatedAt` and `updatedBy`. These are the saved values, or the defaults when nothing is saved.
- `PUT /api/settings/reminders` takes the same shape without the read-only fields. It upserts all 6 rows, saves the send time and posts an admin in-app notification "Email Reminder Settings Updated" (same as SMTP).
- Validation: `sendTime` must be HH:mm; `repeatEveryDays` 1–365; `startDaysBefore` 1–365, required for AMC and lease. For maintenance it's ignored and stored as null.
- No reset endpoint: "Reset to defaults" in the UI fills the form from `defaults`, and Save applies it.
- No admin password needed to save, because nothing here is a secret (unlike SMTP).

**Reminder job** (`ReminderBackgroundService`)
- Runs every **hour**, not every 24h from container start, so the send time no longer drifts with restarts.
- Rollover and due-transition steps are unchanged; they now run hourly and are safe to repeat.
- In-app expiry notifications: AMC unchanged (30 days); lease now 30 days (was 7). Both use `ReminderDefaults.InAppExpiryNoticeDays`.
- Per-item emails are replaced by one summary email per module per user:
  - "N maintenance requests are pending action."
  - "N AMC contracts expire within the next X days. The earliest expires on …"
  - "N tenant leases end within the next X days. The earliest ends on …"

  Each email has a button linking to `https://ardh.co.in/maintenance`, `/amc-contracts` or `/tenants`, plus a footer line: "repeats every N days … Admins can change this in Settings → Email Reminders."
- When it sends:
  - Only once the IST time has passed the send time.
  - User has email notifications on and the role decides the audience (role `admin` → Admins; anyone else → Others).
  - The rule is enabled and the user has access to the module (`HasPermissionForType`, unchanged).
  - The count is above 0.
  - The user's last summary for that module is at least `repeatEveryDays` old, by IST date.
- Logged in the existing `email_reminder_logs` as `MaintenanceSummary` / `AmcSummary` / `LeaseSummary` with `entity_id` = empty GUID. Old rows are untouched and not read.
- If SMTP isn't set up (or its password can't be read), the step stops for that tick with one warning, not one per user per module per hour.

**Other**
- `EmailTemplateBuilder.WebsiteUrl` changed from private to public so the email can link to it. `AppSettings.AppUrl` is the container's internal URL and can't be used.
- The two child validators (`ReminderAudienceSettingsValidation`, `ReminderRuleValidation`) are `internal`. They take a label in their constructor, and the assembly scan would otherwise register them and the app would fail to start. `dotnet ef` caught this.
- Postman: S-05 Get / S-06 Update Email Reminder Settings (Settings folder).

## Migration `20261219141509_AddReminderSettings` (needs approval before the release)

`Up` contains only:
- `AddColumn` `ReminderSendTime` on `settings` (`time(0)`, nullable)
- `CreateTable` `reminder_settings`
- `CreateIndex` (unique)

It has no data statements and doesn't drop or change anything existing. The snapshot diff is additions only.

## Checks

- `dotnet build`: 0 errors. All warnings are in files this batch didn't touch.
- Local run (local DB only, not production):
  - The migration applied on startup.
  - The first job tick finished without errors.
  - The email step got to a send (an AMC ending 2027-01-11 is inside 30 days). It then stopped with a single "Email is not set up" warning, because local SMTP is blank.
- Local row counts before/after:
  - Every table is identical, except: `__EFMigrationsHistory` +1, new `reminder_settings` = 0 rows, and `notifications` +1. That notification is the existing AMC in-app alert for that same contract, which is normal job behaviour.
  - `settings.ReminderSendTime` is null, so the defaults apply.
- `GET` and `PUT /api/settings/reminders` without login return 401.

**Not tested here:** GET/PUT with an admin login, because the local admin password isn't recorded. The developer checks this through the O2 screen. Actual email delivery needs SMTP, so check it on the test server, which has SMTP set up.

## Things to know for release

- **First run after deploy:** no summary has been logged yet, so every opted-in user gets the current summaries at the first hourly tick after 09:00 IST. If the deploy is after 09:00, that's within the hour. After that, AMC/lease go weekly and maintenance every 2 days.
- Deploy O1 and O2 together, or O1 first: the new API is additive and the old frontend doesn't call it.
