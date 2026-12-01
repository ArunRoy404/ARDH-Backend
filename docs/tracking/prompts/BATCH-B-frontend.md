# Codex task — Batch B, FRONTEND (admin password out of the URL)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. The backend will accept the admin password for single deletes **only** in the `X-Admin-Password` header (no longer as `?password=` in the URL).

## Change
In these delete mutations, remove `params: password ? { password } : undefined` and send the password **only** as `headers: password ? { "X-Admin-Password": password } : undefined`:
- `src/hooks/amcContracts.hook.js` (~line 164 — currently sends **only** params, add the header)
- `src/hooks/apartment.hook.js`, `building.hook.js`, `deletedHistory.hook.js`, `expense.hook.js`, `income.hook.js`, `maintenance.hook.js`, `owner.hook.js`, `user.hook.js`
- `src/hooks/equipment.hook.js`, `vendor.hook.js` (currently **only** params — add the header)
- `src/hooks/tenant.hook.js` — both the tenant delete (~line 135) and the move-out delete (~line 272)

Then search the whole `src/` for any other place that puts an admin password in a URL or query (`params: { password`, `?password=`) and fix it the same way; list them in the report. Do not touch login / reset-password / change-password flows or bulk delete (bulk already sends it in the body).

Nothing else changes (toasts, dialogs, cache invalidation).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`.
- No browser testing. `npm run build` passes; `npm run lint` not worse than **28 errors / 15 warnings**, nothing new in touched files.

## Report
Write `docs/tracking/reports/BATCH-B-frontend-codex.md` **in the backend repo** (`C:\Users\ROY\Desktop\works\ARDH-Backend`, not committed): Status · Files changed (13 mutations + any extra found) · Build/lint.
Then reply in chat with just the Status line and the report path.
