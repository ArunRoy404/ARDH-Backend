# ARDH — Batch Plan

Companion to [STATUS.md](STATUS.md) (status board) and [ISSUES.md](ISSUES.md) (analysis). Each batch has its own Codex-ready spec in [specs/](specs/).

_Created: 2026-11-26_

---

## Ground rules (apply to every batch)

1. **Code only — never touch production data.** On prod we only deploy reviewed code, take DB backups, restore one if a deploy fails, and run read-only checks. Any EF migration must be schema-only; a migration that rewrites existing rows needs explicit approval first.
2. **Branch:** all work on `roy` in both repos. Each batch = one or more commits on `roy`, then a PR `roy → main`.
3. **Flow per batch:** spec → Codex builds on `roy` → Claude reviews the diff against the spec + tests locally (backend `run.bat`, frontend `npm run dev`, local DB) → Codex fixes review findings → batch marked "Ready".
   **Deployment (decided 2026-11-27): ONE combined release after ALL 4 batches are done** — then merge → backup → deploy backend + frontend → verify → log → client replies. Batches are not deployed individually.
4. **No surprise scope.** Codex changes only what the spec lists. Anything else it thinks should change goes in its summary, not the diff.
5. **One repo at a time.** Within a batch: backend Codex run → Claude review (+ fixes) → confirmed working → only then the frontend Codex run → review. Never both repos in parallel.
6. **Who does what:** Claude (this session) writes specs/prompts, reviews and commits/merges; Codex (VS Code, one session per repo) implements and writes a report file to `docs/tracking/reports/`. Claude says each time whether to start a **new** Codex session or continue the same one.
7. **No automated tests exist** in either repo, so every spec lists manual verification steps that the reviewer runs.

## Production baseline (verified 2026-11-26)

| | Live | Repo |
|---|---|---|
| Frontend (ardh.co.in) | Built from `roy` @ `ea89899` (files dated 2026-10-06 04:38 UTC) | `roy` HEAD = `ea89899` → **nothing undeployed** |
| Backend (api.ardh.co.in) | `main` @ `e7c1fc7` (deployed 2026-10-02) | `roy` = `main` + 1 docs-only commit |

So each deploy ships only that batch's changes.

---

## Batch overview (easiest / fastest first)

| Batch | Issues | Repos | Size | DB migration | Server config change |
|---|---|---|---|---|---|
| **1** | P-01 page reset; P-05 preventive occupancy fix + permanent-delete audit trail | Frontend + Backend | Small | None | None |
| **2** | P-04 occupancy report: flat filter + received income | Backend + Frontend | Medium | None | None |
| **3** | P-02 bulk delete (Income, Expenses, Maintenance, Equipment, AMC) | Backend + Frontend | Medium/Large | None | None |
| **4** | P-03 zip attachments for bulk upload | Backend + Frontend + Nginx | Large | None expected | Nginx `client_max_body_size` for one route |

### Batch 1 — quick wins
- **P-01:** stop the list resetting to page 1 when returning from details (fix in `useUrlFilters` + `CommonSearch`).
- **P-05 (preventive):** a back-dated/past lease must never take a flat's current-tenant slot; when the current tenant leaves, recalculate the slot from the remaining leases; restoring a deleted tenant re-takes a free slot.
- **P-05 (traceability):** permanent delete writes an activity ("who permanently deleted what, when") — promised in the client reply.
- Spec: [specs/BATCH-1.md](specs/BATCH-1.md)

### Batch 2 — occupancy report
- Backend: `apartmentId` filter on list/summary/export; per-flat `ReceivedRent` (type Rent) and `OtherReceived` (Maintenance, WaterCharge, Others); status Paid/Partial; `PaymentDate` in range; not deleted; security deposit excluded. Totals in summary; columns in export.
- Frontend: flat select (depends on building) in the report filter; two new columns; two new summary stats.
- Spec: to be written after Batch 1 ships.

### Batch 3 — bulk delete
- Backend: `POST /api/<module>/bulk-delete` for the 5 modules, body `{ ids, password }`, password checked once, max 100 ids, reuse each module's existing delete, partial-success result `{ deleted, failed[] }`.
- Frontend: row checkboxes + select-all on those 5 tables, "Delete selected (N)" bar, one password dialog, result toast.
- Spec: to be written after Batch 2.

### Batch 4 — zip attachments
- Backend: optional zip on bulk upload; match attachment cells to zip entries by file name (case-insensitive, folders ignored); store via existing document storage; local paths / missing files → row error; duplicate names → reject; limits 100 MB zip / 10 MB per file / 1,000 files; allowed types PDF, JPG/JPEG, PNG, WEBP (+ DOC/DOCX, XLS/XLSX); zip-slip protection; raise Kestrel limit for that endpoint only.
- Frontend: zip picker in the bulk upload dialog + updated instructions/template notes.
- Infra: Nginx `client_max_body_size ~110m` for the bulk upload route only.
- Spec: to be written after Batch 3.

---

## Release procedure (one combined release after Batch 4)

**The procedure is defined in [../../DEPLOYMENT_SAFETY.md](../../DEPLOYMENT_SAFETY.md) — follow §3 exactly** (DB backup + verify, uploaded-files backup + counts, frontend site backup, off-server copy, backend deploy, frontend deploy, verify, log). It is the single source of truth for every deployment; this section only lists what is specific to this release.

### Before the release day
1. All 4 batches reviewed and "Ready"; full **local regression** of every batch's acceptance checks together.
2. **Local dress rehearsal with Docker** (Docker is installed on the dev machine): run the current prod compose locally with some test files in `/app/document` and `/app/bulk-upload`, then perform the exact §3.3 → §3.6 steps with the new compose file (new volumes, file copy-in, count check, migration applies). Only proceed to prod when the rehearsal is clean.
3. Push `roy` → `main` in both repos (reviewed commits only).

### Specific to this release
- **R-01:** the new compose file adds volumes `api-documents` and `api-bulk-uploads`. The §3.6 file copy-in step is **mandatory** this time (they start empty). Expected counts on 2026-11-27: document 74, bulk-upload 52, image 49 (re-count on the day).
- **Migration:** exactly one schema-only migration (Batch 4: 3 settings columns + `bulk_uploads.attachments_zip_url`). Check `docker logs` shows it applied once and nothing else.
- **Nginx:** add the `/api/upload/attachments-zip` block (`client_max_body_size 520m`, 300 s timeouts) to **both** site configs — `ardh-api` (api.ardh.co.in) and `ardh-frontend` (ardh.co.in proxies `/api/`). Back up both config files first, `nginx -t`, then `systemctl reload nginx`.
- **Smoke tests on the live site:** list page memory (P-01), occupancy flat filter + received income (P-04), bulk delete: verify the UI only — checkboxes, "N selected" bar and password dialog appear; then **Cancel** (never delete anything on prod) (P-02), zip upload limits visible in Settings (P-03), existing attachment links still download (R-01).
- **Rollback reference:** backend `main` was `e7c1fc7`, frontend live build is `ea89899`.
