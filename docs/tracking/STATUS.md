# ARDH — Work Tracker (Backend + Frontend)

Single source of truth for the current round of client issues, covering **both** repos:

| Repo | Path (dev machine) | Branch |
|---|---|---|
| Backend (.NET 8, SQL Server) | `C:\Users\ROY\Desktop\works\ARDH-Backend` | `roy` |
| Frontend (Vite + React) | `C:\Users\ROY\Desktop\works\ardh-frontend` | `roy` |

Details of each issue (root cause, evidence, agreed solution) live in [ISSUES.md](ISSUES.md).
Implementation specs (handed to Codex) will live in [specs/](specs/).
Production deployments are logged in [../../vps/production_deployment_log.md](../../vps/production_deployment_log.md).

_Last updated: 2026-11-26_

---

## Workflow (agreed 2026-11-26)

1. **Discuss** every problem and verify it against the real code (no assumptions).
2. **Design** the fix for each problem and agree on it.
3. **Build** — Codex implements from the written spec.
4. **Review** — Claude reviews the diff against the spec and tests it in the running app; Codex fixes anything found.
5. **Track** — this file is updated after every step.
6. **Clean up** — remove files no longer needed from both repos (list approved before deleting).

Production steps for every release: **back up the prod DB first**, then deploy, then verify, then log it in the deployment log.

**HARD RULE — never touch production data.** Our work on prod is limited to: deploying reviewed code, taking DB backups, restoring a backup only if a deployment fails, and read-only diagnostics (SELECT only). No edits, inserts, deletes or "data repairs" — not even to correct a record on the client's behalf. If an issue needs a code fix, we fix the code; if not, we explain to the client what happened and they correct their own data in the app.

**Order rule:** fastest/easiest fixes first, so the client sees results early (see "Work order" below).

**Client replies:** every time an issue is resolved, a short **non-technical** reply for the client is written in [CLIENT_REPLIES.txt](CLIENT_REPLIES.txt) — plain language, what changed and how to use it, no code or jargon.

---

## Status board

Statuses: `Open` → `Analyzed` → `Designed` → `Building` → `In review` → `Done` → `Deployed`

| ID | Issue | Repo(s) | Status | Next step |
|---|---|---|---|---|
| P-01 | List resets to page 1 after "View Details" | Frontend | **Built & review PASSED** (`2c7c605`, browser-tested) — [reports/BATCH-1-frontend-review.md](reports/BATCH-1-frontend-review.md) | Ready — ships in the combined release |
| P-02 | Bulk delete with a single password | Backend + Frontend | **Built & review PASSED** — backend `fc5034c`, `4695341` (62/62); frontend `ce47b10` (23/23 browser checks) — [backend review](reports/BATCH-3-backend-review.md), [frontend review](reports/BATCH-3-frontend-review.md) | Ready — ships in the combined release |
| P-03 | Excel bulk-upload attachments don't open (zip upload) | Backend + Frontend | Backend **DONE, review PASSED** (`c45c36f`, `6783fb0`, `3f5bffb`, `becb793` + fix-ups `e399c28` limits endpoint, `bbdd0be` public extension list; 29/29 local checks; migration verified schema-only) — [reports/BATCH-4-backend-review.md](reports/BATCH-4-backend-review.md) Frontend **DONE, review PASSED** (`e615e36`, `cc46078`; browser 38/38 + DB 6/6) — [reports/BATCH-4-frontend-review.md](reports/BATCH-4-frontend-review.md) | Release (with R-01 file copy-in) |
| P-04 | Occupancy report: flat filter + received income | Backend + Frontend | **Built & review PASSED** — backend `412003e`, `dd84ddd`; frontend `b54fe80` (25/25 browser checks) — [backend review](reports/BATCH-2-backend-review.md), [frontend review](reports/BATCH-2-frontend-review.md) | Ready — ships in the combined release |
| **R-01** | **Uploaded documents not on persistent storage — release would delete them (74 docs + 52 bulk files on prod)** | Backend + server | **RELEASE BLOCKER — found & verified on prod** — [ISSUES.md R-01](ISSUES.md) | Volumes in Batch 4 backend (spec A1); file copy-out/copy-in steps in release procedure |
| P-05 | Flat not offered for new tenant after move-out (flat 502) | Backend | **Root cause found on prod: records hand-edited (not a system fault).** Preventive fix + permanent-delete audit trail **built & review PASSED** (`2382ade`, `889f4f7`, 15/15 local checks) — [reports/BATCH-1-backend-review.md](reports/BATCH-1-backend-review.md) | Send client explanation; ready — ships in the combined release |

---

## Work order (easiest / fastest first)

| Order | Batch | Issues | Size | Why this position |
|---|---|---|---|---|
| 1 | Batch 1 | **P-01** page reset | Small — 2 frontend files | Tiny change, client feels it daily |
| 1 | Batch 1 | **P-05** stuck flats | Small — backend logic + one-time data repair | Blocks real work on prod (can't re-let flat 502) |
| 2 | Batch 2 | **P-04** occupancy filter + received income | Medium — 1 backend service + report page | Self-contained, no infra changes |
| 3 | Batch 3 | **P-02** bulk delete | Medium/large — 5 modules, backend + table selection UI | Repetitive but touches many screens |
| 4 | Batch 4 | **P-03** zip attachments | Largest — upload flow, zip handling, security, Nginx limits | Most moving parts + server config change |

Each batch = spec → Codex build → review → deploy (with backup) → client reply.

---

## Open items / pending actions

- [x] Run the P-05 / P-03 diagnostics on prod (read-only, 3 rounds) and record results in ISSUES.md.
- [ ] Send the P-05 explanation to the client (draft in CLIENT_REPLIES.txt) and ask who should be on flat 502.
- [x] Design implementation batches and plan → [PLAN.md](PLAN.md).
- [x] Write Batch 1 spec → [specs/BATCH-1.md](specs/BATCH-1.md).
- [x] Codex builds Batch 1 backend (Parts B, C) → Claude review PASSED.
- [x] Codex builds Batch 1 frontend (Part A) → Claude review PASSED.
- [x] Batch 2 spec written → [specs/BATCH-2.md](specs/BATCH-2.md).
- [x] Batch 2: Codex backend → review → Codex frontend → review — PASSED.
- [x] Batch 3 spec written → [specs/BATCH-3.md](specs/BATCH-3.md).
- [x] Batch 3: Codex backend → review → Codex frontend → review — PASSED.
- [x] **Batch 3 fix-up (approved 2026-11-27) — DONE `f621621`, review passed:** F1 remove admin-password console logging in `CommonDeleteDialog` (pre-existing, live in prod); F2 correct "permanently delete" wording; F3 refresh equipment after maintenance deletes — [prompts/BATCH-3-frontend-fixup.md](prompts/BATCH-3-frontend-fixup.md).
- [x] Batch 4 spec written → [specs/BATCH-4.md](specs/BATCH-4.md).
- [x] Batch 4 backend: Codex → review → fix-ups 1 (limits endpoint `e399c28`) and 2 (no reflection `bbdd0be`) → PASSED.
- [x] Batch 4 frontend: Codex (`e615e36`, `cc46078`) → review PASSED (38/38 browser + 6/6 DB) — [reports/BATCH-4-frontend-review.md](reports/BATCH-4-frontend-review.md).
- [x] Full local regression of all batches — PASSED ([reports/REGRESSION-pre-release.md](reports/REGRESSION-pre-release.md)).
- [x] Local Docker dress rehearsal — PASSED ([reports/REHEARSAL-docker.md](reports/REHEARSAL-docker.md)).
- [ ] Merge `roy` → `main` (backend, then frontend).
- [ ] **Combined release after Batch 4** (decided 2026-11-27): full local regression → push `roy` → `main` → prod DB backup → backend deploy → frontend deploy → verify → log → client replies.
- [ ] Specs for Batches 2–4 (written one batch at a time, after the previous ships).
- [ ] Take a prod DB backup before any deployment (see deployment log process).
- [ ] Install Codex CLI on the dev machine (`npm i -g @openai/codex`) — not found on PATH as of 2026-11-26.

## Cleanup candidates (NOT approved yet — do not delete)

To be reviewed at the end of the round:

- Backend: `POSTMAN_AND_FRONTEND_CHANGES.md`, `permanent_delete_warnings.json`, `masterData/`
- Frontend: `permanent_delete_warnings.json`
- Backend hardening (later): single deletes accept the admin password in the URL query; repository single-record lookups include soft-deleted rows (single delete can re-delete).
- Backend maintenance: AutoMapper 12.0.1 has a known vulnerability advisory (NU1903 build warning).
- Frontend: occupancy report loading skeleton sized for 8 columns (table now has 10).
- Frontend code health (noticed in Batch 1 review): repo-wide lint debt (29 errors / 15 warnings), nested-button warning in `Logout.jsx`, unwired search box in `OwnerPropertiesList`, Vite `<path-to-image>` build warning. Batch 4 cosmetic: "Choose zip" outline barely visible in dark mode; "1 files" wording for a single file.

---

## Local development environment (set up 2026-11-26)

| Service | URL / location |
|---|---|
| Frontend (Vite dev) | http://localhost:5173 — `npm run dev` |
| Backend API | http://localhost:5240 (Swagger `/swagger`) — `run.bat` |
| Database | SQL Server Express `localhost\SQLEXPRESS`, DB `ArdhDb` (32 migrations applied) |

- `ARDH-Backend\.env` (gitignored): local connection string (Windows auth), random JWT key, SMTP left blank (password-reset OTPs are printed in the backend console).
- `ardh-frontend\.env` (gitignored): `VITE_PROXY_TARGET=http://localhost:5240` (the example file points at production).
- Local login: `admin@ardh.local` — password was reset locally on 2026-11-26 (local DB only; ask the developer for it). The previous hash was backed up outside the repo.
- The local DB contains small test data only — it is **not** a copy of production.

---

## Change log

| Date | Change |
|---|---|
| 2026-11-26 | Tracker created. Local env set up. P-01 … P-05 analyzed against the code; decisions for P-02/P-03/P-04 agreed. |
| 2026-11-26 | Work order agreed (easiest first, 4 batches). Client-reply file added. Prod diagnostic script added (`sql/prod-diagnostics.sql`). |
| 2026-11-27 | Docker dress rehearsal passed: backup/verify, file copy-out, deploy (documents empty until copy-in — R-01 confirmed), copy-in with identical checksums, files survive a further rebuild. |
| 2026-11-27 | Full pre-release regression passed (all 8 suites; only the known `Logout.jsx` warning); local DB back to its starting state. |
| 2026-11-27 | Batch 4 frontend built by Codex (`e615e36` Settings limits + info hints, `cc46078` optional zip in bulk upload); review passed, no fix-up. **All 4 batches done.** Cosmetic: dark-mode "Choose zip" outline, "1 files" wording. |
| 2026-11-27 | Batch 4 backend fix-ups: `e399c28` limits endpoint (verified live), `bbdd0be` reflection replaced with `BulkAttachmentLimits.AllowedExtensions` (response identical). Batch 4 backend complete; frontend prompt written. |
| 2026-11-27 | Batch 4 backend built by Codex (4 commits); review passed (29/29; migration = 4 AddColumn only, applied locally with row counts unchanged). Fix-up requested: `GET /api/upload/attachments-zip/limits`. |
| 2026-11-27 | **Production safety rulebook** added: `DEPLOYMENT_SAFETY.md` (backend root) + `AGENTS.md`/`CLAUDE.md` in both repos so every AI agent reads it. Release procedure now: verified DB backup, files backup with counts, frontend site backup, off-server copy, local Docker dress rehearsal, UI-only smoke tests on prod. |
| 2026-11-27 | Batch 4 spec written (P-03 zip attachments, configurable limits, R-01 volumes). |
| 2026-11-27 | **R-01 found:** `/app/document` and `/app/bulk-upload` are not on Docker volumes; verified on prod (74 + 52 files at risk). Release procedure updated with file copy-out/in. Batch 4 limits made admin-configurable (all three; 500 MB ceiling); schema-only migration approved. |
| 2026-11-27 | Batch 3 fix-up (`f621621`): admin password no longer logged to the browser console; delete dialog wording corrected; equipment refreshed after maintenance deletes. Review passed. |
| 2026-11-27 | Batch 3 frontend built by Codex (`ce47b10`); Claude review passed (23/23 browser checks). **Batch 3 complete.** Security finding: `CommonDeleteDialog` logs the admin password to the console (pre-existing). |
| 2026-11-27 | Batch 3 backend built by Codex (`fc5034c`, `4695341`); Claude review passed (62/62 checks across 5 modules). |
| 2026-11-27 | Batch 3 spec written (P-02 bulk delete, 5 modules). |
| 2026-11-27 | Batch 2 frontend built by Codex (`b54fe80`); Claude review passed (25/25 browser checks). **Batch 2 complete.** |
| 2026-11-27 | Batch 2 backend built by Codex (`412003e`, `dd84ddd`); Claude review passed (income rules verified locally). |
| 2026-11-27 | Batch 1 frontend built by Codex (`2c7c605`); Claude review passed, browser-tested on the local app. Batch 1 ready to deploy. |
| 2026-11-26 | Batch 1 backend built by Codex (`2382ade`, `889f4f7`); Claude review passed, 15/15 local acceptance checks. |
| 2026-11-26 | Batch plan written (PLAN.md) and Batch 1 spec (specs/BATCH-1.md). Hard rule added: never touch prod data. |
| 2026-11-26 | Prod diagnostics rounds 1–3 run. P-05: flat 502 records were hand-edited after a successful move-out/add — not a system fault; no data repair needed. P-03: no broken attachments in prod. |
