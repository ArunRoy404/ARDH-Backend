# Instructions for AI agents (ARDH backend)

## Production safety — read first
Before any action that touches production (the server `200.234.37.191`, the Dokploy panel `dokploy.ardh.co.in`, `api.ardh.co.in`, `ardh.co.in`, the `ardh-backend-skaei8-*` containers or their volumes), read **[DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md)** and follow it exactly. The critical rules:

- **Never change production data** — no UPDATE/INSERT/DELETE/DROP, no data-repair scripts. Read-only SELECT only.
- **Never delete client files** (`/app/image`, `/app/document`, `/app/bulk-upload`) and never destroy Docker volumes (`docker compose down -v`, `docker volume rm/prune`, `docker system prune --volumes` are forbidden).
- **No backup, no deploy:** verified DB backup + copy of all uploaded files first.
- **Migrations: schema-only, developer-approved.** Never run `dotnet ef database update` against prod.
- **Never commit backups or client data** to git.
- When unsure, stop and ask the developer.
- **Production runs on Dokploy** (since 2026-12-01). Autodeploy is off: deploys are started by hand in Dokploy after a verified backup (`deploy/dokploy/backup.sh`). Never change `IDENTITY_KEY` (it also encrypts the SMTP password in the database), never enable Dokploy's Daily Docker Cleanup, never delete the ARDH services or their volumes.

## Working on this repo
- **Branch: `roy` only.** Check `git branch --show-current` before any change; never commit to or push `main` (the developer merges `roy` → `main`).
- **Codex: do not commit and do not push** — leave changes uncommitted. Claude reviews, then commits and pushes `roy`.
- **No browser / visual / screenshot testing by AI agents.** Review at code level, run `dotnet build` (and lint/build for the frontend); the developer or client checks screens.
- Current work, specs and review reports: `docs/tracking/` (start with `docs/tracking/STATUS.md`). Codex prompts live in `docs/tracking/prompts/`, reports in `docs/tracking/reports/`.
- Stage only the files you changed (`git add <paths>`), never `git add -A`.
