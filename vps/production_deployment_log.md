# Production Deployment Log

Tracks every deployment to the **live production backend** (`ardh-api` / `ardh-db` containers on the VPS, `200.234.37.191`, serving `api.ardh.co.in`). This is separate from the Coolify test deployment (`dev-api.ardh.co.in`) — see `coolify_backend_setup.md` for that.

Purpose: so the *next* deployment has full context without having to reconstruct it from memory or chat history — what was deployed, what backup exists to roll back to, whether anything was changed directly in the DB outside of code/migrations, and how it was verified.

## Process for every deployment

> **The authoritative procedure is now [`../DEPLOYMENT_SAFETY.md`](../DEPLOYMENT_SAFETY.md) §3** (adds DB backup verification, uploaded-files backup + counts, frontend site backup and an off-server copy). The steps below are the original short version, kept for history.

1. **Before touching anything:** take a fresh backup on the VPS and record it here immediately (even before the deploy itself), so it's on record even if the deploy goes wrong:
   ```bash
   DATE=$(date +%Y-%m-%d)
   mkdir -p backups
   N=1
   while [ -f "backups/ArdhDb-${DATE}-${N}.bak" ]; do N=$((N+1)); done
   FILE="ArdhDb-${DATE}-${N}.bak"
   docker exec ardh-db bash -c "/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -C -Q \"BACKUP DATABASE ArdhDb TO DISK = N'/var/opt/mssql/backup/${FILE}' WITH FORMAT, INIT\""
   docker cp ardh-db:/var/opt/mssql/backup/${FILE} backups/${FILE}
   ```
2. Push the reviewed code to `deploy:main` (or whichever remote/branch the VPS tracks).
3. On the VPS: `cd /root/ARDH-Backend && git pull` — **confirm it says `Fast-forward` or shows a real diff, not an error.** (See the 2026-09-22 entry below for what happens if you skip this check.)
4. `docker compose build api && docker compose up -d api`
5. `docker logs -f ardh-api` — confirm clean startup, no leftover errors, migrations apply if expected.
6. Verify: `docker ps` (container fresh/healthy), `curl https://api.ardh.co.in/healthz`, and at least one authenticated smoke-test request against a route that changed.
7. Fill in the rest of the entry below.

## Entry template

```
### YYYY-MM-DD — <short description>
- **Backup taken:** `ArdhDb-YYYY-MM-DD-N.bak` (on VPS at `~/backups/`) — VERIFYONLY result: <valid / …>
- **Files backed up:** `/root/backups/<STAMP>/files-*` — counts image <n> / document <n> / bulk-upload <n> (before = after: <yes/no>)
- **Frontend site backup:** `/root/backups/<STAMP>/frontend-site.tar.gz`
- **Off-server copy:** <where on the developer's machine>
- **Nginx change:** added `location /api/upload/attachments-zip` (client_max_body_size 520m; client_body/proxy_read/proxy_send timeouts 300s; same proxy headers) to **both** `/etc/nginx/sites-available/ardh-frontend` (above `location /api/`) and `ardh-api` (above `location /`). Inserted by a guarded python3 script; `diff` vs backup = only the 15 added lines in each; `nginx -t` OK. Rest of both configs (25m limit elsewhere, Certbot SSL blocks) unchanged. Reloaded (`systemctl reload nginx`, no downtime) → `active`; `https://ardh.co.in/` 200, `/api/dashboard/stats` 401 (API reachable, auth-gated), `api.ardh.co.in/healthz` Healthy.
- **Commits deployed:** `<short-sha>..<short-sha>` on `main`
- **Migrations applied:** <list, or "none pending">
- **Backend checks:** `api.ardh.co.in/healthz` Healthy; an existing `/document/...` and `/image/...` file → 200 from the live address; new `GET /api/upload/attachments-zip/limits` via ardh.co.in → 401 without login (route live, auth-gated).
- **Manual DB changes (outside of code/migrations):** <describe with row counts, or "none">
- **Verification:** <what was actually checked>
- **Issues encountered:** <none, or describe + how it was resolved>
```

---

## Entries (newest first)

### 2026-12-19 (UTC) — Release: Batch O (R3-08, email reminder settings + summary emails) — **DONE (client to check the Email Reminders tab)**
- **Backup taken:** `/root/ardh-backups/2026-12-19-1659/` via `deploy/dokploy/backup.sh`: `BACKUP ... WITH CHECKSUM`, `RESTORE VERIFYONLY` valid ("Backup complete and verified").
- **Files backed up:** image 49 / document 95 / bulk-upload 86 (container = backup).
- **Off-server copy:** `ardh-backup-2026-12-19-1659.tar.gz` (8 MB) → `C:\Users\ROY\Desktop\works\ardh-prod-backups\`. SHA256 `98facbeadf89e9033f565bace71bd49e4ae9766509a9ceaea89b8e2ebddbcb59`, identical on server and PC. The first `scp` timed out (short network drop on the PC); the retry worked. Cloud copy: developer to add.
- **Counts before (read-only):** all 23 tables saved to `/root/ardh-backups/2026-12-19-1659/rowcounts-before.txt`. The first attempt failed with a quoting error (`"="` read as an identifier); SELECT only, nothing ran. Retried with `CHAR(61)`.
- **Commits deployed** (manual deploy in `dokploy.ardh.co.in` from `TECHREION/*` `main`, autodeploy off): backend `d055924` (O1 `2dbffe3` + docs), frontend `9954d76` (O2 `c896ea1`, tab fix `9ad18cf`, label fix `9954d76`). Backend deployed and verified first, then frontend.
- **Migrations applied:** `20261219141509_AddReminderSettings` only: new table `reminder_settings` + nullable column `settings.ReminderSendTime` (`time(0)`). Schema only, additive, no seed rows. Approved by the developer 2026-12-19.
- **Backend checks:** new `api` container healthy; `db` untouched ("Up 2 weeks", healthy); log shows only `Applying migration '20261219141509_AddReminderSettings'`; first reminder scan started 17:17:24 and completed 17:17:26 with no errors and no "skipped" line (SMTP working); file counts after = before (49 / 95 / 86); `api.ardh.co.in/healthz` Healthy.
- **Data check after (read-only, `diff` before/after):** only `__EFMigrationsHistory` 35 → 36, new `reminder_settings` = 0, `email_reminder_logs` 35 → 36 (one summary email sent by the first scan). Every other table identical.
- **Manual DB changes:** none.
- **Verification:** screens checked by the developer on the test server before release (tab opens, defaults, save and reload, untick greys out the fields). The developer has no production login, so the **client** checks the Email Reminders tab on production (client reply follow-up item 9).
- **Note:** deployed at about 22:47 IST, after the 09:00 send time, so the first summary emails went out right after the deploy. From now on they go once a day after 09:00 IST, following the repeat settings.
- **Issues encountered:** none in the release itself. (Before release, the test server showed the tab would not open; fixed in `9ad18cf`.)
- **Keep:** `/root/ardh-backups/2026-12-19-1659/` and the `.tar.gz` (server + PC + cloud) until the client confirms.

### 2026-12-14 (UTC) — Release: Batch N (R3-07, variance report one row per flat) — **DONE (client to check the Variance tab)**
- **Backup taken:** `/root/ardh-backups/2026-12-14-1511/` via `deploy/dokploy/backup.sh` — `BACKUP ... WITH CHECKSUM`, `RESTORE VERIFYONLY`: valid ("Backup complete and verified").
- **Files backed up:** image 49 / document 95 / bulk-upload 86 (container = backup).
- **Off-server copy:** `ardh-backup-2026-12-14-1511.tar.gz` (8 MB) → `C:\Users\ROY\Desktop\works\ardh-prod-backups\`; SHA256 `94548fb3f4cfa64b0c81bc616dcfd564f9799edde7af8051076a691bcfbeda8e` identical on server and PC. Cloud copy: developer to add.
- **Counts before (read-only):** apartments 19, income 434, expenses 821, tenants 50, charge history 73, migrations 35. (First attempt used two wrong table names and failed with "Invalid object name"; SELECT only, nothing ran.)
- **Commits deployed** (Dokploy manual deploy, auto-deploy off): backend `5cff7ca` (contains N1 `6b07a81`; later commits docs only); frontend `069c602` (N2). Backend deployed and verified first, frontend straight after (old frontend's `sortBy=monthLabel` is rejected by the new backend).
- **Migrations applied:** none (no migration changes since `cbe6933`).
- **Backend checks:** `api` restarted and healthy; `db` untouched ("Up 12 days", healthy); no migration lines in the log; `api.ardh.co.in/healthz` Healthy (DB check Healthy); file counts after = before (49 / 95 / 86).
- **Data check after (read-only):** apartments 19, income 434, expenses 821, tenants 50, charge history 73, migrations 35 — all identical. Existing attachment link 200; `ardh.co.in` 200.
- **Manual DB changes:** none.
- **Verification:** screens checked by the developer on the test server before release (variance rows = occupancy rows for every flat). Client checks the Variance tab on production (client reply follow-up item 8).
- **Issues encountered:** none.
- **Keep:** `/root/ardh-backups/2026-12-14-1511/` and the `.tar.gz` (server + PC + cloud) until the client confirms.

### 2026-12-13 (UTC) — Release: Round 3 (Batches H–M + R3-B1) — **DONE (backend verified; client to check screens)**
- **Backup taken:** `/root/ardh-backups/2026-12-13-2059/` via `deploy/dokploy/backup.sh` — `BACKUP ... WITH CHECKSUM`, `RESTORE VERIFYONLY`: valid ("Backup complete and verified").
- **Files backed up:** counts image 49 / document 95 / bulk-upload 86 (container = backup).
- **Off-server copy:** `ardh-backup-2026-12-13-2059.tar.gz` (8 MB) → `C:\Users\ROY\Desktop\works\ardh-prod-backups\`; SHA256 `840303f9e6df866622312f7f7f3ae38fc5d90c66216483a1ec72914a761092ff` identical on server and PC. Cloud copy: developer to add.
- **Read-only pre-check** (`docs/tracking/sql/prod-precheck-round3.sql`, SELECT only; grep confirmed no write statements; temp copies removed from server and container afterwards): no overlapping / doubled-open / reversed charge-history ranges. Counts before: apartments 19, income 434, expenses 821, tenants 50, charge history 73, migrations 34.
- **Commits deployed** (Dokploy manual deploy from the techreion repo, auto-deploy off): backend `cbe6933` (code identical to `roy` `22c4c59`, which only adds the pre-check SQL); frontend `b5602b6`. Backend deployed and verified first, then frontend.
- **Migrations applied:** `20261213184857_AddApartmentLeaseStartDate` only (one nullable `date` column `apartments.lease_start_date`; schema only, approved 2026-12-14).
- **Backend checks:** `api` restarted and healthy; `db` container untouched ("Up 12 days", healthy); `api.ardh.co.in/healthz` Healthy (DB check Healthy); file counts after = before (49 / 95 / 86).
- **Data check after (read-only):** apartments 19, income 434, expenses 821, tenants 50, charge history 73 — all identical to before; migrations 35 (+1 expected); flats with lease start 0 (new empty column).
- **Manual DB changes (outside of code/migrations):** none.
- **Verification:** server-side checks above. The developer has no production login, so the **client checks the changed screens** (list in `docs/tracking/CLIENT_REPLIES_ROUND3.txt`).
- **Issues encountered:** removing the pre-check script inside the db container needed `docker exec -u root` (file copied in as root); resolved, both temp copies confirmed gone. No other issues.
- **Keep:** `/root/ardh-backups/2026-12-13-2059/` and the `.tar.gz` (server + PC + cloud) until the client confirms Round 3 works.

### 2026-12-05 — Missing-file audit (3 contract PDFs reported missing; no deploy) — **DONE, client asked to re-upload**
- **Trigger:** developer found `https://api.ardh.co.in/document/62c3fbc4-42c9-4697-8c32-8ace0a436b8c.pdf` returns 404 (Manne Power Solutions contract).
- **Method:** `ardh-backup-2026-12-01-1430.tar.gz` restored into a throwaway local SQL Server 2022-CU28 container (removed afterwards). Every text column in every table scanned for file links: 175 links in 8 columns (`amc_contracts.document_link` 3, `buildings.ImageUrl` 1, `bulk_uploads.original_file_url` / `processed_file_url` 47 + 47, `income_records.attachment_url` 71, `settings.Fav` / `Icon` 1 + 1, `users.AvatarUrl` 4). All other file-like columns (expense, maintenance, tenant, equipment attachments; `bulk_uploads.attachments_zip_url`) are empty in every row. Each link matched by folder + file name against the 179 files in the backup; 0 empty or corrupt files.
- **Missing (41):**
  - 3 AMC contract PDFs: Rosh Elevators (`00000`, row `a0a8c49c…`, 2026-09-10, `4d5c6d3c-13fa-4bb8-a8e1-853a63a3d381.pdf`), Manne Power Solutions (`1111`, row `395fdc7f…`, 2026-09-10, `62c3fbc4-42c9-4697-8c32-8ace0a436b8c.pdf`), Gravity Solutions (`55555`, row `dec5bbc6…`, 2026-09-28, `cd0358c3-b0b7-472a-8458-ce3589667305.pdf`).
  - 38 bulk-upload history files: original + processed `.xlsx` for 19 uploads, 2026-09-07 → 2026-09-23 (apartments 10, expenses 4, income 3, tenants 2). Imported records are intact; only the history downloads are broken.
- **Present:** 70 income PDFs, 4 avatars, building image, favicon/icon, all 28 bulk uploads from 2026-10-21 on (56 files).
- **External link (not checked):** income record `c98ef1e8…` (₹45,000, paid 2026-09-05) points to a Google Drive file.
- **Unreferenced files in the backup (46):** 4 PDFs in `document` (2026-11-20/24) and 42 files in `image` from August (uploads before `document`/`bulk-upload` existed, 2026-08-22). None is a missing contract.
- **Cause:** commit `58e973e` (2026-08-22) moved documents and bulk uploads to new folders `/app/document` and `/app/bulk-upload` without adding volumes in `docker-compose.yml`; the 2026-10-02 deploy (`b33309a`) recreated the container and wiped them. Fixed by R-01 (`c45c36f`, 2026-11-26).
- **Recovery:** not possible from backups. Hostinger snapshots (2026-11-22, 2026-11-29) are after 2026-10-02. Client asked on 2026-12-05 to re-upload the 3 contract PDFs.
- **Production check (read-only, 2026-12-05):** all 4 volumes exist; API mounts `/app/image`, `/app/document`, `/app/bulk-upload` on `ardh-backend-skaei8_{api-uploads,api-documents,api-bulk-uploads}`. Counts 49 / 76 / 83 (backup 49 / 74 / 56: new uploads since the move, none missing). These new files and all DB changes since 2026-12-01 are in no backup yet.
- **Note:** SSH warned "remote host identification has changed" (expected after the 2026-12-01 reinstall). New ED25519 fingerprint `SHA256:PMemA5KtWDnpOJoZtpCN+PVzbsQGv2x3bUTD7jWI+0g`.
- **Manual DB changes:** none.

### 2026-12-02 (UTC) — SMTP set up by the client — **DONE**
- A client admin entered the SMTP settings in Settings → Email (SMTP) (Hostinger, port 465, SSL). "Test connection" succeeded, and "Send test email to myself" delivered. Email (password-reset codes, reminders) works again on production. The first save attempt confused the client (fields typed but not saved; Test connection checks saved values); see the UX note in STATUS.
- **Manual DB changes by us:** none (the client saved the settings through the app).

### 2026-12-02 (UTC) — Login failed after the move ("The requested resource was not found") — **FIXED**
- **Reported by:** client admin on WhatsApp, after the move.
- **Cause:** the frontend build argument was `VITE_API_BASE_URL=https://api.ardh.co.in` (given in the move instructions). The frontend calls paths like `/auth/sign-in` relative to that base, but every backend route starts with `/api/`, so requests went to `api.ardh.co.in/auth/sign-in` → 404. Checked live: `POST /auth/sign-in` → 404, `POST /api/auth/sign-in` → 400 (correct route). The post-move check only confirmed the bundle contained the domain, not the full base path. No data affected.
- **Fix:** build argument → `VITE_API_BASE_URL=https://api.ardh.co.in/api`, redeploy the frontend only. Docs corrected (`DEPLOYMENT_SAFETY.md`, frontend `docs/DEPLOY.md`, `AGENTS.md`). Applied with a frontend Rebuild. Checked live: the bundle contains `https://api.ardh.co.in/api` (no bare base left); `POST /api/auth/sign-in` → 400 for an empty body (route reached); CORS preflight from `https://ardh.co.in` → 204 with `Access-Control-Allow-Origin: https://ardh.co.in` and credentials allowed. No one's account was used for testing; the client retries the login.
- **Manual DB changes:** none.

### 2026-12-01 (UTC) — Move production to Dokploy (VPS wiped and reinstalled) — **DONE (all 23 tables verified identical to the backup except the expected +1 migration row; client to enter SMTP)**
- **Backup used:** `ardh-backup-2026-12-01-1430.tar.gz` (sha256 `c58009140aea57a92b612fde3a65f4317120235495044f7890f6dde522e2ea03`), restore proven on the test Dokploy server the same day. Copies on the developer PC and in the cloud. The developer confirmed the 14:30 backup is final: the client knew about the work and no one used the app afterwards. Automatic jobs (recurring maintenance and notifications) may have added entries after 14:30; they are not in the backup.
- **Code to deploy:** backend `main` @ `95e29a4`, frontend `main` @ `aab4c75` (both identical to `roy`: Batches A–G). New migration on first start: `20261201154131_AddSmtpSettings` (7 `AddColumn` on `settings`, approved), already run on the restored copy on the test server.
- **Reinstall:** Hostinger OS change to the "Ubuntu 24.04 with Dokploy" template on `srv1903336` (IP `200.234.37.191`). Hostinger's own server snapshot (2026-11-29) is kept by Hostinger as an extra fallback.
- **Dokploy:** v0.31.7, panel at `https://dokploy.ardh.co.in` (DNS A record added; `dev` and `dev-api` A records removed). **Daily Docker Cleanup switched off** (it prunes stopped containers). Traefik `readTimeout: 600s` on `web` and `websecure` (bulk-upload zips). GitHub App `Dokploy-Techreion`, access limited to `ARDH-Backend` and `ardh-frontend`.
- **Backend:** compose service `ardh-backend-skaei8`, repo `ARDH-Backend` `main`, `./docker-compose.yml`, **Autodeploy off**. Env: `MSSQL_SA_PASSWORD` and `IDENTITY_KEY` reused from the backup `.env`, plus `BASE_URL`, `CORS_ORIGIN_1/2`; no `MAIL_*` or `ADMIN_PANEL_PASSWORD`. Domain `api.ardh.co.in` → `api:8080`, Let's Encrypt. Volumes: `ardh-backend-skaei8_{mssql-data,api-uploads,api-documents,api-bulk-uploads}`.
- **First deploy:** empty `ArdhDb`, 34 migrations, 0 users. A reboot was done (Ubuntu asked for one) while the database was still empty; all containers came back by themselves.
- **Restore:** `deploy/dokploy/restore-db.sh` (backup valid, restored; on restart the API applied `20261201154131_AddSmtpSettings` only). Checked: 34 migrations, 4 users, income 413 / expenses 406 / maintenance 175 / tenants 19 / apartments 19 (active), settings row intact with empty SMTP. `restore-files.sh`: 49 / 74 / 56 (container counts equal). Public check: two income PDFs and the building image return 200 from `api.ardh.co.in`.
- **Frontend:** application `ardh-frontend-nbyohf`, repo `ardh-frontend` `main`, Dockerfile build (context `.`), build arg `VITE_API_BASE_URL=https://api.ardh.co.in`, **Autodeploy off**. Domains `ardh.co.in` and `www.ardh.co.in` → port 80, Let's Encrypt. Live bundle confirmed to call `https://api.ardh.co.in`.
- **Checks:** `ardh.co.in`, `www.ardh.co.in`, `api.ardh.co.in/healthz` (Healthy), `dokploy.ardh.co.in`: all 200 with valid certificates.
- **Pending:** developer login and screen checks; admin enters SMTP in Settings → Email (SMTP) (values in the backup `.env`); tell the client. After the move: nightly backup job + off-server copy, firewall (close port 3000 now that the panel has a domain), rewrite `DEPLOYMENT_SAFETY.md` for Dokploy, S-01/S-02 fixes.
- **Manual DB changes:** none (restore only).

### 2026-12-01 14:30 (UTC) — Full backup before the Dokploy move (no deploy) — **DONE**
- **Why:** first step of moving production to Dokploy (back up → test the backup on the test Dokploy server → set up the VPS again). Nothing was deployed or changed on the server.
- **Backup folder:** `/root/backups/2026-12-01-1430/`, packed as `/root/backups/ardh-backup-2026-12-01-1430.tar.gz` (13 MB, sha256 `c58009140aea57a92b612fde3a65f4317120235495044f7890f6dde522e2ea03`).
- **Contents:** `ArdhDb-2026-12-01-1430.bak` (14 MB, `CHECKSUM` + `RESTORE VERIFYONLY` "valid"); `files-image` 49, `files-document` 74, `files-bulk-upload` 56 (container counts = backup counts); `config/` (`.env` as `env`, `docker-compose.yml`, `backup-db.sh`, `restore-db.sh`, `server-commit.txt` = `b04c2fd`, `server-local-edits.diff`, Nginx `ardh-api` + `ardh-frontend`, `ssh/authorized_keys`); `frontend-site.tar.gz`; `MANIFEST.txt`.
- **Off-server copy:** `C:\Users\ROY\Desktop\works\ardh-prod-backups\ardh-backup-2026-12-01-1430.tar.gz`, checksum matches; unpacked in `...\extracted\2026-12-01-1430\`. Second copy elsewhere: developer to do.
- **Checked on the PC:** every file opens as a real PDF/image/XLSX (0 bad, 0 empty); all 9 `.env` keys have values; the `.bak` was restored into local SQL Server 2022 as a temporary database: 33 migrations (latest `20261126200820_AddBulkAttachmentLimits`), `DBCC CHECKDB` clean, data present (606 expenses, 415 income, 175 maintenance, 20 tenants, 19 apartments, 4 users). The temporary database was then dropped.
- **File links:** ~~all 125 links in the database whose files should exist are in the backup; 36 bulk-upload history files (18 uploads) missing; nothing to recover.~~ **Corrected 2026-12-05:** this check skipped `amc_contracts.document_link` and miscounted the bulk uploads. The full audit (see the 2026-12-05 entry) found **41 missing links**: 3 AMC contract PDFs and 38 bulk-upload history files (19 uploads, 7–23 Sep 2026), all lost **on production itself** when the container was recreated on 2026-10-02, before R-01 put `/app/document` and `/app/bulk-upload` on volumes. The backup matched production; the move lost nothing.
- **Note:** `STAMP=$(date …)` came out empty once (copy-paste glitch), so the `.bak` was first written as `ArdhDb-.bak` and then moved into the folder. Inside `ardh-db`, `/var/opt/mssql/backup/ArdhDb-.bak` remains (harmless).
- **Manual DB changes:** none.
- **Restore test on the test Dokploy server** (`srv2026468`, `179.236.239.65`, compose `ardh-backend-lz3b0q`, API `api.ardh.techreion.com`, code `main` @ `c113223`), same day: archive checksum matched; `deploy/dokploy/restore-db.sh` restored the `.bak` (valid, no migrations pending, API healthy); `restore-files.sh` copied 49 / 74 / 56 files (container counts equal). Test SMTP uses dummy credentials, so no email can be sent. One admin's password was reset **on the test copy only**, through the app's forgot-password flow (OTP read from the test API log); login works. Screen counts match the backup's active records (income 413, expenses 406, maintenance 175, tenants 19, apartments 19), Deleted History correct, income PDF attachments open. **Restore proven end to end.** Production was not touched.

### 2026-11-26 22:55 (UTC) — Frontend-only follow-up: Bulk Upload dialog design + zip dropzone — **DONE**
- **Why:** after the release the developer reviewed the Bulk Upload dialog in dark mode (the ARDH team uses dark mode): tab and template-notice colours were hard to read, "Choose zip" had no visible border, and the zip card did not behave like the Excel dropzone. Fixed in `19282cf` (theme colours) and `14ebfce` (zip card: click anywhere, hover, drag-and-drop, keyboard). Both reviewed and browser-tested (Batch 4 suite 38/38 + 7/7, zip card 11/11).
- **Backup taken:** `/root/backups/2026-11-26-2255/frontend-site.tar.gz` (6.3 MB) — the live site before this deploy.
- **Commits deployed:** frontend `cc46078..14ebfce` on `main` (pushed + merged by the developer), `npm run deploy` from a clean checkout of `14ebfce` → "Deployment Complete".
- **Backend / DB / Nginx:** not touched.
- **Verification:** live `index.html` loads `assets/index-DBN7B5Li.js`; new `BulkUploadDialog` chunk 200; SPA routes 200; `api.ardh.co.in/healthz` Healthy.
- **Manual DB changes:** none.
- **Issues encountered:** none.

### 2026-11-26 (UTC) — Release: Batches 1–4 (P-01…P-05, R-01) — **DONE**
_Run step by step by the developer on the VPS, guided and checked by Claude. Times are server time (UTC)._
- **Backup folder:** `/root/backups/2026-11-26-2134/` (STAMP = `2026-11-26-2134`)
- **Pre-checks (21:34):** `ardh-api` up 5 weeks, `ardh-db` up 5 weeks (healthy); Coolify containers also running (separate stack — not touched). Disk `/` 96 G, 89 G free. Server repo `/root/ARDH-Backend` on `main` @ `e7c1fc7`. **Uncommitted local edits on the server:** `deploy/backup-db.sh`, `deploy/restore-db.sh` — not changed by this release, so `git pull` will not conflict; left exactly as they are.
- **Backup taken:** `ArdhDb-2026-11-26-2134.bak` (14 MB, 1658 pages, `WITH CHECKSUM`) — VERIFYONLY: **"The backup set on file 1 is valid."** Copies: inside `ardh-db` at `/var/opt/mssql/backup/` and on the host at `/root/backups/2026-11-26-2134/`.
- **Files backed up:** `/root/backups/2026-11-26-2134/files-image` (4.39 MB), `files-document` (532 kB), `files-bulk-upload` (1.08 MB) — counts container = backup: image **49**, document **74**, bulk-upload **52** (same as the 2026-11-27 R-01 check; nothing uploaded since).
- **Frontend site backup:** `/root/backups/2026-11-26-2134/frontend-site.tar.gz` (6.3 MB, contents of `/var/www/ardh-frontend`)
- **Nginx configs backup:** `nginx-ardh-api.conf` (1.5 K), `nginx-ardh-frontend.conf` (1.3 K) in the backup folder. `sites-enabled` = symlinks to `/etc/nginx/sites-available/`: `ardh-api`, `ardh-frontend`, `default`, `dev-api`, `dev-frontend` (the two `dev-*` sites are the Coolify test stack — not touched).
- **Off-server copy:** developer PC `C:\Users\ROY\Desktop\works\ardh-prod-backups\2026-11-26-2134\` (outside both git repos) via `scp -r` from Command Prompt — counts 49 / 74 / 52, `.bak` 13,692,928 bytes (sha256 `8f5eff9e…2a8e3d`), `frontend-site.tar.gz` sha256 `fea4c88a…1b67c0`.
- **Code pulled:** `git pull` on the VPS → **Fast-forward** `e7c1fc7..b04c2fd` (97 files); server's local edits to `deploy/backup-db.sh` / `deploy/restore-db.sh` kept. Repo is private, so the pull needed GitHub access: the repo was made public for the pull and set back to private right after (no secrets in the repo; it does contain client/server details — set up a read-only deploy key before the next release).
- **Image built:** `docker compose build api` → `ardh-backend-api:latest` built OK (old container kept running during the build).
- **Backend switched + R-01 file copy-in:** `docker compose up -d api` (ardh-db not recreated, stayed Healthy; new volumes `ardh-backend_api-documents` and `ardh-backend_api-bulk-uploads` created), then immediately `docker cp` of `files-document` (532 kB) and `files-bulk-upload` (1.08 MB) from the backup into the new volumes. Counts after: image **49**, document **74**, bulk-upload **52** (= before). Mounts: `/app/image <- ardh-backend_api-uploads`, `/app/document <- ardh-backend_api-documents`, `/app/bulk-upload <- ardh-backend_api-bulk-uploads`.
- **Commits deployed:** backend `e7c1fc7..b04c2fd` on `main` (= `roy` @ `19dcb66`); frontend `cc46078` (= `main`) deployed with `npm run deploy` (deploy.bat: build → scp → wipe `/var/www/ardh-frontend` → extract → chown) — "Deployment Complete"; live `index.html` now loads `assets/index-uu5HvlHy.js` (200), the new bulk-upload chunk contains the zip picker, SPA routes return 200.
- **Migrations applied:** exactly one — `20261126200820_AddBulkAttachmentLimits` (log: `Applying migration ...` once; `__EFMigrationsHistory` count 33, latest = that migration). No errors in the startup log (only the usual "Failed to determine the https port" notice).
- **Manual DB changes (outside of code/migrations):** none (hard rule — see `DEPLOYMENT_SAFETY.md`)
- **Verification:** infra/API level on prod (above): health, migration, mounts + counts, existing document/image links 200, new routes live, new frontend bundle served. **Live click-through on ardh.co.in was not done by the developer** (no production login — all prod accounts belong to the client); the UI was verified locally on the same commits (regression 8/8 suites, see `docs/tracking/reports/REGRESSION-pre-release.md`). Client staff to confirm on the live site.
- **Issues encountered (all resolved, no impact on the live site):**
  1. `scp` command first run in Windows Command Prompt with Git Bash paths (`/c/...`) → "No such file or directory"; re-run with `C:/...` paths. §3.5 now uses one archive + checksum.
  2. `git pull` asked for GitHub credentials (repo is private). Repo was made public for the pull, then private again. **Before the next release, add a read-only deploy key on the VPS** so the repo never needs to be public.
  3. `docker compose build api 2>&1 | tail -15` showed no output for a few minutes (tail waits for the end) — it was building normally.
- **Rollback reference (if ever needed):** backend `git checkout e7c1fc7 && docker compose build api && docker compose up -d api` (the DB migration only added columns, safe to leave), DB `ArdhDb-2026-11-26-2134.bak`, frontend `frontend-site.tar.gz`, Nginx `nginx-ardh-*.conf` — all in `/root/backups/2026-11-26-2134/` and on the developer PC. See `DEPLOYMENT_SAFETY.md` §4.
- **Backups to keep** until the client confirms everything works: `/root/backups/2026-11-26-2134/` (VPS) and `C:\Users\ROY\Desktop\works\ardh-prod-backups\2026-11-26-2134\` (PC). The old `ardh-api` container's files were not lost — they were copied into the new volumes.


### 2026-10-02 — Dashboard range-filter endpoints
- **Backup taken:** `ArdhDb-2026-10-02-1.bak`
- **Commits deployed:** `250ae67..e7c1fc7` on `main` (fast-forward, clean)
- **Changed:** Removed `monthlyIncome`/`monthlyExpense` from `GET /api/dashboard/stats`; added `GET /api/dashboard/income-stat` and `expense-stat`; added `startDate`/`endDate` range params to `occupancy` and `expense-breakdown`. Postman collection updated to match.
- **Migrations applied:** None — this change has no schema impact.
- **Manual DB changes:** None.
- **Verification:** `docker ps` showed `ardh-api` freshly started and healthy; `ardh-db` untouched (9-day uptime, unaffected); `/healthz` → `Healthy`; `GET /api/dashboard/stats` → `401` (confirms route live and auth-gated, not a 404). Full authenticated click-through on the live site was **not** done — only infra-level verification.
- **Issues encountered:** None this time. (See below for the prior attempt's issue, which this deploy's clean `git pull` output confirms is now resolved.)

### (date unknown — between 2026-09-22 and 2026-10-02) — Date-only column fix, seed/bootstrap removal, and SAR fix actually reached prod
- **What:** Commit `250ae67` on `main` (the base for the 2026-10-02 deploy above) already contained: the `FixDateOnlyColumns` EF migration (converts `AmcContract.StartDate/EndDate`, `Equipment.InstallDate/WarrantyExpiryDate`, `ExpenseRecord.ExpenseDate`, `IncomeRecord.PaymentDate`, `MaintenanceRequest.ScheduledDate/StartDate/LastCompletedDate` from `datetime2` to `date`), the `MaintenanceRequestService.cs` fix (`DateTime.UtcNow` → `DateTime.UtcNow.Date` for `LastCompletedDate`), and the full removal of all seed/bootstrap/admin-default code.
- **Migrations applied:** `FixDateOnlyColumns` (confirmed already applied as of the 2026-10-02 check — `git pull`/EF log showed "No migrations were applied, the database is already up to date" for this migration, meaning it ran successfully at some point before that check).
- **Note:** This conversation's record of *how* this deploy actually succeeded is incomplete — the 2026-09-22 attempt below failed (ran stale code), and the next time this was checked (2026-10-02), `main` was already at `250ae67` with the migration applied. The gap was resolved outside what's visible here. **If you need the exact steps/timing, check shell history on the VPS or ask whoever ran it.**

### 2026-09-22 — Prod deploy attempt #1 — **FAILED, ran stale code** (cautionary entry, keep for reference)
- **Backup taken:** `ArdhDb-2026-09-22-1.bak`
- **Manual DB changes:** Fixed historical "SAR" currency text directly in prod data (pre-existing rows written before the SAR→INR code fix): `UPDATE` on `activities.Description` (31 rows), `notifications.Detail` (31 rows), `deleted_history.EntityTitle` (13 rows) — replaced literal `' SAR'` substring with `' INR'`. Verified 0 remaining via preview query before and after. This data fix is independent of the code deploy and was **not** affected by the failure below.
- **What went wrong:** `git pull` on the VPS **aborted** with `error: Your local changes to the following files would be overwritten by merge: deploy/reset-db.sh` — the working tree was never actually updated. `docker compose build && up` then ran anyway, rebuilding the **same old code** from the stale working tree. This was only caught by noticing the startup log still contained the old `SeedSettings()` / `EXISTS (SELECT 1 FROM settings)` query pattern, which had already been deleted from source.
- **Lesson:** Always confirm `git pull` actually says `Fast-forward` (or shows a real file diff) before rebuilding — a failed/aborted pull followed by `docker compose build` will silently rebuild stale code with no error at the build step. Check the startup log for something recognizable from the commit you expect to be live, not just "no errors."
- **Resolution:** Not resolved within this conversation at the time — see the entry above; it was working again by 2026-10-02.

### 2026-09-18 — Initial Coolify test-subdomain deployment
- See `coolify_backend_setup.md` for full detail (separate stack: `dev-api.ardh.co.in`, isolated containers, does not affect prod `ardh-api`/`ardh-db`).
