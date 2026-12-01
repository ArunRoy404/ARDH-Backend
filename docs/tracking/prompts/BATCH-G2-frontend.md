# Codex task — Batch G2, FRONTEND (Settings → Email (SMTP) tab)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. No new packages. Backend is done (Batch G1, backend `roy` @ `14d1394`).

## Goal
A new admin-only Settings tab **Email (SMTP)** where an admin views and edits the SMTP settings field by field, using **icon-only buttons on the left side of each field** (show/hide for secrets, edit, save, cancel). The SMTP password shows as stars. Revealing it asks for the admin password and loads the real value from the API. Two actions: **Test connection** (sends nothing) and **Send test email to myself** (optional). The look must match the existing Settings tabs, and the field component must be reusable.

## Backend API (admin role only; all under `/settings/smtp`)
These endpoints return their JSON **directly**. The axios interceptor (`src/axios/axios.config.js`) already returns `response.data`, so for these endpoints the hook gets the object itself. **Do not** read `.data` again: other settings hooks do `response.data` because those endpoints are wrapped, but these are not. Errors use the normal error format, so `ShowApiErrors` and `handleAPIPromise` work as usual.

| Method | Path | Body | Response |
|---|---|---|---|
| GET | `/settings/smtp` | | `{ host, port, useSsl, username, from, displayName, hasPassword, password: "••••••••" or "", updatedAt, updatedBy }` |
| PUT | `/settings/smtp` | `{ adminPassword, host, port, useSsl, username, from, displayName, password? }` (omit `password` or send `null` to keep the saved one) | `{ message }` |
| POST | `/settings/smtp/reveal` | `{ adminPassword }` | `{ password }` |
| POST | `/settings/smtp/test` | `{ host, port, useSsl, username, from, displayName, password? }` (`password: null` = use the saved one) | `{ success, message }`. Never sends email. |
| POST | `/settings/smtp/test-email` | | `{ success, message }`. Sends one email to the logged-in admin, using the saved settings. |

Validation messages (400) come back readable, e.g. "Invalid Admin password.", "Port must be between 1 and 65535.", "A valid From email address is required."

## Existing code to reuse (verified)
- Tabs: `src/components/Settings/SettingsTab/SettingsTabs.jsx` (`tabItems`, `tabTriggerClass`), `SettingsTabsContainer.jsx`, and `src/pages/dashboard/SettingsPage.jsx` (`VALID_TABS`, `?tab=` handling).
- Form pattern and admin-password confirmation: `src/components/Settings/GeneralSettingsForm.jsx` (react-hook-form + zod, `CommonInput`, `ShowApiErrors`, `Button isLoading`, loading spinner).
- Inputs: `src/components/shared/Form/FormInput/CommonInput.jsx` (input classes: `!bg-input-bg !shadow-none !border-none rounded-md`, `text-dark-gray` labels, left icon slot).
- Hooks pattern: `src/hooks/settings.hook.js` (`useQuery` / `useMutation`, `handleAPIPromise` toasts, `QUERY_KEYS` in `src/api/queryClient.js`).
- Dialogs: `src/components/ui/dialog` (used across the app, e.g. the delete dialogs).
- Current user: `src/store/useProfileData.js` (`user`). Check which field holds the role (e.g. `user.role`) and use it.

## Changes

### 1. Hooks (`src/hooks/settings.hook.js`)
Add query key `settings.smtp: () => ['settings', 'smtp']`. Add:
- `useSmtpSettings` (GET),
- `useUpdateSmtpSettings` (PUT; on success invalidate `settings.smtp`; toasts like `useUpdateSettings`),
- `useRevealSmtpPassword` (POST reveal; **no success toast that contains the password**),
- `useTestSmtpConnection` (POST test),
- `useSendSmtpTestEmail` (POST test-email).

Only `useSmtpSettings` is a query, and it must only run for admins (`enabled`). **The revealed password must never go into the react-query cache, localStorage, sessionStorage, the URL or `console.log`.** Keep it in component state only.

### 2. Reusable field component
Create `src/components/shared/Form/EditableField/EditableField.jsx` (name may vary, keep it generic, not SMTP-specific):
- Props, roughly: `label`, `value`, `type` (`text` | `number` | `password`), `secret` (bool), `onSave(newValue)` (returns a promise), `onReveal()` (optional, for secrets; returns a promise with the real value), `isSaving`, `placeholder`, `hint`, `disabled`.
- **Icon buttons on the LEFT side of the input**, icon-only (lucide icons), each with `aria-label` and a `title` tooltip:
  - view mode: **Edit** (`Pencil`); for secrets also **Show** (`Eye`) / **Hide** (`EyeOff`);
  - edit mode: **Save** (`Check` or `Save`) and **Cancel** (`X`). Enter = save, Escape = cancel.
- View mode shows the value read-only; secrets show the stars (`••••••••`) until revealed. Edit mode turns the same input editable (password inputs start empty with placeholder "Enter new password").
- Use the same input styling as `CommonInput` (background, radius, padding, label style, error text style). It must look right in **dark and light mode**: no hard-coded white or black backgrounds.
- Disable the buttons while saving or revealing, with a small spinner on the active button.

### 3. Admin password dialog (reusable)
Create a small reusable dialog (e.g. `src/components/shared/AdminPasswordDialog/AdminPasswordDialog.jsx`) built on the existing `Dialog` UI: title, short text, one password input ("Admin password"), Cancel / Confirm buttons, API error shown inside via `ShowApiErrors`. It resolves with the typed password. **Clear the typed password when the dialog closes.** Used for **Show** (reveal) and for every **Save**.

### 4. The tab (`src/components/Settings/SmtpSettings.jsx` or similar)
- Add the tab `{ value: "email", label: "Email (SMTP)" }` to `SettingsTabs`, the `TabsContent` to `SettingsTabsContainer`, and `"email"` to `VALID_TABS`. **Show the tab only for admins.** A non-admin opening `?tab=email` falls back to `general`, as the page already does for unknown tabs.
- Fields (each an `EditableField`): **SMTP host**, **Port** (number), **Security** (SSL on/off: a toggle or select using an existing component, labelled e.g. "SSL (port 465)" / "STARTTLS (port 587)", with the same left-side edit/save icons), **Username**, **Password** (secret: Show asks for the admin password, then calls reveal and shows the real value; Hide masks it again and forgets it), **From email**, **Display name**.
- **Save of any field:** ask for the admin password (dialog), then send PUT with **all current saved values plus the one changed field**. Send `password` only when the password field itself is being saved; otherwise omit it so the saved one is kept.
- Show "Last updated by {updatedBy} on {date}" in the same small muted style used elsewhere.
- **Not set up yet** (`host` empty or `hasPassword` false): show a clear notice at the top: "Email is not set up. Password-reset codes and reminder emails won't be sent until these settings are filled in."
- **Test connection** button (existing `Button`, outline/secondary style): sends the saved values with `password: null`, shows the result inline as a success or failure message (theme-aware colours), plus a line "No email is sent."
- **Send test email to myself** button, marked **(optional)**, with helper text "Sends one email to your own address using the saved settings."; shows the result inline the same way.
- Loading state: the same spinner as `GeneralSettingsForm`. API errors: `ShowApiErrors`.

### 5. Do not change
Other tabs, the General form, other hooks, the axios config, routing outside the Settings page. No backend changes.

## Checks
- `npm run build` passes. `npx eslint` on every new or changed file: no new errors (the repo has 22 known react-hooks warnings, so don't add to them where avoidable).
- **No browser or visual testing.** List in the report the screens and states the developer should check: tab visible for admin only, view mode, edit and save with a wrong and a right admin password, show/hide password, test connection result, test email result, not-set-up notice, dark and light mode.
- Grep your changes: no `console.log`, no storage APIs, no password in toasts.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push. Leave all changes uncommitted.** Do not touch `main`.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-G2-frontend-codex.md`: Status · Files changed · Reusable components (props) · Tab and admin gating · Hooks · Password handling (where the revealed value lives, how it's cleared) · Checks run · Screens for the developer to check.
Then reply in chat with just the Status line and the report path.
