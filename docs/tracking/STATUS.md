# ARDH — Work Tracker (Backend + Frontend)

Single source of truth for the current round of client issues, covering **both** repos:

| Repo | Path (dev machine) | Branch |
|---|---|---|
| Backend (.NET 8, SQL Server) | `C:\Users\ROY\Desktop\works\ARDH-Backend` | `roy` |
| Frontend (Vite + React) | `C:\Users\ROY\Desktop\works\ardh-frontend` | `roy` |

Details of each issue (root cause, evidence, agreed solution) live in [ISSUES.md](ISSUES.md).
Implementation specs live in [specs/](specs/) (older batches: Codex prompts in [prompts/](prompts/)).
Production deployments are logged in [../../vps/production_deployment_log.md](../../vps/production_deployment_log.md).

_Last updated: 2026-12-19 — **Batch O deployed to production** (email reminder settings and summary emails; backup `2026-12-19-1659`); no Codex from now on, Claude builds. Earlier: 2026-12-14 — **Round 3 deployed to production** (Batches H–M + R3-B1; backup `2026-12-13-2059`; all row and file counts unchanged; client to check screens). Earlier: 2026-12-09 — Round 3 analyzed. Earlier: 2026-12-01 — **Production moved to Dokploy** (VPS reinstalled; `main` with Batches A–G deployed; data and files restored and verified table by table). SMTP set up by the client 2026-12-02 (test email succeeded). Details: [../../vps/production_deployment_log.md](../../vps/production_deployment_log.md)_

---

## Workflow (agreed 2026-11-26)

1. **Discuss** every problem and verify it against the real code (no assumptions).
2. **Design** the fix for each problem and agree on it.
3. **Build** — Claude implements from the agreed design, one repo at a time (backend first).
4. **Review** — Claude self-reviews the full diff against the design, runs build/lint, and lists the screens to check; the developer checks screens on the **test** site (`ardh.techreion.com`). The developer has **no account on the production website**: never ask them to check production screens; after a release the client checks them (via the client reply). Claude fixes anything found.

**No Codex from 2026-12-19:** the developer no longer has Codex. Claude builds, reviews, commits and pushes `roy`. No more Codex prompts; each step gets a short build report in [reports/](reports/) (for example `BATCH-O1-backend.md`). Earlier batches' Codex prompts and reports stay as history.
5. **Track** — this file is updated after every step.
6. **Clean up** — remove files no longer needed from both repos (list approved before deleting).

Production steps for every release: **back up the prod DB first**, then deploy, then verify, then log it in the deployment log.

**HARD RULE — never touch production data.** Our work on prod is limited to: deploying reviewed code, taking DB backups, restoring a backup only if a deployment fails, and read-only diagnostics (SELECT only). No edits, inserts, deletes or "data repairs" — not even to correct a record on the client's behalf. If an issue needs a code fix, we fix the code; if not, we explain to the client what happened and they correct their own data in the app.

**Git rules (2026-11-30):** both repos — commit and push **only on `roy`**, never `main` (the developer merges; a push to frontend `main` redeploys production). Claude commits and pushes `roy` after its review (until 2026-12-19 Codex built and left changes uncommitted).

**Testing rule (2026-11-30):** no browser / visual / screenshot testing by AI agents (token cost). Claude does a careful code-level review plus build/lint and lists the screens to check; the developer or client does the visual checks.

**Per-batch routine (from Round 3, 2026-12-13):**
- Before each batch, show the developer a brief: title, the client's questions, and the recommended solution with the reason. Start only after the go-ahead.
- Before and during the build, trace every connected module in the code (for example, a field change affects the bulk upload template and validators; a table column change affects the Excel export and summary). These are listed in the build report and checked in review.
- After one or more batches are done, add the client reply to `CLIENT_REPLIES_ROUND3.txt`. For each batch: serial number and title, then what changed, what it does, and a note for the client. Plain text, organized and spaced, neither too long nor too short.

**Order rule:** fastest/easiest fixes first, so the client sees results early (see "Work order" below).

**Client replies:** round 2 replies are kept in [CLIENT_REPLIES_ROUND2.txt](CLIENT_REPLIES_ROUND2.txt), updated as each issue progresses. Every time an issue is resolved, a short **non-technical** reply for the client is written in [CLIENT_REPLIES.txt](CLIENT_REPLIES.txt) — plain language, what changed and how to use it, no code or jargon.

---

## Status board

Statuses: `Open` → `Analyzed` → `Designed` → `Building` → `In review` → `Done` → `Deployed`

| ID | Issue | Repo(s) | Status | Next step |
|---|---|---|---|---|
| P-01 | List resets to page 1 after "View Details" | Frontend | **Deployed 2026-11-26** (`2c7c605`) — [review](reports/BATCH-1-frontend-review.md) | Client confirmed |
| P-02 | Bulk delete with a single password | Backend + Frontend | **Deployed 2026-11-26** (backend `fc5034c`, `4695341`; frontend `ce47b10`, fix-up `f621621`) — [backend review](reports/BATCH-3-backend-review.md), [frontend review](reports/BATCH-3-frontend-review.md) | Client confirmed |
| P-03 | Excel bulk-upload attachments (zip upload + configurable limits) | Backend + Frontend + Nginx | **Deployed 2026-11-26** (backend `c45c36f`, `6783fb0`, `3f5bffb`, `becb793`, `e399c28`, `bbdd0be`; frontend `e615e36`, `cc46078`; Nginx zip-route block on both sites) — [backend review](reports/BATCH-4-backend-review.md), [frontend review](reports/BATCH-4-frontend-review.md) | Client confirmed |
| P-04 | Occupancy report: flat filter + received income | Backend + Frontend | **Deployed 2026-11-26** (backend `412003e`, `dd84ddd`; frontend `b54fe80`) — [backend review](reports/BATCH-2-backend-review.md), [frontend review](reports/BATCH-2-frontend-review.md) | Client confirmed |
| P-05 | Flat not offered for new tenant after move-out (flat 502) | Backend | **Not a system fault** (records hand-edited by client staff). Preventive occupancy fix + permanent-delete audit trail **deployed 2026-11-26** (`2382ade`, `889f4f7`) | Client confirmed |
| R-01 | Uploaded documents not on persistent storage | Backend + server | **Fixed & deployed 2026-11-26** — new volumes, all 74 documents + 52 bulk files copied in and verified | — |
| F-A | Quick UI fixes (occupancy skeleton, zip button dark mode + "1 file", owner properties search) | Frontend | **Done, on `roy`, not deployed** (`aa6494a`) | Developer/client visual check; next release |
| F-B | Single-delete admin password in header only; move-out delete password check; no re-delete | Backend + Frontend | **Done, on `roy`, not deployed** (backend `8ae14fd`, frontend `e8ddb9c`) | Next release — **frontend first** |
| F-C | Remove AutoMapper (NU1903 advisories) | Backend | **Done, on `roy`, not deployed** (`2cc7149`) | Next release |
| R2-01/02 | Income: exact flat filter, owner filter, From/To date (client message 2026-12-01). Analyzed: flat search is a loose "contains" over flat/building/notes/reference (real bug); date filter supported by API but not on screen; no owner filter; export ignores filters | Backend + Frontend | **Done on `roy`, not deployed** — searchable dropdowns (Building → Flat, Owner) like Apartments/Occupancy; owner = flat's current owner; whole "To" day included; export follows filters | **E1 backend: done, review passed** (`de75ae6`; [prompt](prompts/BATCH-E1-backend.md), [report](reports/BATCH-E1-backend-codex.md)) → **E2 frontend: done, review passed** (`116ea3a`; [prompt](prompts/BATCH-E2-frontend.md), [report](reports/BATCH-E2-frontend-codex.md)). Batch E complete, not deployed |
| R2-03/04 | **CRITICAL** — bulk upload accepts values not in the app's lists (client video: expense head "Water"); client wants every bulk upload checked | Backend (+ Frontend lists) | **Done on `roy`, not deployed** (F1 backend): shared reference lists, strict Add/Edit validation and canonical spelling; all seven bulk Create validators, required cells, enum names and exact dates; two-sheet templates. Income duplicate check **kept as in production** (same flat + type + amount in the same month) | **F1 review passed** with one fix: Codex's income duplicate change reverted (the prompt wrongly said income had no check). [Codex report](reports/BATCH-F1-backend-codex.md), [prompt](prompts/BATCH-F1-backend.md). Frontend: nothing required. Next release |
| G | **SMTP settings in the database, admin-managed** (developer request 2026-12-01, before the Dokploy move): SMTP leaves env/appsettings; encrypted password; admin-only API (view masked, reveal with admin password, save with admin password, test connection without sending, optional test email to self); new Settings tab with left-side icon buttons (show/hide, edit, save). `ADMIN_PANEL_PASSWORD` is already unused in code. Schema-only migration (adds SMTP columns to `settings`) **approved** | Backend + Frontend | **Done on `roy`, not deployed.** G1 backend done, review passed: admin-only `api/settings/smtp` (GET masked, PUT + reveal need the admin password, test = connect + login only, test-email to self); AES-GCM password keyed from `IDENTITY_KEY`; migration `AddSmtpSettings` = 7 `AddColumn` on `settings` only; SMTP removed from appsettings/compose/env examples. [prompt](prompts/BATCH-G1-backend.md), [report](reports/BATCH-G1-backend-codex.md) | **G2 frontend done, review passed** ([report](reports/BATCH-G2-frontend-codex.md)); backend save now allows empty fields for first-time setup. Developer screen check next. **Keep `IDENTITY_KEY` from the backup** on the new server. After the move an admin enters SMTP once |
| S-01 | **Security:** password-reset OTPs are written to the API log in plain text (`AuthService` ~line 217, "Password reset OTP generated for {email}: {otp}"), production included. Anyone with log access can reset any account. Found 2026-12-01 during the Dokploy restore test | Backend | **Open**: not designed yet | Log only that an OTP was issued (no code), or log the code only in Development |
| S-02 | **Security:** `LoggingMiddleware` logs every `/api` request and response body (sign-in passwords, admin/delete passwords, password changes), production included. Found 2026-12-01 in the G1 review. G1 excludes only `/api/settings/smtp` | Backend | **Open**: not designed yet | Log bodies only in Development, or redact password/token fields; fix together with S-01 |
| R3-B1 | **Existing bug (found in M2 review 2026-12-14):** Reports page, income view: the **Tenant column is always blank**. `ReportsPage.jsx` reads `tenantName`, but the income API never sends it. In production before Round 3. Income records have no tenant link (only the flat's *current* tenant can be looked up) | Backend + Frontend | **Deployed 2026-12-13**: option D (2026-12-14): tenant worked out from lease dates (whose lease covered the flat on the payment date); no migration, no data change | Backend `ff950fa` ([prompt](prompts/BATCH-R3B1-backend.md), [report](reports/BATCH-R3B1-backend-codex.md)), frontend `b5602b6` (Tenant sort re-enabled, "-" when empty). Client reply: item 7 |
| G-UX | Email (SMTP) tab: per-field save is easy to miss (client typed values, clicked Test connection, got "Host is required…" because nothing was saved). Idea: one "Save all" with a single admin-password prompt, and/or Test connection using the on-screen values (the backend already accepts them) | Frontend | **Open**: idea only, developer to decide | — |
| F-D | Frontend tidy-up (hook order, nested logout button, unused CSS/imports) | Frontend | **Done, on `roy`, not deployed** (`31b102f`) | Next release |

### Round 3 — client change requests (message 2026-12-09)

**Release plan (2026-12-14):** finished batches stay on `roy` and go to the test server first. We finish as many batches as possible, then do **one** production release. **Before that release:** make sure no production data is lost. That means a fresh verified DB and file backup, every new migration schema-only and additive (no drops or data changes), and no volume or upload folder touched.

All five points are **change requests, not bugs**. Analysis, client's words, questions and recommendations: [ISSUES.md → Round 3](ISSUES.md#round-3--client-change-requests-2026-12-09). Copy-paste version for the client questions: [CLIENT_QUESTIONS_ROUND3.txt](CLIENT_QUESTIONS_ROUND3.txt). Batches ordered least work → most work; **L needs J and K first.**

| ID | Batch | Change | Repo(s) | Work | Status | Next step |
|---|---|---|---|---|---|---|
| R3-01 | **H** | Occupancy report columns: "Received in bank", Total Potential Rent and Expected Occupied Rent swap positions, Variance (Expected Occupied − Received in bank) replaces "Other" (client point 4; question corrected 2026-12-13) | Backend + Frontend | Small | **Deployed 2026-12-13** — built with our recommendations (developer 2026-12-13): variance = Expected Occupied − Received; "Received in bank" = rename only; "Other Received" removed. Client can change later (code only) | H1 backend `9684195` ([prompt](prompts/BATCH-H1-backend.md), [report](reports/BATCH-H1-backend-codex.md)) and H2 frontend `abef445` ([prompt](prompts/BATCH-H2-frontend.md), [report](reports/BATCH-H2-frontend-codex.md)): both reviews passed. **Deploy H1 + H2 together** (old frontend expects `otherReceived`). Client reply: [CLIENT_REPLIES_ROUND3.txt](CLIENT_REPLIES_ROUND3.txt) item 1. Developer screen check |
| R3-02 | **I** | Water tankers report: tanker expenses for a date range + export (client point 2) | Backend + Frontend | Small–medium | **Deployed 2026-12-13**: access = Expenses permission (developer 2026-12-14); API under `/api/expenses/water-tankers` so the existing expenses permission rules apply | I1 backend `60bbe9a` ([prompt](prompts/BATCH-I1-backend.md), [report](reports/BATCH-I1-backend-codex.md)) and I2 frontend `4a11e53` ([prompt](prompts/BATCH-I2-frontend.md), [report](reports/BATCH-I2-frontend-codex.md)): both reviews passed. Client reply: item 2. Developer screen check on test server |
| R3-03 | **J** | Lease start date on each apartment; reports ignore earlier days; income before it blocked (client point 5). Schema-only migration **approved 2026-12-14** (one nullable `date` column `apartments.lease_start_date`) | Backend + Frontend | Medium | **Deployed 2026-12-13**, built with our recommendations (developer 2026-12-14): optional "ARDH Lease Start"; existing income untouched, block new entries and date/flat edits only; tenants not blocked; occupancy ignores earlier days | J1 backend `7c60a71` ([prompt](prompts/BATCH-J1-backend.md), [report](reports/BATCH-J1-backend-codex.md); migration = one `AddColumn`, local row counts unchanged; review fix: one day of leeway on the future-date check) and J2 frontend `38de967` ([prompt](prompts/BATCH-J2-frontend.md), [report](reports/BATCH-J2-frontend-codex.md)): both reviews passed. Client reply: item 3. **Deploy J1 + J2 together** (the apartment update replaces all fields, so the old form would clear the date). Migration runs on deploy: back up first |
| R3-04 | **K** | Dated rent / maintenance / water per flat (editable ranges, 2025 back-entry by bulk upload), used by the occupancy report (client point 1). `ApartmentChargeHistory` exists but is auto-dated, view-only and unused by reports | Backend + Frontend | Medium–large | **Deployed 2026-12-13**, built with our recommendations (developer 2026-12-14): flat's dated rent for every day (report figures will change); Excel back-entry; no overlaps, gaps allowed (current flat rent), one open range; ranges synced with the flat fields; edit = apartments permission, delete = admin password. No migration | **K1 backend: done, review passed** (`8c9450d`; [prompt](prompts/BATCH-K1-backend.md), [report](reports/BATCH-K1-backend-codex.md); note: a future-dated range does not roll the flat field over by itself) → **K2 backend: done, review passed** (`7ceab74`; [prompt](prompts/BATCH-K2-backend.md), [report](reports/BATCH-K2-backend-codex.md); days/received/rows proven identical; local DB too empty to show movement, check on test server) → K3 frontend `50b5246` ([prompt](prompts/BATCH-K3-frontend.md), [report](reports/BATCH-K3-frontend-codex.md)): all reviews passed. Client reply: item 4. Deploy K1+K2+K3 together. Compare occupancy figures on the test server |
| R3-05 | **L** | Variance report: expected vs received rent per flat, date range (client point 2). After J + K | Backend + Frontend | Medium | **Deployed 2026-12-13**, built with our recommendations (developer 2026-12-14): rent only; **month-by-month** rows per flat; expected = flat's dated rent for occupied days (same as the occupancy variance); shown as a **"Variance (monthly)" tab inside Occupancy Reports** (same filters, occupancy_reports permission). No migration | **L1 backend: done, review passed** (`5dae411`; [prompt](prompts/BATCH-L1-backend.md), [report](reports/BATCH-L1-backend-codex.md); occupancy output proven identical, monthly figures reconcile) → L2 frontend `e4a9b8d` ([prompt](prompts/BATCH-L2-frontend.md), [report](reports/BATCH-L2-frontend-codex.md)): both reviews passed. Client reply: item 5 |
| R3-06 | **M** | Sorting on every column. Lists are server-paged and no API sorts today, so backend sort on every list endpoint (client point 3) | Backend + Frontend | Large | **Deployed 2026-12-13** (M1 + M2), built with our recommendations (developer 2026-12-14): two rounds — **M1** main screens (Income, Expenses, Apartments, Tenants, Occupancy + Variance, Water tankers), **M2** the rest; header click asc → desc → default; sort in the URL; no sort = today's order; export follows the sort; every data column sortable (whitelisted `sortBy`). No migration | **M1 backend: done, review passed** (`006dba4`; [prompt](prompts/BATCH-M1-backend.md), [report](reports/BATCH-M1-backend-codex.md); no-sort output proven identical, 750 comparisons) → M1 frontend `6f43a2c` ([prompt](prompts/BATCH-M1-frontend.md), [report](reports/BATCH-M1-frontend-codex.md)): review passed. **M1 done, not deployed.** Client reply: item 6. **M2** approved 2026-12-14 (Owners, Vendors, Equipment, Maintenance, AMC, Users, Reports page; owner properties + charge history sorted in the browser; Buildings/Notifications/Deleted History/Activity are cards/feeds, no headers): **M2 backend: done, review passed** (`ee6dfb4`; [prompt](prompts/BATCH-M2-backend.md), [report](reports/BATCH-M2-backend-codex.md); 624 default comparisons + M1 suite re-run) → M2 frontend `2536f5a` ([prompt](prompts/BATCH-M2-frontend.md), [report](reports/BATCH-M2-frontend-codex.md)): review passed. Client reply: item 6 |
| R3-07 | **N** | **Client feedback on L (2026-12-14):** "everything perfect" except the variance report: no repeated flats, **one row per flat for the selected dates** with its values and variance | Backend + Frontend | Small | **Designed**, with our recommendations (developer 2026-12-14): replace the monthly rows (no monthly option); figures taken from the occupancy calculation, so they equal the Occupancy tab exactly (rounding note goes away); columns Building · Flat · Occupied days · Expected · Received in bank · Variance; summary drops Months; tab renamed "Variance"; `monthLabel` sort removed. No migration. **Deploy N1 + N2 together** (old frontend sends `sortBy=monthLabel`, which the new backend rejects with 400). Ship as its own small release, backups first | **N1 backend: done, review passed** ([prompt](prompts/BATCH-N1-backend.md), [report](reports/BATCH-N1-backend-codex.md); 609 filter/window comparisons: occupancy output identical, every variance row = its occupancy row; build 0 errors) → N2 frontend `069c602` ([prompt](prompts/BATCH-N2-frontend.md), [report](reports/BATCH-N2-frontend-codex.md)): review passed, build OK, lint unchanged (22). Test-server check by the developer passed (variance = occupancy for every flat). **Deployed 2026-12-14** (backup `2026-12-14-1511`; backend `5cff7ca`, frontend `069c602`; no migration; counts and files identical). Client reply: follow-up item 8, send now |
| R3-08 | **O** | **Client message (2026-12-18):** email reminders too frequent; asked which tasks send emails and for configurable frequency and start. Today: Pending maintenance digest daily; AMC expiry from 30 days, **one email per contract daily**; lease expiry from 7 days, one email per tenant daily; send time drifts with restarts ([ISSUES.md → R3-08](ISSUES.md#r3-08--email-reminders-too-frequent-reminder-settings-batch-o)) | Backend + Frontend | Medium | **Designed** (client answers + developer 2026-12-19): one short summary email per module per user (count + link, no item list); admin-only settings with two audiences (Admins / Other users), per reminder: enabled, start days, repeat every N days; defaults Maintenance every 2 days, AMC and Lease start 30 days, weekly (lease start was 7); fixed send time 09:00 IST, hourly check. **Schema-only migration** (new `ReminderSettings` table, no seed rows): approval needed before release | **O1 backend: done, self-review passed** (Claude-built; [report](reports/BATCH-O1-backend.md); migration `AddReminderSettings` = AddColumn + CreateTable + CreateIndex only; local counts unchanged; build 0 errors) → **O2 frontend: done, self-review passed** ([report](reports/BATCH-O2-frontend.md); Settings → Email Reminders tab; build OK, lint unchanged 22; fix `9ad18cf`: tab was rejected by `SettingsPage` `VALID_TABS`, found on the test server). Developer screen check on the test server passed. **Deployed 2026-12-19** (backup `2026-12-19-1659`; backend `d055924`, frontend `9954d76`; migration `AddReminderSettings` only; files and row counts unchanged apart from the migration row, the new empty table and one reminder log). Client reply: follow-up item 9, send now |

---

## Work order (easiest / fastest first)

| Order | Batch | Issues | Size | Why this position |
|---|---|---|---|---|
| 1 | Batch 1 | **P-01** page reset | Small — 2 frontend files | Tiny change, client feels it daily |
| 1 | Batch 1 | **P-05** stuck flats | Small — backend logic + one-time data repair | Blocks real work on prod (can't re-let flat 502) |
| 2 | Batch 2 | **P-04** occupancy filter + received income | Medium — 1 backend service + report page | Self-contained, no infra changes |
| 3 | Batch 3 | **P-02** bulk delete | Medium/large — 5 modules, backend + table selection UI | Repetitive but touches many screens |
| 4 | Batch 4 | **P-03** zip attachments | Largest — upload flow, zip handling, security, Nginx limits | Most moving parts + server config change |

Each batch = spec → build → review → deploy (with backup) → client reply.

---

## Open items / pending actions

> **2026-12-19 (after the Batch O release):** production = backend `d055924` (later `roy` commits are docs only) and frontend `9954d76` (= `roy`). Nothing built is waiting for release. Follow-ups:
> - Client checks Settings → Email Reminders on `ardh.co.in` (asked in reply item 9). The developer has no production login; screens were checked on the test site before release.
> - Upload `ardh-backup-2026-12-19-1659.tar.gz` to the cloud; keep server + PC + cloud copies until the client confirms.
> - Send client reply follow-up item 9 (`CLIENT_REPLIES_ROUND3.txt`).
> - Test server (`panel.tribecajetscommandcenter.com`) seemed to deploy right after a push: confirm whether autodeploy is on there (production stays off).
> - Side note from R3-08 analysis: the API accepts `Pending` as a maintenance status from users, although the enum comment says only the job sets it. Not changed; decide later.

> **2026-12-02:** Production runs on Dokploy (moved 2026-12-01; Batches A–G live; data verified table by table). `DEPLOYMENT_SAFETY.md`, `AGENTS.md` (both repos) and the frontend `docs/DEPLOY.md` rewritten for Dokploy. Remaining:
> 1. ~~Client enters SMTP~~ **done 2026-12-02**: client admin saved the settings; Test connection and a test email both succeeded.
> 2. **Nightly backups** (cron for `deploy/dokploy/backup.sh` + off-server copy; client asked about Cloudflare R2, no reply yet). Until then, back up by hand before every deploy. **Take a fresh manual backup soon:** as of 2026-12-05, 27 new bulk files, 2 new documents and all DB changes since 2026-12-01 are in no backup.
> 8. **Missing files (2026-12-05 audit):** 3 AMC contract PDFs (Rosh Elevators, Manne Power Solutions, Gravity Solutions) lost on 2026-10-02 (R-01, before the fix). Client asked to re-upload them; waiting. 38 September bulk-upload history files are also gone (records intact). Details: [deployment log](../../vps/production_deployment_log.md), 2026-12-05 entry.
> 3. Close port 3000 in the firewall (the panel has a domain now).
> 4. **S-01 / S-02** (secrets in the API log).
> 5. Keep the backups (PC, cloud, Hostinger snapshot) until the client confirms everything works.
> 7. ~~Test server back to dummy data~~ **done 2026-12-03**: test server wiped and seeded with dummy data (admin `admin@techreion.com`), the production copy and its restore archive deleted from it. The one-off scripts were removed from the repo afterwards.
> 6. ~~Old-VPS files~~ removed 2026-12-02 (developer approved): `deploy/backup-db.sh`, `deploy/restore-db.sh`, `deploy/nginx-ardh-api.conf.example`, `vps/ardh-vps-current-state.md`, `vps/coolify*.md` (still in git history).

- [x] Run the P-05 / P-03 diagnostics on prod (read-only, 3 rounds) and record results in ISSUES.md.
- [x] **Client replies** for P-01…P-05 sent ([CLIENT_REPLIES.txt](CLIENT_REPLIES.txt)); client responded that everything looks good (by 2026-11-30).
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
- [x] Merge `roy` → `main` (done by the developer; backend `main` @ `b04c2fd`, frontend `main` = `cc46078`).
- [x] **Combined release — DONE 2026-11-26 (UTC):** DB backup + verify, files backup + counts, frontend + Nginx config backups, off-server copy (checksums match), Nginx zip-route block, backend deploy + R-01 file copy-in, frontend deploy, checks — [deployment log](../../vps/production_deployment_log.md).
- [x] **Client staff confirmed on the live site** (by 2026-11-30) (developer has no prod login): page memory, occupancy flat filter + received columns, bulk delete (try Cancel first), Settings → Bulk upload attachments, zip picker in Bulk Upload, old attachments open.
- [ ] **Keep the release backups** (`/root/backups/2026-11-26-2134/` and `/root/backups/2026-11-26-2255/` on the VPS, `C:\Users\ROY\Desktop\works\ardh-prod-backups\` on the PC) until the client says otherwise.
- [x] ~~**Set up a read-only GitHub deploy key on the VPS**~~ — not needed: Dokploy reads the private repos through its GitHub App (access limited to the two ARDH repos) (repo is private; it was made public briefly for this release's pull) — see `DEPLOYMENT_SAFETY.md` §3.6.
- [x] Batch 4 frontend fix-up `19282cf` (Bulk Upload dialog design in dark/light) — review PASSED.
- [x] Batch 4 frontend fix-up 2 `14ebfce` (zip card: click anywhere, hover, drag-and-drop) — review PASSED (11/11 + suite).
- [x] Follow-up frontend-only deploy of both fix-ups — DONE 2026-11-26 22:55 UTC (`14ebfce`; site backup `/root/backups/2026-11-26-2255/`).
- [x] Cleanup phase + fix-later Batches A–D — done 2026-12-01 (see "Cleanup + fix-later round").
- [x] ~~Install Codex CLI~~ — not needed; the developer uses the Codex VS Code extension.

## Cleanup + fix-later round (done 2026-12-01, not deployed)

All items below are finished, reviewed and pushed to `roy` in both repos. Nothing from this round is in production yet.

**Next release checklist:** superseded. Batches A–G were deployed with the Dokploy move on 2026-12-01; future releases follow `DEPLOYMENT_SAFETY.md` §3.

**Screens to check after release (developer/client):** occupancy loading placeholder (10 columns); Bulk Upload buttons in dark mode + "1 file"; owner details search; delete with right/wrong admin password; My Profile + change picture; logout tooltip + dialog; dashboard / building / maintenance stat cards.

Remaining lint in frontend: 22 (react-hooks style rules `set-state-in-effect`, `exhaustive-deps`, `incompatible-library`) — left on purpose.

Files removed:

- ~~Backend: `POSTMAN_AND_FRONTEND_CHANGES.md`, `permanent_delete_warnings.json`, `masterData/`~~ — **removed 2026-11-30** (checked unused).
- ~~Frontend: `permanent_delete_warnings.json` (root copy)~~ — **removed 2026-11-30** (`e793a57`; app uses `src/data/` copy, README fixed).

**Fix later** (approved 2026-11-30) — batches, in order:
- **Batch A** (quick UI): occupancy skeleton columns, "Choose zip" dark mode + "1 files", owner properties search box — **Done, code review passed** (frontend `aa6494a`, pushed to `roy`; prompt: [prompts/BATCH-A-frontend.md](prompts/BATCH-A-frontend.md), [Codex report](reports/BATCH-A-frontend-codex.md)). Build OK, lint 43 (was 44), touched files clean. No AI visual test (developer/client check visuals). Not deployed yet.
- **Batch B** (security) — **Done, code review passed** (backend `8ae14fd`, frontend `e8ddb9c`, both pushed to `roy`; Codex reports [backend](reports/BATCH-B-backend-codex.md), [frontend](reports/BATCH-B-frontend-codex.md); Codex harness 104/104 HTTP + 22/22 service checks; builds OK; move-out delete has no UI caller, so the new check breaks nothing). Not deployed yet. Scope: admin password only in the `X-Admin-Password` header for all 13 single deletes (12 + tenant move-out, which currently has **no password check at all** — found 2026-11-30); already-deleted records can't be deleted again (11 services). Prompts: [backend](prompts/BATCH-B-backend.md), [frontend](prompts/BATCH-B-frontend.md). Deploy order later: **frontend first**, then backend (old backend also reads the header).
- **Batch C** (maintenance) — **Done, code review passed** (backend `2cc7149`, pushed to `roy`; [Codex report](reports/BATCH-C-backend-codex.md): profile JSON identical 28/28 fields + 2/2 payloads, all 3 AutoMapper advisories gone, `dotnet list package --vulnerable` clean). Not deployed yet. Scope: **remove** AutoMapper instead of upgrading (used for 1 mapping, 2 call sites; newer versions changed licence). Replace with a hand-written `User → UserProfileResponse` mapper; profile JSON must stay identical. Prompt: [prompts/BATCH-C-backend.md](prompts/BATCH-C-backend.md).
- **Batch D** (frontend tidy-up) — **Done, code review passed** (frontend, pushed to `roy`; [Codex report](reports/BATCH-D-frontend-codex.md); lint 43 → 22, `<path-to-image>` build warning gone). Not deployed yet. Scope: real issues (hook after early return in `DashboardStat`, nested button in `Logout`, unused CSS class with `<path-to-image>`, Node globals for `vite.config.js`) + unused imports/props. Lint 43 → ~22; the 22 remaining React-hooks style warnings are left on purpose (rewriting working logic, no visible gain). Prompt: [prompts/BATCH-D-frontend.md](prompts/BATCH-D-frontend.md).

Original notes (all resolved by Batches A–D):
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
| 2026-12-19 | **Batch O released to production:** backup `2026-12-19-1659` verified + off-server copy (checksums match); backend `d055924` (migration `AddReminderSettings` only), then frontend `9954d76`; health OK; files 49/95/86 unchanged; row counts unchanged except migrations +1, new `reminder_settings` (0), `email_reminder_logs` +1. Production docs: repos are `TECHREION/*`, autodeploy off. Send client reply item 9. |
| 2026-12-19 | **Batch O2 done** (R3-08 frontend): admin-only Settings → Email Reminders tab (send time, Admins / Other users, per-reminder on/off, start days, repeat days, Reset to defaults); `CommonInput` shows nested field errors. Build OK, lint 22 unchanged. **Batch O complete, not deployed.** Client reply follow-up item 9. |
| 2026-12-19 | **No Codex from now on:** Claude builds, self-reviews, commits and pushes `roy` (workflow, AGENTS.md in both repos updated). **Batch O1 done** (R3-08 backend): `reminder_settings` table + `settings.ReminderSendTime` (schema-only migration, approval needed before release), admin-only `GET/PUT /api/settings/reminders`, reminder job hourly with one summary email per module per user, lease in-app notice 30 days. [Report](reports/BATCH-O1-backend.md). |
| 2026-12-19 | **R3-08 / Batch O designed** (client message 2026-12-18: email reminders too frequent). Analysis: 3 reminder emails, all from `ReminderBackgroundService`, AMC and lease one email per item daily. Client answers: AMC and lease start 30 days, weekly; maintenance every 2 days. Design: summary email per module, admin-only settings for Admins / Other users, fixed send time 09:00 IST, new `ReminderSettings` table (schema-only). Split: O1 backend, O2 frontend. |
| 2026-12-14 | **Batch N released to production:** backup `2026-12-14-1511` verified + off-server copy (checksums match); backend `5cff7ca` then frontend `069c602`; no migration; health OK; row and file counts identical before/after. Send client reply item 8. |
| 2026-12-14 | **Client feedback on Round 3:** all good except the variance report, which should show one row per flat for the selected dates, not one per month. Batch N designed (R3-07); N1 backend prompt written. N1 done, review passed (not deployed): variance rows built from the occupancy rows, month fields and `monthLabel` sort removed, export one row per flat. N2 frontend prompt written. N2 done (`069c602`), review passed. Batch N complete on `roy`, not deployed; client reply follow-up item 8. |
| 2026-12-14 | **Round 3 released to production** (logged as 2026-12-13 UTC): backup `2026-12-13-2059` verified + off-server copy (checksums match); read-only pre-check clean; backend `cbe6933` (migration `AddApartmentLeaseStartDate` only) then frontend `b5602b6`; health OK; row counts and file counts identical before/after. Client to check screens. |
| 2026-12-14 | **R3-B1 fixed** (not deployed): Reports > Income Tenant column (blank in production) now shows the tenant whose lease covered the flat on the payment date; Reports tenant sort uses the same rule. Backend `ff950fa`, frontend `b5602b6`. Client reply item 7. |
| 2026-12-14 | **Batch M2 done — Round 3 build complete** (not deployed): backend `ee6dfb4` sorting on Owners, Vendors, Equipment, Maintenance, AMC, Users, Reports + exports; frontend `2536f5a` headers on those screens, browser sorting for owner properties and charge history. All Round 3 batches H–M done on `roy`; client replies 1–6 in CLIENT_REPLIES_ROUND3.txt. Next: test-server check, then one production release (backup first; J migration). Open: R3-B1. |
| 2026-12-14 | **Batch M1 done** (not deployed): backend `006dba4` sortBy/sortDir on 7 lists + exports (no sort = identical output, proven); frontend `6f43a2c` clickable headers (opt-in DataTable), URL-kept sort, export follows sort, mobile sort control. Client reply item 6. M2 next. |
| 2026-12-14 | **Batch L done** (not deployed): backend `5dae411` monthly variance API sharing the occupancy timeline (occupancy output proven identical); frontend `e4a9b8d` "Variance (monthly)" tab on Occupancy Reports with shared filters. Client reply item 5. |
| 2026-12-14 | **Batch K done** (not deployed): K1 `8c9450d` editable dated Rent/Maintenance/Water ranges (no overlaps, gaps allowed, one open range, admin-password delete, activity log, ChargeHistory bulk upload; no migration); K2 `7ceab74` occupancy expected/vacancy rent from the flat's dated rent (days/received unchanged, proven); K3 `50b5246` frontend editable Charge History tab + bulk upload button. Client reply item 4. |
| 2026-12-14 | **Batch J done** (not deployed): backend `7c60a71` optional ARDH lease start on apartments (migration `AddApartmentLeaseStartDate` = one nullable date column, nothing else), export + bulk template column, income blocked before it (create; update only on date/flat change), occupancy ignores earlier days. Frontend `38de967` form field (always sent), details label, add-income date min. Reviews passed; flats without a lease start give identical occupancy results. Client reply item 3. |
| 2026-12-14 | **Batch I done** (not deployed): backend `60bbe9a` water tankers report API (list, summary, XLSX with totals row; whole To day; Expenses access); frontend `4a11e53` Finance > Water Tanker Report page (building + dates, 3 tiles, table + cards, View link, export). Reviews passed, builds OK, lint unchanged (22). Client reply item 2. |
| 2026-12-14 | **Batch H done** (not deployed): backend `9684195` Variance (Expected Occupied − Received) replaces Other Received in rows, summary and export; export columns reordered; API docs updated. Frontend `abef445` (H2): column order, "Received in bank", Variance column/tile/card (red shortfall, green surplus). Reviews passed, builds OK, lint unchanged (22). Client reply started in CLIENT_REPLIES_ROUND3.txt. |
| 2026-12-13 | Batch H question corrected: the client asked for variance = **Expected Occupied** − Received in bank; "replace col index" read as swapping the two columns (both kept). ISSUES.md and CLIENT_QUESTIONS_ROUND3.txt updated. |
| 2026-12-09 | **Round 3 client message analyzed** (five change requests, not bugs): R3-01…R3-06 planned as Batches H–M, least work first (H occupancy columns, I water tankers report, J apartment lease start, K dated charges, L variance report, M column sorting). Found: `ApartmentChargeHistory` exists but is auto-dated, view-only and not used by the occupancy report; no list API supports sorting. Client questions with recommendations in [CLIENT_QUESTIONS_ROUND3.txt](CLIENT_QUESTIONS_ROUND3.txt). Next: client answers. |
| 2026-12-05 | **Missing-file audit** of the 2026-12-01 backup: 41 of 175 file links missing (3 AMC contract PDFs + 38 September bulk-upload history files), all lost on 2026-10-02 before R-01. The 2026-12-01 check had missed the contracts; deployment log corrected. Production volumes verified (49 / 76 / 83 files). Client asked to re-upload the 3 PDFs. |
| 2026-12-03 | Wipe/seed run on the test server (`srv2026468`): production copy replaced by dummy data, `/root/ardh-restore` deleted. `test-wipe.sh`, `test-seed.sh`, `test-seed.sql` removed from the repo (one-off; still in git history at `dadc7e2`). |
| 2026-12-03 | **Test-server dummy data**: `deploy/dokploy/test-wipe.sh` (drops `ArdhDb`, empties upload folders; refuses on `api.ardh.co.in`, asks for the host) and `test-seed.sh` + `test-seed.sql` (empty DB only: admin `admin@techreion.com` + 3 role logins `@example.com`, 2 buildings, 10 flats, 8 tenants, vendors, equipment, AMC, maintenance, ~6 months income/expenses, 37 dummy PDF attachments). Manual only, nothing runs on deploy. Tested locally: wipe, seed, sign-in for all roles, list screens, dashboard, occupancy report, all 37 PDFs served and valid (qpdf), both production guards. Production not touched. |
| 2026-12-01 | **Batch F1** (backend, R2-03/04): list validation and canonical spelling for Add/Edit and all bulk modules; bulk upload runs the full validators; strict enum, date and required-cell parsing; valid-values template sheets. Review passed: lists checked against the frontend independently (all match), quick actions use separate endpoints (strict edit hits only full Edit forms), no schema/entity/reminder changes, build OK. **Fix in review:** the income duplicate change was reverted. The prompt was wrong: income already blocks the same flat + type + amount within a month, which is stricter than the proposed same-day rule. Not deployed. |
| 2026-12-01 | **Batch D** (frontend `31b102f`): `DashboardStat` hook order, single logout button (Base UI `render`), unused `.transition-screen-bg` removed (build warning gone), Node globals for config files, unused imports/props. Lint 43 → 22. Code review passed. **All fix-later batches done.** |
| 2026-12-01 | **Batch C** (backend `2cc7149`): AutoMapper removed; hand-written `User → UserProfileResponse` mapper, profile JSON verified identical; NU1903 advisories gone, no vulnerable packages. Code review passed. |
| 2026-11-30 | **Batch B** (backend `8ae14fd`, frontend `e8ddb9c`): single-delete admin password only in `X-Admin-Password` header (13 endpoints, `?password=` rejected); tenant move-out delete now checks the password (had none); already-deleted records can't be deleted again (11 services). Code review passed. Deploy frontend first. |
| 2026-11-30 | **Batch A** (frontend `aa6494a`): occupancy skeleton uses table column count; "1 file" wording; "Choose zip"/"Browse Files" visible in dark mode; owner properties search works. Code review passed. New rules: Codex never commits/pushes (Claude does, `roy` only); no AI visual testing — developer/client check screens. |
| 2026-11-30 | **Cleanup (files)**: removed unused backend `POSTMAN_AND_FRONTEND_CHANGES.md`, `permanent_delete_warnings.json`, `masterData/WebSchemas.xlsx`; frontend root `permanent_delete_warnings.json` (`e793a57`). Each checked for references first; builds pass. Next: "fix later" items. |
| 2026-11-30 | Client replies sent; **client confirmed everything looks good**. Release backups kept until the client says otherwise. Codex CLI not needed (VS Code extension used). |
| 2026-11-30 | **Dokploy prep** (prod untouched): compose made Dokploy-ready (no container names/ports, api healthcheck, SQL Server pinned to 2022-CU28, CORS via env); Dokploy scripts in `deploy/dokploy/` (backup, restore-db, restore-files, test-create-admin); [DOKPLOY.md](../../DOKPLOY.md) (test deployment with dummy data) and [DOKPLOY_PROD_CHECKLIST.md](../../DOKPLOY_PROD_CHECKLIST.md) (everything required before prod moves). Local rehearsal passed. Next: deploy to a separate test Dokploy. |
| 2026-11-27 | Frontend follow-up deployed (`14ebfce`): Bulk Upload dialog readable in dark mode; zip card works like the Excel dropzone (click, hover, drag-and-drop). Client message finalized (short, no account details). |
| 2026-11-27 | **Released to production** (backend `b04c2fd`, frontend `cc46078`): backups verified (DB, files 49/74/52, frontend, Nginx, off-server copy), Nginx zip-route block, 1 migration applied, R-01 volumes + file copy-in, all checks passed. Client replies for P-01…P-05 finalized. |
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
| 2026-11-26 | Tracker created. Local env set up. P-01 … P-05 analyzed against the code; decisions for P-02/P-03/P-04 agreed. |
| 2026-11-26 | Work order agreed (easiest first, 4 batches). Client-reply file added. Prod diagnostic script added (`sql/prod-diagnostics.sql`). |
