# Instructions for AI agents (ARDH backend)

## Production safety — read first
Before any action that touches production (the VPS, `api.ardh.co.in`, `ardh.co.in`, the `ardh-api` / `ardh-db` containers or their volumes), read **[DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md)** and follow it exactly. The critical rules:

- **Never change production data** — no UPDATE/INSERT/DELETE/DROP, no data-repair scripts. Read-only SELECT only.
- **Never delete client files** (`/app/image`, `/app/document`, `/app/bulk-upload`) and never destroy Docker volumes (`docker compose down -v`, `docker volume rm/prune`, `docker system prune --volumes` are forbidden).
- **No backup, no deploy:** verified DB backup + copy of all uploaded files first.
- **Migrations: schema-only, developer-approved.** Never run `dotnet ef database update` against prod.
- **Never commit backups or client data** to git.
- When unsure, stop and ask the developer.
- **Dokploy move is planned, not done:** production is still the old VPS. `docker-compose.yml` on `roy` is now the Dokploy version — do not deploy it to the old VPS. Test setup: [DOKPLOY.md](DOKPLOY.md); production move: [DOKPLOY_PROD_CHECKLIST.md](DOKPLOY_PROD_CHECKLIST.md).

## Working on this repo
- Work on the branch you are told to (currently `roy`); never push unless asked.
- Current work, specs and review reports: `docs/tracking/` (start with `docs/tracking/STATUS.md`).
- Stage only the files you changed (`git add <paths>`), never `git add -A`.
