# ARDH backend on Dokploy — test deployment

How to run the backend (API + SQL Server) on a **separate test Dokploy server**. Production also runs on Dokploy (since 2026-12-01); its layout and rules are in [DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md). The scripts below are the same ones production uses.

> The current test server is `srv2026468` (`api.ardh.techreion.com`). It held a copy of production data from the 2026-12-01 restore test; replace that with dummy data using `test-wipe.sh` + `test-seed.sh` (§3). Keep its SMTP unset.

## What runs

One Dokploy **Compose** service built from [docker-compose.yml](docker-compose.yml):

| Service | What | Data (named volume) |
|---|---|---|
| `db` | SQL Server 2022 Express (pinned to CU28) | `mssql-data` → `/var/opt/mssql` |
| `api` | .NET 8 API on port 8080, behind Dokploy's Traefik | `api-uploads` → `/app/image`, `api-documents` → `/app/document`, `api-bulk-uploads` → `/app/bulk-upload` |

- Nothing is published on the host; Traefik routes the domain → `api:8080` and handles HTTPS.
- Dokploy prefixes containers and volumes with the service's **App Name** (e.g. `ardh-test-abc123-api-1`). The scripts in [deploy/dokploy/](deploy/dokploy/) find the containers by compose labels, so you never type those names.
- EF Core migrations run on every API start. A fresh database gets the full schema but **no users** — create the first admin with `deploy/dokploy/test-create-admin.sh` (§3).
- The API healthcheck calls `GET /healthz` (checks the database). Traefik only routes to the API while it is healthy.

## 1. Server

1. Install Dokploy on the test server (official install script). Open ports 22, 80, 443 and 3000 (dashboard).
2. DNS: point a test subdomain at the server, e.g. `A dev-api.ardh.co.in → <test server IP>`. A real subdomain with HTTPS is recommended: login cookies need HTTPS to work cross-site.
3. **Traefik upload timeout.** Traefik v3 cuts any request off after 60 s by default, so large bulk-upload zips (up to 500 MB) fail on slow connections. Dashboard → Traefik config (or `/etc/dokploy/traefik/traefik.yml`), add under each entry point (`web`, `websecure`):
   ```yaml
   entryPoints:
     websecure:
       transport:
         respondingTimeouts:
           readTimeout: 600s
   ```
   Restart Traefik. Test it later with a large zip (§4).

## 2. Compose service

1. Project → **Create Service → Compose**. Provider: GitHub, this repo, branch `roy`, compose path `./docker-compose.yml`.
2. **Environment** tab (see [.env.example](.env.example)) — use test-only values:
   ```
   MSSQL_SA_PASSWORD=<openssl rand -base64 24>
   IDENTITY_KEY=<openssl rand -base64 32>
   BASE_URL=https://dev-api.ardh.co.in
   CORS_ORIGIN_1=https://<test frontend domain>
   CORS_ORIGIN_2=http://localhost:3000
   ```
   The app sends real emails (OTPs, reminders) — use dummy addresses like `@example.com` in test data so nobody real gets mail.
3. **Domains** tab: service `api`, host `dev-api.ardh.co.in`, path `/`, container port `8080`, HTTPS on, Let's Encrypt.
4. **Deploy.** First start: empty `ArdhDb`, all migrations applied. `curl -s https://dev-api.ardh.co.in/healthz` → `"status":"Healthy"`.

## 3. First admin login

On the test server, from the repo checkout Dokploy uses (or any clone of this repo):
```bash
cd /etc/dokploy/compose/<app-name>/code
bash deploy/dokploy/test-create-admin.sh admin@example.com '<password>' ['<delete password>']
```
Creates an admin user and the default Settings row (the second password is the one asked for on deletes; defaults to the first). It refuses to run if the database already has any user. Then log in via the test frontend and add dummy data (UI or bulk upload).

**Or start from ready-made dummy data** (instead of `test-create-admin.sh`):
```bash
bash deploy/dokploy/test-wipe.sh                                           # empties ArdhDb and the upload folders
bash deploy/dokploy/test-seed.sh '<password>' ['<delete password>']
```
`test-wipe.sh` drops `ArdhDb` (the api recreates an empty schema on start) and deletes the files inside the three upload volumes; the volumes stay. It asks you to type the API host. `test-seed.sh` only runs on a database with no users and loads [deploy/dokploy/test-seed.sql](deploy/dokploy/test-seed.sql): logins for each role (`admin@techreion.com` — override with `ARDH_ADMIN_EMAIL=` — plus `manager@example.com`, `accounts@example.com`, `viewer@example.com`, all with `<password>`), 2 buildings, 6 owners, 10 flats (flats 101/102/201/301 in both buildings), 7 active tenants and 1 moved out, vendors, equipment, AMC contracts (active, expiring, expired), maintenance, and about six months of income and expenses. Dates are relative to the day you run it. About 37 records (tenant ID proofs, receipts, bills, equipment and AMC documents) get a one-page dummy PDF in `document/`. Other emails are `@example.com`. Nothing runs on deploy: wipe and seed only happen when you run these scripts by hand. Both scripts refuse to run when the api's `BaseURL` is `api.ardh.co.in`.

## 4. What to test

- Login, logout, forgot-password OTP email.
- Create/edit/delete in each module; delete asks for the delete password.
- Upload images and attachments; open their links (`https://dev-api.ardh.co.in/image/...`, `/document/...`).
- Bulk upload with an Excel file, and with a **large zip (> 60 s upload)** to prove the Traefik timeout change.
- **Persistence:** Redeploy in Dokploy → data and files are still there.
- **Backup & restore drill** (the same scripts production will use):
  ```bash
  bash deploy/dokploy/backup.sh                               # → /root/ardh-backups/<STAMP>/
  bash deploy/dokploy/restore-db.sh /root/ardh-backups/<STAMP>/ArdhDb-<STAMP>.bak
  bash deploy/dokploy/restore-files.sh /root/ardh-backups/<STAMP>/files
  ```

## Scripts

| Script | What |
|---|---|
| `deploy/dokploy/backup.sh [dir]` | Verified DB backup (`CHECKSUM` + `RESTORE VERIFYONLY`) + copy of all uploaded files + file counts. Default dir `/root/ardh-backups`. Safe while live. |
| `deploy/dokploy/restore-db.sh <file.bak>` | Replaces `ArdhDb` with the backup (stops the API, restores, starts it). Asks for `yes`. |
| `deploy/dokploy/restore-files.sh <folder>` | Copies `image/`, `document/`, `bulk-upload/` (or `files-*`) into the volumes. Adds only, never deletes. |
| `deploy/dokploy/test-create-admin.sh` | Test only — first admin on an empty database. |
| `deploy/dokploy/test-wipe.sh` | Test only — drops `ArdhDb` and empties the upload folders. Refuses on the production host. |
| `deploy/dokploy/test-seed.sh` | Test only — loads `test-seed.sql` (dummy data, logins for each role, dummy PDF attachments) into an empty database. |

Set `ARDH_PROJECT=<app-name>` if more than one ARDH stack runs on the same server.

Never use Dokploy options that remove volumes, `docker compose down -v`, or `docker volume rm/prune` — on test, that only loses dummy data; on production it would destroy client data.

SMTP is configured by an admin in Settings > Email (SMTP) after deployment; it is no longer read from environment variables. Keep `IDENTITY_KEY` stable to preserve access to the encrypted SMTP password.
