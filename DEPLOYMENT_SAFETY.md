# ARDH — Production Safety & Deployment Rules

**Read this before doing anything that touches production** (the VPS `200.234.37.191`, `ardh.co.in`, `api.ardh.co.in`, the `ardh-api` / `ardh-db` containers, or their volumes). These rules apply to every person and every AI agent (Claude, Codex, or any other).

The production database and uploaded files belong to the client. They are irreplaceable. When in doubt: **stop and ask the developer.**

> **Planned move to Dokploy (not done yet).** Production still runs on the VPS described below, and everything in this file applies to it. Since 2026-11-30 `docker-compose.yml` on the `roy` branch is set up for Dokploy (no `127.0.0.1:8080` port for Nginx, no fixed container names) — **do not deploy it to this VPS**; it would take the API offline. Releases to this VPS must keep the old compose file (from `main` / before the Dokploy commit) until the move. The Dokploy test setup is in [DOKPLOY.md](DOKPLOY.md); every step required before production moves is in [DOKPLOY_PROD_CHECKLIST.md](DOKPLOY_PROD_CHECKLIST.md).

---

## 1. Hard rules — never break these

1. **Never change production data.** No `UPDATE` / `INSERT` / `DELETE` / `MERGE` / `TRUNCATE` / `DROP` against the prod database, no "data repair" scripts, no correcting records on the client's behalf. Read-only `SELECT` diagnostics are allowed. If a problem needs a code fix, fix the code; if not, explain to the client what happened — they correct their own data in the app.
2. **Never delete or overwrite client files.** Uploaded files live in the API container under `/app/image`, `/app/document`, `/app/bulk-upload`. Never remove them, never recreate the API container without first copying them out (see §3).
3. **Never destroy Docker volumes or containers' data.** Forbidden on the VPS: `docker compose down -v`, `docker volume rm`, `docker volume prune`, `docker system prune --volumes` (or `-a --volumes`), removing `ardh-db`, deleting anything under `/var/opt/mssql` or `/var/lib/docker/volumes`.
4. **Never run database reset/restore scripts on prod** (`deploy/restore-db.sh`, any `reset-db` script) unless the developer explicitly asks for a restore after a failed deploy.
5. **No backup, no deploy.** A fresh, verified database backup **and** a copy of all uploaded files must exist before any deployment step (§3).
6. **Migrations must be schema-only and approved.** EF migrations run automatically on API start. A migration may add/alter structure; any migration that rewrites existing rows needs explicit developer approval first. Never run `dotnet ef database update` against prod by hand.
7. **Deploy only reviewed, committed code** from the agreed branch. On the VPS, `git pull` must report **Fast-forward** (or a real diff) — a failed pull followed by a rebuild silently redeploys stale code (happened on 2026-09-22).
8. **Never commit backups or client data to git** (`backups/`, `*.bak`, file archives, DB exports). Keep them on the VPS backup folder and the developer's machine only.
9. **Log every deployment** in [`vps/production_deployment_log.md`](vps/production_deployment_log.md) — backup file names, commits, migrations, verification, issues.

---

## 2. Production layout (what lives where)

| Thing | Where | Persistent? |
|---|---|---|
| Database `ArdhDb` | `ardh-db` container, volume `mssql-data` → `/var/opt/mssql` | ✅ volume |
| Uploaded images | `ardh-api:/app/image`, volume `ardh-backend_api-uploads` | ✅ volume |
| Uploaded documents (attachments) | `ardh-api:/app/document`, volume `ardh-backend_api-documents` | ✅ volume (since the 2026-11-26 release; R-01) |
| Bulk-upload Excel files (+ attachment zips) | `ardh-api:/app/bulk-upload`, volume `ardh-backend_api-bulk-uploads` | ✅ volume (since the 2026-11-26 release; R-01) |
| Frontend static site | `/var/www/ardh-frontend` (served by host Nginx) | host folder — the deploy script **replaces it entirely** |
| Backend code + compose | `/root/ARDH-Backend` | git working tree |
| Secrets | `/root/ARDH-Backend/.env` (server only, never committed) | host file |
| Nginx sites | `/etc/nginx/sites-available/{ardh-frontend,ardh-api}` (symlinked in `sites-enabled`; `dev-*` = Coolify test stack, don't touch). Both have the `location /api/upload/attachments-zip` block (520m, 300 s) above the general proxy block; everything else 25m | host files |
| Backups | `/root/backups/<STAMP>/` on the VPS + a copy on the developer PC in `C:\Users\ROY\Desktop\works\ardh-prod-backups\` | host folders |
| Server-side local edits | `deploy/backup-db.sh`, `deploy/restore-db.sh` are modified on the VPS (uncommitted) — keep them; `git pull` works as long as a release doesn't change those files | git working tree |
| Other containers on the VPS | `coolify*` and the Coolify test app containers — separate stack, never touch | — |

Anything inside a container that is **not** on a volume is deleted whenever the container is recreated (`docker compose up -d` after a build).

---

## 3. Mandatory release procedure

Run on the VPS from `/root/ARDH-Backend` unless stated otherwise. Record every backup name in the deployment log **before** continuing.

### 3.1 Before touching anything
```bash
STAMP=$(date +%Y-%m-%d-%H%M)
mkdir -p /root/backups/$STAMP && cd /root/ARDH-Backend
docker ps --format '{{.Names}} {{.Status}}'          # ardh-api and ardh-db up
```

### 3.2 Database backup (+ verify)
```bash
docker exec ardh-db bash -c "mkdir -p /var/opt/mssql/backup && /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -C -Q \"BACKUP DATABASE ArdhDb TO DISK = N'/var/opt/mssql/backup/ArdhDb-$STAMP.bak' WITH FORMAT, INIT, CHECKSUM\""
docker exec ardh-db bash -c "/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -C -Q \"RESTORE VERIFYONLY FROM DISK = N'/var/opt/mssql/backup/ArdhDb-$STAMP.bak' WITH CHECKSUM\""
docker cp ardh-db:/var/opt/mssql/backup/ArdhDb-$STAMP.bak /root/backups/$STAMP/
ls -lh /root/backups/$STAMP/
```
`RESTORE VERIFYONLY` must say "The backup set on file 1 is valid." — otherwise stop.

### 3.3 Uploaded files backup (+ counts)
```bash
for d in image document bulk-upload; do docker cp ardh-api:/app/$d /root/backups/$STAMP/files-$d; done
docker exec ardh-api sh -c 'for d in image document bulk-upload; do printf "%s: " $d; ls /app/$d | wc -l; done'
for d in image document bulk-upload; do printf "%s: " $d; ls /root/backups/$STAMP/files-$d | wc -l; done
```
The two sets of counts must match. Write them in the deployment log.

### 3.4 Frontend backup
```bash
tar -czf /root/backups/$STAMP/frontend-site.tar.gz -C /var/www/ardh-frontend .
```

### 3.5 Off-server copy (one archive, checked by checksum)
On the VPS — pack the whole backup folder into one file and print its checksum:
```bash
tar -czf /root/backups/$STAMP.tar.gz -C /root/backups $STAMP && sha256sum /root/backups/$STAMP.tar.gz
```
On the developer's machine (Git Bash; in Windows Command Prompt use `C:/...` paths instead of `/c/...`), into a folder **outside the git repos** (we use `C:\Users\ROY\Desktop\works\ardh-prod-backups\`):
```bash
scp root@200.234.37.191:/root/backups/<STAMP>.tar.gz /c/Users/ROY/Desktop/works/ardh-prod-backups/
sha256sum /c/Users/ROY/Desktop/works/ardh-prod-backups/<STAMP>.tar.gz     # must equal the VPS checksum
```
Keep it until the release has been verified and the client has confirmed things work.
(2026-11-26 release: the folder was copied with `scp -r` file by file — it works but is slow and noisy; use the single archive from now on.)

### 3.6 Backend deploy
The GitHub repo is **private**: the VPS needs read access to pull. Use a **read-only deploy key** (GitHub → repo Settings → Deploy keys, "Allow write access" unticked; key at `/root/.ssh/ardh_backend_deploy`, remote set to the SSH URL). Never make the repo public for a deploy — it contains client and server details. (Not set up yet as of 2026-11-26.)
```bash
cd /root/ARDH-Backend && git pull            # must say Fast-forward
docker compose build api && docker compose up -d api
```
If `build` fails (e.g. a temporary NuGet network error), the live container is still running — just re-run the build. Never run `up -d` after a failed build.

If the release adds new volumes for files (R-01), copy the files into them right away (until then existing document links return 404 — have the command ready):
```bash
for d in document bulk-upload; do docker cp /root/backups/$STAMP/files-$d/. ardh-api:/app/$d/; done
docker exec ardh-api sh -c 'for d in image document bulk-upload; do printf "%s: " $d; ls /app/$d | wc -l; done'   # must equal §3.3
docker inspect ardh-api --format '{{range .Mounts}}{{.Destination}} <- {{.Name}}{{"\n"}}{{end}}'
```
Then:
```bash
docker logs --tail 200 ardh-api              # clean start; only the expected migrations applied
curl -s https://api.ardh.co.in/healthz       # Healthy
```

### 3.7 Frontend deploy (developer's machine, in `ardh-frontend`, on the reviewed commit)
`npm run deploy` (Windows) or `npm run deploy:mac`. Then hard-refresh https://ardh.co.in.

### 3.8 Verify, then log
- Open a few existing attachment links (`https://api.ardh.co.in/document/...`) → they must download.
- Smoke-test each changed feature on the live site.
- Fill in the deployment log entry; keep the backups.

---

## 4. Rollback (only if the release is broken)

- **Backend code:** `cd /root/ARDH-Backend && git checkout <previous sha> && docker compose build api && docker compose up -d api` — then re-check file counts (§3.6) and copy files back from `/root/backups/<STAMP>/files-*` if anything is missing.
- **Frontend:** `rm -rf /var/www/ardh-frontend/* && tar -xzf /root/backups/<STAMP>/frontend-site.tar.gz -C /var/www/ardh-frontend && chown -R www-data:www-data /var/www/ardh-frontend`.
- **Database restore:** only if the deploy damaged the database, and **only with explicit developer approval** — restoring discards everything written since the backup.

---

## 5. Read-only diagnostics on prod

Allowed: `SELECT` queries, `docker ps`, `docker logs`, `docker inspect`, `ls`/`du`, `curl` of public URLs. When running a SQL script, open it first and confirm it contains only `SELECT` / `PRINT` / `SET NOCOUNT`. Clean up any temp files you copy to the server (`/tmp`, container `/tmp` — the DB container needs `docker exec -u root` to delete root-owned files).

Related: [`docs/tracking/PLAN.md`](docs/tracking/PLAN.md) (current release plan), [`vps/production_deployment_log.md`](vps/production_deployment_log.md) (history).
