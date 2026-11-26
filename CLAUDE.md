# ARDH backend — notes for Claude

Read **[AGENTS.md](AGENTS.md)** (agent rules for this repo) and, before anything touching production, **[DEPLOYMENT_SAFETY.md](DEPLOYMENT_SAFETY.md)**. The production-safety rules there are mandatory: never change production data, never delete client files or Docker volumes, back up the database and uploaded files before every deploy, schema-only approved migrations only.

Current work tracking: `docs/tracking/STATUS.md`.
