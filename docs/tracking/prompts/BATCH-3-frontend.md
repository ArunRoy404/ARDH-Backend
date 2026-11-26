# Codex task — Batch 3, FRONTEND (Part B)

You are working in the repo `C:\Users\ROY\Desktop\works\ardh-frontend` (Vite + React 19, TanStack Table/Query, react-hook-form), branch **`roy`**.

## What to do
Implement **Part B** of the spec at
`C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\specs\BATCH-3.md` exactly as written.
- Read the spec fully first, including "Rules for the implementer" and "Agreed business rules".
- The backend (Part A) is done on the backend's `roy` branch: `POST /api/<income|expenses|maintenance|equipment|amc-contracts>/bulk-delete` with JSON body `{ "ids": [...], "password": "..." }` returns `{ deleted, failed: [{ id, reason }] }` (wrapped in the usual `data` envelope). Errors: 400 `{ message }` for empty selection, >100 ids, or "Invalid Admin password.".
- Ignore Part A.

## Hard rules
- Confirm you are on branch `roy` in `ardh-frontend` (`git branch --show-current`). If not, stop and report.
- Change only what Part B lists: `DataTable.jsx`, the new `BulkDeleteBar`, the 5 module hook files, and the 5 modules' `*List.jsx` / `*Table.jsx`. Anything else → report it, don't change it.
- `DataTable` selection must be **opt-in**: every table that doesn't pass `selectable` must render and behave exactly as before.
- Do not change any file in the `ARDH-Backend` repo except creating the report file below.
- `npm run build` must pass. `npm run lint`: report totals before/after (pre-existing debt: 29 errors / 15 warnings); your changes must add no new errors.
- One commit. Stage only files you changed (`git add <paths>`), never `git add -A` / `git add .`. Do **not** push.

## Report (required)
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-3-frontend-codex.md` (do not commit it) with:
1. **Status** — Done / Partially done / Blocked
2. **Commits** — `<short sha> <message>`
3. **Files changed** — path + one line each
4. **Spec mapping** — B1–B4 (per module for B3/B4): what you implemented + any deviation and why
5. **Other DataTable users** — list the tables that use `DataTable` without `selectable` and confirm they are unaffected
6. **Lint / build** — totals before/after, build result
7. **Not changed but noticed**
8. **Open questions**

Then reply in chat with just the Status line and the report path.
