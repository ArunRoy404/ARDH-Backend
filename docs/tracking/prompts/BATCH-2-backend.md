# Codex task — Batch 2, BACKEND (Part A)

You are working in the repo `C:\Users\ROY\Desktop\works\ARDH-Backend` (.NET 8, EF Core, SQL Server), branch **`roy`**.

## What to do
Implement **Part A** of `docs/tracking/specs/BATCH-2.md` exactly as written.
- Read the spec fully first, including "Rules for the implementer" and "Agreed business rules".
- For context only, read the P-04 section of `docs/tracking/ISSUES.md` and `docs/occupancy-report.md`.
- Ignore Part B (frontend repo).

## Hard rules
- Confirm you are on branch `roy` (`git branch --show-current`). If not, stop and report.
- Change only what Part A lists. Anything else → report it, don't change it.
- No EF migrations, no entity/DbContext/configuration changes, no SQL or data scripts.
- `dotnet build` must succeed with no new warnings in the files you touched. If the build fails because files are locked by a running app, report it — do not kill processes.
- Commits: one for the code (A1–A4), one for docs + Postman (A5). Stage only the files you changed (`git add <paths>`), never `git add -A` / `git add .`. Do **not** push.
- Do not start the app or connect to any database.

## Report (required)
Write `docs/tracking/reports/BATCH-2-backend-codex.md` (do not commit it) with these sections:
1. **Status** — Done / Partially done / Blocked
2. **Commits** — `<short sha> <message>`
3. **Files changed** — path + one line each
4. **Spec mapping** — A1–A5: where implemented + any deviation and why
5. **Build** — `dotnet build` result and warning count (before/after)
6. **Not changed but noticed**
7. **Open questions**

Then reply in chat with just the Status line and the report path.
