# ARDH — Production Safety & Deployment Rules

**Read this before doing anything that touches production**: the server `200.234.37.191` (`srv1903336`), the Dokploy panel `https://dokploy.ardh.co.in`, the sites `ardh.co.in` / `www.ardh.co.in` / `api.ardh.co.in`, the ARDH containers, or their volumes. These rules apply to every person and every AI agent (Claude, Codex, or any other).

The production database and uploaded files belong to the client. They are irreplaceable. When in doubt: **stop and ask the developer.**

> Production runs on **Dokploy** since 2026-12-01 (the VPS was reinstalled and the data restored from a verified backup; see [`vps/production_deployment_log.md`](vps/production_deployment_log.md)). The old Nginx + `/root/ARDH-Backend` setup no longer exists.

---

## 1. Hard rules — never break these

1. **Never change production data.** No `UPDATE` / `INSERT` / `DELETE` / `MERGE` / `TRUNCATE` / `DROP` against the prod database, no "data repair" scripts, no correcting records on the client's behalf, no password resets. Read-only `SELECT` diagnostics are allowed. If a problem needs a code fix, fix the code; if not, explain to the client what happened — they correct their own data in the app.
2. **Never delete or overwrite client files.** Uploaded files live in the API container under `/app/image`, `/app/document`, `/app/bulk-upload`, on Docker volumes (§2).
3. **Never destroy Docker volumes or containers' data.** Forbidden on the server: `docker compose down -v`, `docker volume rm`, `docker volume prune`, `docker system prune --volumes` (or `-a --volumes`), deleting anything under `/var/lib/docker/volumes`. In Dokploy: never delete the ARDH services, never use any "remove volumes" option, and keep **Daily Docker Cleanup off** (Web Server settings; it prunes stopped containers).
4. **Never run restore or admin-creation scripts on prod** (`deploy/dokploy/restore-db.sh`, `restore-files.sh`, `test-create-admin.sh`) unless the developer explicitly asks for a restore after a failed deploy.
5. **No backup, no deploy.** A fresh, verified backup (database + all uploaded files) **and** an off-server copy must exist before any deployment (§3).
6. **Migrations must be schema-only and approved.** EF migrations run automatically when the API starts. A migration may add/alter structure; any migration that rewrites existing rows needs explicit developer approval first. Never run `dotnet ef database update` against prod by hand.
7. **Deploy only reviewed, committed code** from `main` (the developer merges `roy` → `main`). **Autodeploy stays off** on both services, so a push never deploys by itself.
8. **Never change `IDENTITY_KEY`.** It signs logins **and** encrypts the SMTP password stored in the database. A new key logs everyone out and makes the saved SMTP password unreadable (an admin would have to enter it again).
9. **Never commit backups, secrets or client data to git** (`*.bak`, file archives, DB exports, `.env` values). Keep them on the server's backup folder, the developer's PC and the developer's cloud copy only.
10. **Log every deployment** in [`vps/production_deployment_log.md`](vps/production_deployment_log.md): backup name, commits, migrations, verification, issues.

---

## 2. Production layout (what lives where)

| Thing | Where | Persistent? |
|---|---|---|
| Server | Hostinger KVM 2 `srv1903336`, IP `200.234.37.191`, Ubuntu 24.04 + Dokploy v0.31.7 | Hostinger weekly snapshot |
| Dokploy panel | `https://dokploy.ardh.co.in` (project **ARDH** → environment **production**) | — |
| Backend | Compose service `ardh-backend-skaei8` (repo `TECHREION/ARDH-Backend`, branch `main`, `./docker-compose.yml`, **Autodeploy off**). Containers `ardh-backend-skaei8-db-1`, `ardh-backend-skaei8-api-1` | — |
| Database `ArdhDb` | SQL Server 2022 (pinned CU28) in the db container, volume `ardh-backend-skaei8_mssql-data` → `/var/opt/mssql` | ✅ volume |
| Uploaded images | `/app/image`, volume `ardh-backend-skaei8_api-uploads` | ✅ volume |
| Uploaded documents (attachments) | `/app/document`, volume `ardh-backend-skaei8_api-documents` | ✅ volume |
| Bulk-upload files (+ zips, processed XLSX) | `/app/bulk-upload`, volume `ardh-backend-skaei8_api-bulk-uploads` | ✅ volume |
| Frontend | Application `ardh-frontend-nbyohf` (repo `TECHREION/ARDH-Frontend`, branch `main`, **Autodeploy off**, Dockerfile build, build arg `VITE_API_BASE_URL=https://api.ardh.co.in/api`) | rebuilt on deploy |
| Domains | `api.ardh.co.in` → service `api`, port 8080; `ardh.co.in`, `www.ardh.co.in` → frontend, port 80. All Let's Encrypt via Traefik | — |
| Upload timeout | Traefik `/etc/dokploy/traefik/traefik.yml`: `readTimeout: 600s` on `web` and `websecure` (large bulk-upload zips) | host file |
| Secrets | Dokploy → Backend → **Environment**: `MSSQL_SA_PASSWORD`, `IDENTITY_KEY`, `BASE_URL`, `CORS_ORIGIN_1/2`. Copies in the developer's backup `.env` | Dokploy |
| Email (SMTP) | In the database (`settings` table), entered by an admin in **Settings → Email (SMTP)**; password encrypted with `IDENTITY_KEY`. Not in any env file | ✅ database |
| Delete (admin) password | In the database (`settings.AdminPassword`, hashed) | ✅ database |
| Repo checkout used by Dokploy | `/etc/dokploy/compose/ardh-backend-skaei8/code` — **replaced on every deploy**, don't keep anything there | — |
| Backups | `/root/ardh-backups/<STAMP>/` on the server + off-server copies (developer PC `C:\Users\ROY\Desktop\works\ardh-prod-backups\` and cloud) | host folder |

Anything inside a container that is **not** on a volume is deleted whenever the container is recreated (every deploy).

**Getting code to production:** commit on `roy` (pushed to `origin` = `ArunRoy404/*`), then `git push techreion roy:main` in each repo (fast-forward only, never `--force`), then deploy by hand in the production panel after the backup (§3). Pushing to techreion `main` does not deploy production by itself.

The **test** server is separate: `srv2026468` (`179.236.239.65`), Dokploy panel `panel.tribecajetscommandcenter.com` (project ARDH, environment named "production" but it is the test site; services `ardh-backend-lz3b0q`, `ardh-frontend-xdvu2m`, also from techreion `main`; on 2026-12-19 they deployed right after a push, so autodeploy is probably on there), API `api.ardh.techreion.com`, frontend `ardh.techreion.com`. It holds a copy of production data from 2026-12-01 and must not get working SMTP for long (the client's admins would receive reminder emails from it).

---

## 3. Mandatory release procedure

Server steps run as root over SSH (`ssh root@200.234.37.191`), one step at a time, checking each output before the next.

### 3.1 Backup (+ verify)
```bash
cd /etc/dokploy/compose/ardh-backend-skaei8/code
bash deploy/dokploy/backup.sh            # → /root/ardh-backups/<STAMP>/
```
The script makes a `BACKUP ... WITH CHECKSUM`, runs `RESTORE VERIFYONLY`, copies all uploaded files and stops with an error if any file count differs. It must end with **"Backup complete and verified"**. Write the folder name in the deployment log.

### 3.2 Off-server copy (one archive, checked by checksum)
```bash
# on the server
STAMP=<the folder name from 3.1>
tar -czf /root/ardh-backups/ardh-backup-$STAMP.tar.gz -C /root/ardh-backups $STAMP
sha256sum /root/ardh-backups/ardh-backup-$STAMP.tar.gz
```
On the developer's PC (Command Prompt), into a folder **outside the git repos**:
```
scp root@200.234.37.191:/root/ardh-backups/ardh-backup-<STAMP>.tar.gz C:/Users/ROY/Desktop/works/ardh-prod-backups/
certutil -hashfile C:\Users\ROY\Desktop\works\ardh-prod-backups\ardh-backup-<STAMP>.tar.gz SHA256
```
The two checksums must match. Keep a second copy in the cloud.

### 3.3 Check the release
- Only reviewed, committed code on `main`.
- List the migrations the release adds (compare `src/CleanArchitecture/Infrastructure/Migrations` with the last deployed commit). Each must be schema-only and approved.

### 3.4 Deploy the backend
Dokploy → ARDH → production → **Backend** → **Deploy**. Watch **Deployments** until **Done**. If the build fails, the running containers keep running — fix and deploy again.

### 3.5 Verify the backend (read-only)
```bash
docker ps --format 'table {{.Names}}\t{{.Status}}' | grep ardh-backend      # api (healthy), db (healthy)
docker logs ardh-backend-skaei8-api-1 2>&1 | grep -iE "applying migration|Migration error" | tail -5
docker exec ardh-backend-skaei8-api-1 sh -c 'for d in image document bulk-upload; do printf "%s: " $d; find /app/$d -type f | wc -l; done'   # = counts from 3.1
curl -s https://api.ardh.co.in/healthz                                         # Healthy
```
Only the expected migrations may appear. File counts must equal the backup's.

### 3.6 Deploy the frontend
Dokploy → **Frontend** → **Deploy**, after the backend is verified (unless a release note says otherwise). Then hard-refresh `https://ardh.co.in`.

### 3.7 Verify, then log
- Open an existing attachment link (`https://api.ardh.co.in/document/...`) → it must download.
- The **client** checks the changed screens on production (asked in the client reply). The developer has **no account on the production website** and checks screens on the test site before the release. AI agents don't do visual testing.
- Fill in the deployment log entry; keep the backups.

---

## 4. Rollback (only if the release is broken)

- **Code:** Dokploy → service → **Deployments** → redeploy the previous successful deployment (or set the branch to the previous commit and deploy). Volumes are untouched by a redeploy.
- **Database restore:** only if the release damaged the data, and **only with explicit developer approval** — restoring discards everything written since the backup:
  ```bash
  cd /etc/dokploy/compose/ardh-backend-skaei8/code
  bash deploy/dokploy/restore-db.sh /root/ardh-backups/<STAMP>/ArdhDb-<STAMP>.bak
  bash deploy/dokploy/restore-files.sh /root/ardh-backups/<STAMP>/files     # adds files only, never deletes
  ```
  Both scripts ask for `yes`.

---

## 5. Read-only diagnostics on prod

Allowed: `docker ps`, `docker logs`, `docker inspect`, `ls`/`du`/`find`, `curl` of public URLs, and `SELECT` queries:
```bash
docker exec ardh-backend-skaei8-db-1 bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -W -d ArdhDb -Q "SET NOCOUNT ON; SELECT ..."'
```
Open any SQL script before running it and confirm it contains only `SELECT` / `PRINT` / `SET NOCOUNT`. Clean up temp files you copy to the server. Never print secrets (env values, password hashes) into chat or tickets.

---

## 6. Not set up yet (tracked in `docs/tracking/STATUS.md`)

- **Nightly backups** (cron running `deploy/dokploy/backup.sh` + regular off-server copy). Until then, a backup is taken by hand before every deploy (§3.1).
- **Firewall:** close port 3000 (the panel has a domain now).
- **S-01 / S-02:** password-reset codes and request bodies (including passwords) are written to the API log — treat logs as sensitive until fixed.

Related: [DOKPLOY.md](DOKPLOY.md) (test setup and scripts), [`vps/production_deployment_log.md`](vps/production_deployment_log.md) (history).
