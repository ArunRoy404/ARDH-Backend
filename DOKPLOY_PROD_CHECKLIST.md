# Moving production to Dokploy — checklist

> **Done 2026-12-01.** Production now runs on Dokploy; how it was done and verified is in [vps/production_deployment_log.md](vps/production_deployment_log.md), and the current rules are in [DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md). This checklist is kept as a record. Still open from Phase F: nightly backup job + off-server copy.

Everything that must be done, in order, before and during the move of the live backend (`api.ardh.co.in`) from the current VPS to Dokploy. **Nothing here has been done yet.** Do not start until the developer says so. The rules in [DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md) apply throughout.

The plan: back up the old server → wipe the KVM and reinstall Ubuntu → install Dokploy → deploy → restore the database and uploaded files.

> **The wipe is one-way.** After it, the backups taken in Phase B are the *only* copy of the client's data, and there is no old server to fall back to. Nothing may be skipped.

---

## Phase A — Before deciding a date

- [ ] **Test deployment passed** on the separate test Dokploy ([DOKPLOY.md §4](DOKPLOY.md#4-what-to-test)): login, every module, uploads, bulk upload with a large zip, redeploy keeps data, backup + restore drill.
- [ ] **Frontend plan ready** for Dokploy and tested against the test API (separate repo). Decide: frontend proxies `/api/` to the API (as today), or calls `https://api.ardh.co.in` directly (CORS is set for `ardh.co.in` / `www.ardh.co.in`).
- [ ] **Dokploy changes reviewed** and on the release branch. Until the move, the Dokploy `docker-compose.yml` is never deployed to the old VPS (it drops the `127.0.0.1:8080` port the old Nginx uses).
- [ ] **Code to deploy decided.** Batch 1–4 is already live (released 2026-11-27). Any migration newer than production's applies automatically on the first start after the restore — it must be schema-only and approved. Confirm nothing unreviewed is on the branch.
- [ ] **Credentials collected** in a password manager, off the server: Hostinger SMTP mailbox (username/password/from), DNS provider login, Hostinger/KVM panel login, GitHub access for Dokploy (the repo is private — connect Dokploy's GitHub app or a read-only deploy key). New `MSSQL_SA_PASSWORD` and `IDENTITY_KEY` can be generated fresh (a new `IDENTITY_KEY` only logs everyone out once).
- [ ] **Client informed** of the maintenance window (site offline from backup until verification — plan 2–3 hours).
- [ ] **DNS TTL lowered** for `api.ardh.co.in` / `ardh.co.in` to 300 s a day before (only matters if the server IP changes).

## Phase B — On the old server, right before the wipe

Stop changes first so the backup is final: put the site in maintenance (stop the frontend, or `docker stop ardh-api`) and tell the client not to use it.

- [ ] **Database backup + verify:**
  ```bash
  STAMP=$(date +%Y-%m-%d-%H%M); mkdir -p /root/backups/$STAMP
  docker exec ardh-db bash -c "mkdir -p /var/opt/mssql/backup && /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -C -Q \"BACKUP DATABASE ArdhDb TO DISK = N'/var/opt/mssql/backup/ArdhDb-$STAMP.bak' WITH FORMAT, INIT, CHECKSUM\""
  docker exec ardh-db bash -c "/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -C -Q \"RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/ArdhDb-$STAMP.bak' WITH CHECKSUM\""
  docker cp ardh-db:/var/opt/mssql/backup/ArdhDb-$STAMP.bak /root/backups/$STAMP/
  ```
  Must say "The backup set on file 1 is valid."
- [ ] **Uploaded files backup + counts** (all three folders; they are on volumes on the old server, but the wipe destroys those volumes, so this copy is the only one):
  ```bash
  for d in image document bulk-upload; do docker cp ardh-api:/app/$d /root/backups/$STAMP/files-$d; done
  docker exec ardh-api sh -c 'for d in image document bulk-upload; do printf "%s: " $d; find /app/$d -type f | wc -l; done'
  for d in image document bulk-upload; do printf "%s: " $d; find /root/backups/$STAMP/files-$d -type f | wc -l; done
  ```
  The two sets of counts must match. Write them down.
- [ ] **Server `.env`** copied: `/root/ARDH-Backend/.env` (reference for the SMTP values).
- [ ] **Off-server copy** as one archive checked by checksum (same as DEPLOYMENT_SAFETY §3.5):
  ```bash
  # on the VPS
  tar -czf /root/backups/$STAMP.tar.gz -C /root/backups $STAMP && sha256sum /root/backups/$STAMP.tar.gz
  # on the developer's machine (Git Bash)
  scp root@200.234.37.191:/root/backups/<STAMP>.tar.gz /c/Users/ROY/Desktop/works/ardh-prod-backups/
  sha256sum /c/Users/ROY/Desktop/works/ardh-prod-backups/<STAMP>.tar.gz   # must equal the VPS checksum
  ```
  Extract it locally and check file counts. Make a **second copy** (another disk or cloud drive).
- [ ] **Restore test on the developer's machine:** restore the `.bak` into a local SQL Server (or the local Docker stack with `deploy/dokploy/restore-db.sh`) and open the app — proves the backup actually works *before* the server is gone.

Only when every box above is ticked:

- [ ] Wipe the KVM / reinstall Ubuntu.

## Phase C — Set up Dokploy

- [ ] Install Dokploy; open ports 22, 80, 443, 3000 (close 3000 or put the dashboard on a domain afterwards).
- [ ] **Traefik upload timeout** — required for bulk-upload zips (up to 500 MB; Traefik v3 default cuts requests at 60 s; the old Nginx allowed 300 s). Add to the `web` and `websecure` entry points in the Traefik config, then restart Traefik:
  ```yaml
  entryPoints:
    websecure:
      transport:
        respondingTimeouts:
          readTimeout: 600s
  ```
- [ ] DNS: `api.ardh.co.in` (and the frontend domains) → server IP.
- [ ] Compose service from GitHub (release branch, `./docker-compose.yml`), **Autodeploy off** (every release needs a backup first).
- [ ] Environment tab: `MSSQL_SA_PASSWORD`, `IDENTITY_KEY`, `BASE_URL=https://api.ardh.co.in`, `CORS_ORIGIN_1=https://ardh.co.in`, `CORS_ORIGIN_2=https://www.ardh.co.in`. SMTP must be entered by an admin in Settings > Email (SMTP) after the move; it no longer comes from environment variables. Keep `IDENTITY_KEY` stable to preserve the encrypted SMTP password.
- [ ] Domains tab: service `api`, host `api.ardh.co.in`, port `8080`, HTTPS, Let's Encrypt.
- [ ] Deploy. `/healthz` → `Healthy` (empty database at this point). **Do not** run `test-create-admin.sh` on production.

## Phase D — Restore the client's data

- [ ] Copy the backup archive to the server and extract it: `scp <STAMP>.tar.gz root@<server>:/root/ardh-restore/` then `tar -xzf /root/ardh-restore/<STAMP>.tar.gz -C /root/ardh-restore`
- [ ] From the repo checkout (`/etc/dokploy/compose/<app-name>/code`):
  ```bash
  bash deploy/dokploy/restore-db.sh /root/ardh-restore/<STAMP>/ArdhDb-<STAMP>.bak
  docker logs -f $(docker ps -qf label=com.docker.compose.service=api)   # clean start; only expected migrations (if any)
  bash deploy/dokploy/restore-files.sh /root/ardh-restore/<STAMP>              # accepts files-image/ etc.
  ```
- [ ] File counts in the containers equal the counts from Phase B.

## Phase E — Verify before reopening

- [ ] `curl -s https://api.ardh.co.in/healthz` → `Healthy`.
- [ ] Log in with an existing account; records look right (spot-check a few buildings, tenants, income).
- [ ] Open existing images and attachment links (`https://api.ardh.co.in/document/...`).
- [ ] Smoke-test the main modules and a bulk upload with a zip.
- [ ] Forgot-password OTP email arrives (SMTP works).
- [ ] Frontend live and talking to the API.
- [ ] Tell the client the site is back.

## Phase F — After the move

- [ ] **First backup on the new server:** `bash deploy/dokploy/backup.sh`, then copy it off the server.
- [ ] **Nightly backup cron** (Dokploy's built-in DB backups don't cover SQL Server in a compose stack). Keep a stable clone of the repo for the script path (Dokploy's checkout is replaced on every deploy):
  ```cron
  0 2 * * * cd /root/ARDH-Backend && bash deploy/dokploy/backup.sh >> /root/ardh-backups/backup.log 2>&1 && find /root/ardh-backups -mindepth 1 -maxdepth 1 -type d -mtime +14 -exec rm -rf {} +
  ```
  Plus a regular off-server copy.
- [ ] Rewrite [DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md) and [AGENTS.md](AGENTS.md) for the Dokploy layout (same hard rules; release = `deploy/dokploy/backup.sh` → Dokploy Deploy → verify; rollback = redeploy previous commit), and remove the old-VPS material (`deploy/backup-db.sh`, `deploy/restore-db.sh`, `deploy/nginx-ardh-api.conf.example`, `vps/ardh-vps-current-state.md`, `vps/coolify*`).
- [ ] Log the move in [vps/production_deployment_log.md](vps/production_deployment_log.md): backup names, file counts, commit, migrations applied, verification.
- [ ] Keep the Phase B backups until the client confirms everything works (keep at least one copy permanently).
