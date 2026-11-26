# Docker dress rehearsal — release procedure (Claude)

_Date: 2026-11-27 · Local Docker 29.8.2 · Isolated project `ardh-rehearsal` (containers `ardh-reh-db` / `ardh-reh-api`, port 18080) · Old release `e7c1fc7` (what prod runs) → new release `roy` @ `e34b1ec` · Commands = DEPLOYMENT_SAFETY.md §3.2, §3.3, §3.6 with only the container names changed. No production access._

## Result: **PASSED** — procedure works as written
| Step | Result |
|---|---|
| Old release up | Healthy; 32 migrations; only `/app/image` on a volume (same as prod) |
| Stand-in client files seeded | image 3 · document 5 · bulk-upload 4; `/document/doc-1.pdf` → 200 |
| §3.2 DB backup | `BACKUP ... WITH CHECKSUM` OK; `RESTORE VERIFYONLY` → "The backup set on file 1 is valid."; `.bak` copied out |
| §3.3 files backup | container counts = backup counts (3 / 5 / 4) |
| §3.6 deploy new release | Healthy; **right after deploy: document 0, bulk-upload 0** (image 3) → confirms R-01 and that the copy-in step is mandatory |
| §3.6 copy-in | counts 3 / 5 / 4; **checksums identical** to the originals; mounts: image ← api-uploads, document ← api-documents, bulk-upload ← api-bulk-uploads; `/document`, `/image`, `/bulk-upload` URLs → 200 |
| Migration | Only `20261126200820_AddBulkAttachmentLimits` applied → 33 |
| Next release (rebuild + force-recreate) | Files survive: counts and checksums unchanged |
| Write access | API runs as uid 0; new volume folders root 755 → new uploads can be written |
| Teardown | Rehearsal containers, volumes, image, network and files removed; other local projects untouched |

## Notes for release day
1. **`docker compose build api` can fail on a temporary NuGet network error** (happened once here). The live container keeps running until `up -d`, so just re-run the build. Never run `up -d` after a failed build.
2. **Between `up -d api` and the copy-in, existing document links return 404.** Run the copy-in command immediately after `up -d` (same terminal session, already typed), then do the count check.
3. A fresh DB has no users — irrelevant for prod (real DB is kept), noted only because the rehearsal could not sign in.
