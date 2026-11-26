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

Before the release: run a full regression pass on the local app covering all 4 batches together (each batch's acceptance checks again), since they ship at once.

### Before deploying
1. Review passed, local manual verification done, PR merged `roy → main` (backend) — frontend builds from the reviewed `roy`/`main` commit.
2. **Prod DB backup** (on the VPS, per [../../vps/production_deployment_log.md](../../vps/production_deployment_log.md)) — record the file name in the log **before** deploying.

### Backend deploy (if the batch has backend changes)
3. **Copy uploaded files out of the running container (R-01 — do NOT skip):**
   ```bash
   STAMP=$(date +%Y-%m-%d-%H%M); mkdir -p /root/backups/files-$STAMP
   for d in image document bulk-upload; do docker cp ardh-api:/app/$d /root/backups/files-$STAMP/$d; done
   for d in image document bulk-upload; do printf "%s: " $d; ls /root/backups/files-$STAMP/$d | wc -l; done   # must match the container counts
   ```
4. On the VPS: `cd /root/ARDH-Backend && git pull` — must show **Fast-forward**, not an error.
5. `docker compose build api && docker compose up -d api` (the new compose file adds volumes for `document` and `bulk-upload`; they start empty).
6. **Copy the files into the new volumes and verify:**
   ```bash
   for d in document bulk-upload; do docker cp /root/backups/files-$STAMP/$d/. ardh-api:/app/$d/; done
   docker exec ardh-api sh -c 'for d in image document bulk-upload; do printf "%s: " $d; ls /app/$d | wc -l; done'
   docker inspect ardh-api --format '{{range .Mounts}}{{.Destination}} <- {{.Name}}{{"
"}}{{end}}'   # expect 3 mounts
   curl -s -o /dev/null -w "%{http_code}
" <one existing https://api.ardh.co.in/document/... URL>          # expect 200
   ```
7. `docker logs ardh-api` — clean startup; expect the Batch 4 **schema-only** migration (settings + bulk_uploads columns) to apply once.
8. `curl https://api.ardh.co.in/healthz` → Healthy; smoke-test a changed route.

### Frontend deploy (if the batch has frontend changes)
9. From the dev machine, on the reviewed commit: `npm run deploy` (Windows) / `npm run deploy:mac` — builds, uploads, extracts into `/var/www/ardh-frontend`.
10. Hard-refresh ardh.co.in and verify the changed screens.

### After deploying
11. Fill in the deployment-log entry (backup file, commits, verification, issues).
12. Update STATUS.md, then write the client reply (REASON + SOLUTION) in CLIENT_REPLIES.txt.

### Rollback
- Backend: `git checkout <previous sha>` on the VPS → rebuild → up. DB restore from the pre-deploy backup **only** if the deploy damaged the database (not expected — no migrations).
- Frontend: re-run the deploy from the previous commit (`ea89899` = what is live today).
