# Codex task — Batch 1, BACKEND (Parts B + C)

You are working in the repo `C:\Users\ROY\Desktop\works\ARDH-Backend` (.NET 8, EF Core, SQL Server), branch **`roy`**.

## What to do
Implement **Part B** and **Part C** of `docs/tracking/specs/BATCH-1.md` exactly as written.
- Read the spec fully before starting, including "Rules for the implementer".
- For context only, read the P-05 section of `docs/tracking/ISSUES.md`.
- Ignore Part A (it is for the frontend repo).

## Hard rules
- Confirm you are on branch `roy` before changing anything (`git branch --show-current`). If not, stop and report.
- Change only what Parts B and C list. Anything else you think should change → mention it in the report, do not change it.
- No EF migrations, no entity/DbContext/configuration changes, no SQL or data scripts.
- Do not touch anything under `docs/` except creating the report file below.
- `dotnet build` must succeed with no new warnings in the files you touched.
- Commits: one commit for Part B, one for Part C. **Stage only the source files you changed** (`git add <paths>`) — never `git add -A` / `git add .`, because `docs/tracking/` contains uncommitted files that must not be committed. Do **not** push.
- You cannot run the acceptance steps against a real database — that is fine. Do not start the app against any database other than local.

## Report (required)
When done, write `docs/tracking/reports/BATCH-1-backend-codex.md` (do not commit it) with exactly these sections:

1. **Status** — Done / Partially done / Blocked (one line).
2. **Commits** — `<short sha> <message>` for each commit.
3. **Files changed** — each path + one line on what changed.
4. **Spec mapping** — for each item B1–B6 and C1: where it is implemented (file + method) and any deviation from the spec with the reason.
5. **Build** — the result of `dotnet build` (success/fail, warning count).
6. **Not changed but noticed** — anything worth flagging.
7. **Open questions** — anything ambiguous in the spec and what you chose.

Then reply in chat with just: the Status line and the report path.
