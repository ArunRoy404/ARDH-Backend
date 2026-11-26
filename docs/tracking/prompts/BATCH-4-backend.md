# Codex task — Batch 4, BACKEND (Part A)

You are working in the repo `C:\Users\ROY\Desktop\works\ARDH-Backend` (.NET 8, EF Core, SQL Server), branch **`roy`**.

## What to do
Implement **Part A** of `docs/tracking/specs/BATCH-4.md` exactly as written (A1–A5).
- Read the spec fully first, especially "Rules for the implementer" and "Agreed business rules".
- For context only, read the P-03 and R-01 sections of `docs/tracking/ISSUES.md`.
- Ignore Part B (frontend repo).

## Hard rules
- Confirm you are on branch `roy` (`git branch --show-current`). If not, stop and report.
- Change only what Part A lists. Anything else → report it, don't change it.
- **Exactly one EF migration, adding columns only.** Create it with the project's normal EF tooling (`dotnet ef migrations add ...`), then open the generated file and confirm it contains only `AddColumn` calls (and the matching `DropColumn` in `Down`). No `Sql(...)`, `InsertData`, `UpdateData`, `DeleteData`. **Do not run `dotnet ef database update`** and do not connect to any database.
- `dotnet build` must succeed with no new warnings in the files you touched. If files are locked by a running app, report it — do not kill processes.
- Commits: (1) R-01 docker volumes, (2) settings limits + migration, (3) zip endpoint + processing, (4) nginx example + docs + Postman. Stage only files you changed (`git add <paths>`), never `git add -A` / `git add .`. Do **not** push.
- Do not start the app.

## Report (required)
Write `docs/tracking/reports/BATCH-4-backend-codex.md` (do not commit it) with:
1. **Status** — Done / Partially done / Blocked
2. **Commits** — `<short sha> <message>`
3. **Files changed** — path + one line each
4. **Spec mapping** — A1–A5: where implemented + any deviation and why
5. **Migration contents** — name, and the exact list of columns added (table, column, type, nullability, default)
6. **Zip safety** — how zip-slip, oversize entries (byte counting) and junk entries are handled
7. **Build** — result and warning count before/after
8. **Not changed but noticed**
9. **Open questions**

Then reply in chat with just the Status line and the report path.
