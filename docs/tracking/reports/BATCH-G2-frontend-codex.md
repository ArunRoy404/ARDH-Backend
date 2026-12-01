# Batch G2 frontend report

Status: IMPLEMENTED — build and changed-file lint pass; manual review pending; initial-setup API limitation documented below.

## Files changed

All frontend changes are uncommitted on `roy`. The frontend working tree was clean before starting. No staging, commits, pushes, package changes, production actions, or browser/visual/screenshot testing were performed.

| File (relative to frontend repo) | Change |
| --- | --- |
| `src/api/queryClient.js` | Add `QUERY_KEYS.settings.smtp()` → `['settings', 'smtp']`. |
| `src/hooks/settings.hook.js` | Add the five SMTP hooks; leave existing hook implementations unchanged. |
| `src/hooks/useAdminPasswordDialog.js` | Reusable promise-based admin confirmation lifecycle. |
| `src/utils/smtpSettingsHelpers.js` | Build an allowlisted payload containing only saved, editable, non-secret SMTP values. |
| `src/components/shared/Form/EditableField/EditableField.jsx` | Reusable editable field with left-side icon actions and secret handling. |
| `src/components/shared/AdminPasswordDialog/AdminPasswordDialog.jsx` | Reusable confirmation dialog with inline API errors. |
| `src/components/Settings/SmtpSettings.jsx` | SMTP fields, notices, update metadata, and both test actions. |
| `src/components/Settings/SettingsTab/SettingsTabs.jsx` | Admin-only Email (SMTP) tab trigger. |
| `src/components/Settings/SettingsTab/SettingsTabsContainer.jsx` | Admin-only SMTP panel. |
| `src/pages/dashboard/SettingsPage.jsx` | Recognize `email`; enforce role-aware fallback and preserve admin deep links while the profile store initializes. |

The only backend-repo write is this requested report. No backend code changed.

## Reusable components (props)

- `EditableField`: `label`, `value`, `type` (default `text`), `secret` (defaults to true for password inputs), `onSave(newValue)`, `onReveal()`, `isSaving`, `placeholder`, `hint`, `disabled`, and optional `options` for an existing `CommonSelect`. View mode is read-only; edit mode uses Save/Cancel icons, Enter saves, and Escape cancels. An open select handles its own selection keys; when closed, Enter saves and Escape cancels. Icon actions have accessible labels and title tooltips, and active save/reveal actions show a spinner. Returning `false` from `onSave` preserves the draft after confirmation cancellation; a null/undefined reveal result leaves the secret masked. Existing theme tokens and input classes supply light/dark styling.
- `AdminPasswordDialog`: `title`, `description`, async `onConfirm(adminPassword)`, `onCancel`. Uses the shared Dialog, CommonInput, Button, and ShowApiErrors components. A failed request keeps the dialog open, displays its error, clears the typed password, and allows retry. Pending requests disable dismissal and duplicate submission. Cancel/dismiss resets the form; successful confirmation resets it and unmounts the dialog.
- `useAdminPasswordDialog`: provides `request`, `confirm(options, action)`, and `cancel`. The action receives the typed password; successful confirmation resolves with `{ value: actionResult }`, cancellation/unmount resolves with `null`. The dialog stays mounted until the action succeeds, so a wrong admin password is shown inside it.

## Tab and admin gating

- The confirmed role field is `useProfileData().user.role`; the admin role value is exactly `admin` (consistent with `src/data/permissionsData.js`).
- Trigger, panel, SMTP component rendering, and query enablement all enforce the admin role.
- Non-admin users opening `?tab=email` fall back to `general`, preserving other query parameters.
- `PrivateRoute` initializes the profile store in an effect. The Settings page waits for a profile before rewriting an email deep link, avoiding an admin's initial link being prematurely replaced.
- All eight fields are present: host, port, SSL/STARTTLS security, username, password, From email, and display name. Port remains a separately editable setting.
- Each save asks for the admin password and sends the current saved non-secret values plus only that field's change. Other unsaved field drafts are excluded. Only saving the Password field includes `password`.
- The top notice appears when host is empty or no password is saved. Update metadata uses the existing `formatTimestamp` helper and muted text.
- Connection testing uses saved values with `password: null` and says "No email is sent." The optional email action uses saved server settings and explains that it sends one email to the current admin. Both show theme-aware success/failure results inline, with ShowApiErrors for HTTP errors. Successful saves clear previous test results.

## Hooks

| Hook | Behavior |
| --- | --- |
| `useSmtpSettings` | Admin-enabled GET `/settings/smtp`; passes the query cancellation signal. |
| `useUpdateSmtpSettings` | PUT `/settings/smtp`; existing handleAPIPromise toast pattern; awaits invalidation of the SMTP query. Removes submitted credential properties from its variables after completion/failure. |
| `useRevealSmtpPassword` | POST `/settings/smtp/reveal`; delivers the secret through `onRevealed`, returns no mutation data, and emits no success toast. Removes callback and admin-password variables before making the request. |
| `useTestSmtpConnection` | POST `/settings/smtp/test`; returns the direct result for inline display. |
| `useSendSmtpTestEmail` | POST `/settings/smtp/test-email` without a request body; returns the direct result for inline display. |

SMTP hooks consume direct JSON responses without reading `.data` again. Only the settings GET is a query; all four actions are mutations. SMTP mutations use `gcTime: 0`. Inline consumers handle mutation errors without the global duplicate error toast; update retains its requested toast pattern.

## Password handling

- The GET cache contains only the backend's masked password representation. Field display uses `hasPassword` and a fixed eight-bullet mask, never an assumed plaintext GET value.
- The revealed value is retained only in the `EditableField` component's `revealed` state. It passes transiently through the API response and confirmation promise to reach that state.
- React Query caches mutation data as well as query data. The reveal mutation intentionally returns `undefined`. Its callback is removed from mutation variables before the API call so the cache cannot retain a callback tied to a promise resolved with the password.
- Hide discards the revealed state. Starting an edit, cancelling it, or completing a save clears local secret state/drafts. Password fields begin editing empty with the "Enter new password" placeholder. The password component is also remounted after updated metadata/password presence changes. Leaving the tab, unmounting, or losing admin access discards the component state.
- Admin passwords are cleared on close and after failed confirmation. No revealed password is written to React Query caches, storage, the URL, logs, or toast messages.
- A real React Query mutation-cache assertion, using a mocked API and dummy credentials only, verified undefined mutation data and empty variables after reveal.

## Checks run

- `git branch --show-current`: `roy`; initial frontend `git status --short`: empty. Backend branch also confirmed `roy` before writing this report.
- `npm.cmd run build`: PASS, including after the final code changes.
- `npx.cmd eslint` on all ten new/changed frontend JS/JSX files: PASS, zero errors or warnings, including after the final code changes.
- `npm.cmd run lint`: existing baseline remains **22 problems (7 errors, 15 warnings)** in untouched files. Full lint exits nonzero because of those existing errors. All are existing react-hooks rules; none occur in the changed/new files.
- `git diff --check`: PASS.
- Code-level assertions with dummy data and mocked API calls: PASS for admin-only query enablement, direct response handling, allowlisted saved-value payloads, password omission/replacement, update invalidation, reveal cache exclusion, credential cleanup on success/failure, connection payload using `password: null`, and body-free test-email calls.
- Scanned added/modified content: no `console.log`, `localStorage`, `sessionStorage`, or password-bearing toast calls. Reviewed URL handling: only Settings tab selection is written to search parameters.
- The PowerShell execution policy blocks the `npm.ps1`/`npx.ps1` wrappers; the equivalent `.cmd` wrappers were used without changing system settings.
- No real API calls, connection tests, or test emails were executed. No automated browser, visual, or screenshot checks were performed, as instructed.

## Initial-setup API limitation

The existing backend validator in `src/CleanArchitecture/Web/Validations/SmtpSettingsValidation.cs` requires nonempty host and username plus a valid From email on **every PUT**, including one-field updates. Therefore, when multiple required saved fields are empty, the specified "all saved values plus one changed field" contract cannot initialize the configuration one field at a time: saving host still sends the empty saved username/From values, and vice versa.

The frontend implements the requested contract and displays these validation errors in the confirmation dialog. It does not substitute invented settings or include other unsaved drafts. Initializing a fully empty configuration requires a separately agreed API validation change or a setup flow that can save multiple fields together. No such out-of-scope backend or flow change was made. This limitation should be resolved before expecting the not-set-up state to support complete onboarding.

## Screens and states for the developer to check

1. Email tab visible only for admins; admin `?tab=email` works on a fresh page load; non-admin deep links fall back to General.
2. View mode for every field, including eight-bullet password masking, empty values, update metadata, and left-side accessible icon buttons.
3. Edit each field, including numeric Port and SSL/STARTTLS; Enter saves, Escape cancels, and select keyboard selection works.
4. Save with a wrong admin password: readable inline error, cleared confirmation input, retry remains possible. Save with the right password: updated field/metadata, other saved values preserved, other unsaved drafts excluded.
5. Cancel confirmation and dismiss it with Escape/outside click; reopening starts with an empty admin-password input. Check pending-state button disabling/spinners.
6. Show the SMTP password with wrong/right admin passwords, Hide it, edit it starting empty, and navigate away/back to confirm it is masked again.
7. Save a new SMTP password; then save another field and confirm that the saved password remains unchanged.
8. Test connection: both success and failure responses, API/network error, loading state, and the "No email is sent" copy.
9. Optional test email: success/failure responses, API/network error, loading state, helper text, and actual delivery to the signed-in admin when manually invoked.
10. Not-set-up notice when host is empty or no password exists; review the initial-setup API limitation above.
11. Loading spinner and failed settings-load retry.
12. All of the above in dark and light mode, including narrow-screen field/tab/button layout and inline result colors.

## Claude review (2026-12-01): passed, with two fixes

- **Initial-setup limitation (found by Codex) fixed in the backend:** PUT `api/settings/smtp` now checks formats only (empty host, username or From allowed), so an empty configuration can be filled one field at a time. The connection test still requires host, username and From, and `MailService` still refuses to send until everything is set. The service also stores `""` for a null host, username or From (columns are NOT NULL). Backend build OK. Not runtime-tested (no local admin login); covered by the developer's screen check.
- **EditableField:** an emptied number field now sends `0`, so the API returns its readable range message instead of a JSON conversion error.
- Code checked: admin gating (tab, panel, query), hooks before early returns, the revealed password lives only in `EditableField` state (not cached, stored, logged or toasted), PUT sends the saved values plus one changed field, and `password` only when the password field is saved. Base UI select keeps boolean values for Security.
- Lint clean on all changed files; build OK.
