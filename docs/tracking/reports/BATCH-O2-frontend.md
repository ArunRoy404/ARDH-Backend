# Batch O2 — frontend: Settings → Email Reminders (R3-08)

Built and self-reviewed by Claude, 2026-12-19. Backend: [BATCH-O1-backend.md](BATCH-O1-backend.md).

## What changed (frontend repo, branch `roy`)

- **New tab** "Email Reminders" on the Settings page, admin only (hidden for other roles, like "Email (SMTP)"): `SettingsTabs.jsx`, `SettingsTabsContainer.jsx`.
- **`src/components/Settings/ReminderSettings.jsx`** (new):
  - Daily send time (`CommonTimeInput`, label shows the time zone from the API, "IST (UTC+05:30)").
  - Sub-tabs **Admins | Other users** (`CommonTab`, controlled). Each has 3 cards: Pending maintenance, AMC contract expiry, Tenant lease expiry. Each card has "Send this reminder" (checkbox), "Start (days before end date)" (AMC and lease; maintenance shows "When the request becomes Pending") and "Repeat every (days)". Number fields are disabled while the reminder is off.
  - **Save Changes** sends `PUT /api/settings/reminders`.
  - **Reset to defaults** fills the form from `defaults` in the GET response, with the saved values kept as the baseline. Nothing is saved until Save Changes, and an "unsaved changes" note shows.
  - On an invalid Save, it switches to the audience tab that holds the error, because only the active tab is mounted.
  - Shows "Last updated by … on …", or "Using the default settings (not saved yet)". Loading spinner and retry, the same as the SMTP tab.
- **`src/hooks/settings.hook.js`**: `useReminderSettings` (admin only, envelope → `data`) and `useUpdateReminderSettings` (toast, refetch on success). New query key `settings.reminders`.
- **`src/zodSchema/settingsZodSchema.js`**: `reminderSettingsSchema`, with the same limits as the backend (1–365 days, HH:mm). Reuses `wholeNumberInRange`.
- **`src/utils/reminderSettingsHelpers.js`** (new): audience and reminder lists, API ⇄ form value mapping, payload (maintenance `startDaysBefore` is sent as `null`).
- **`CommonInput.jsx`** (shared): the error lookup uses react-hook-form `get(errors, name)`, so nested names like `admins.amc.repeatEveryDays` show their error. Flat names behave exactly as before.

## Checks

- `npm run build`: OK.
- `npm run lint`: 22 problems, unchanged from the baseline. The changed files have no findings.
- No browser testing (project rule).

## Screens for the developer to check (test server)

1. Log in as an admin: Settings shows the "Email Reminders" tab. Log in as a non-admin: the tab isn't there.
2. Before any save: send time 09:00. Both tabs show maintenance every 2 days, AMC and lease start 30 and repeat every 7, all ticked. The footer says "Using the default settings".
3. Change a value on "Other users", then Save. You should get a toast and the "Last updated by" line, and the values should stay after reloading.
4. Untick a reminder: its number fields grey out. Save, reload: it stays unticked.
5. Enter 0 or leave a field empty on the tab you're not viewing, then Save. The form should switch to that tab and show the field error.
6. Reset to defaults: the form returns to the defaults and the unsaved note shows. Save to apply.
7. Dark mode and a phone width: cards stack, tabs wrap.
8. With SMTP set up: after the send time, one summary email per module arrives (count + button to the page).

## Fix after the test-server check (2026-12-19, `9ad18cf`)

The developer found that clicking "Email Reminders" did nothing. Cause: `src/pages/dashboard/SettingsPage.jsx` keeps the active tab in `?tab=` and only accepts the values in `VALID_TABS`, so `reminders` was reset to `general`. My connected-modules search missed this file because I cut the output short. Fix: `reminders` added to `VALID_TABS`. Both admin-only tabs (`email`, `reminders`) now use one `ADMIN_ONLY_TABS` check, including keeping a deep link while the profile loads. A full search found no other tab lists (MyProfilePage has its own, unrelated list). Build OK, lint 22 unchanged.
