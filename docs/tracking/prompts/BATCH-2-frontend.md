# Codex task — Batch 2, FRONTEND (Part B)

You are working in the repo `C:\Users\ROY\Desktop\works\ardh-frontend` (Vite + React 19, React Router 7, TanStack Query, react-hook-form), branch **`roy`**.

## What to do
Implement **Part B** of the spec at
`C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\specs\BATCH-2.md` exactly as written.
- Read the spec fully first, including "Rules for the implementer" and "Agreed business rules".
- The backend part (Part A) is already done on the backend's `roy` branch: the API now accepts `apartmentId` on `GET /api/occupancy-reports`, `/summary` and `/export`, returns `receivedRent` / `otherReceived` per item and `totalReceivedRent` / `totalOtherReceived` in the summary. See `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\occupancy-report.md`.
- Ignore Part A.

## Hard rules
- Confirm you are on branch `roy` in `ardh-frontend` (`git branch --show-current`). If not, stop and report.
- Change only the files Part B lists (plus `src/hooks/useResetFieldOnChange.js` **only** if you choose to extend it as B1 allows). Anything else → report it, don't change it.
- Do not change any file in the `ARDH-Backend` repo except creating the report file below.
- `npm run build` must pass. `npm run lint`: the repo has pre-existing lint debt (29 errors / 15 warnings before Batch 2) — report totals before/after; your files must add no new errors.
- One commit. Stage only the files you changed (`git add <paths>`), never `git add -A` / `git add .`. Do **not** push.

## Report (required)
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-2-frontend-codex.md` (do not commit it) with these sections:
1. **Status** — Done / Partially done / Blocked
2. **Commits** — `<short sha> <message>`
3. **Files changed** — path + one line each
4. **Spec mapping** — B1–B3: what you implemented + any deviation and why (include your choice for resetting the flat to "all")
5. **Lint / build** — totals before/after, build result
6. **Not changed but noticed**
7. **Open questions**

Then reply in chat with just the Status line and the report path.
