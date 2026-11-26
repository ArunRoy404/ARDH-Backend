# Batch 4 — Backend review (Claude)

_Date: 2026-11-27 · Branch `roy` · Commits reviewed: `c45c36f` (R-01 volumes), `6783fb0` (settings limits + migration), `3f5bffb` (zip endpoint + processing), `becb793` (nginx example, docs, Postman) · Codex report: [BATCH-4-backend-codex.md](BATCH-4-backend-codex.md)_

## Verdict: **PASSED** — one small fix-up requested (limits endpoint for non-admin uploaders; Codex's open question)

## Code review against the spec
| Item | Result |
|---|---|
| A1 volumes (R-01) | `api-documents:/app/document`, `api-bulk-uploads:/app/bulk-upload` added and declared; `docker compose config` shows all 3 upload mounts. |
| A2 settings + migration | 3 limits on `Setting`, `AttachmentsZipUrl` on `BulkUpload`; constants in `Domain/Constants/BulkAttachmentLimits.cs`. **Migration `20261126200820_AddBulkAttachmentLimits`: 4 × `AddColumn` up, 4 × `DropColumn` down, no `Sql`/`InsertData`/`UpdateData`/`DeleteData`.** Update request fields optional; validation of ranges + per-file ≤ zip on the effective values. |
| A3 zip endpoint | 520 MiB endpoint limits; checks in the agreed order; JSON `{ url, fileCount }` / 400 `{ message }`. |
| A4 processing | Zip opened once per job; attachment fields resolved before create; web links kept; local paths / missing / no-zip → row errors; per-job cache; byte-counted copy with partial-file cleanup. |
| A5 | Nginx example (520m + 300 s timeouts, note for the frontend site config), `docs/bulk-upload-attachments.md`, Postman — JSON valid. |
| Out-of-list files (accepted) | `LoggingMiddleware.cs`: skips request buffering/body logging **only** for the zip route (buffering first would stop MVC raising the size limit, and would log a 500 MB body). `UploadFileStorage.cs`: shared save helper — manual uploads keep the same folder, GUID name and URL; improvements: `CreateNew` (never overwrites) and partial file removed on failure. |
| Build | 0 errors, warnings unchanged (34). |

## Local migration check
Before: 32 migrations, `settings` 10 columns, `bulk_uploads` 15 columns, 1 / 14 rows. After API start: 33 migrations, 13 / 16 columns, **same row counts**, settings row = 100 / 10 / 1000.

## Acceptance tests (local API + local DB + local upload folders; all test rows and 12 test files removed; settings + admin password restored; upload folders back to their original 0 files)
**29/29 passed:**
- Settings: GET defaults; PUT saves 50/5/20; 600 MB, per-file > zip, 0 files → 400; PUT without the fields keeps them; company fields untouched.
- Zip endpoint (limits lowered to 10 MB / 1 MB / 3 files): valid zip with folder + `__MACOSX` + `.DS_Store` + `Thumbs.db` → `fileCount 2`; wrong extension, > 10 MB, 4 files, `.exe`, 2 MB entry, duplicate `a.pdf`/`A.PDF`, not-a-zip → 400 with messages naming the problem.
- Income job with zip (7 rows): 5 success / 2 failed; file name → `/document/` URL whose stored and served bytes equal the original; same file in another case → same URL (stored once); `.png` → `/image/`; web link kept; blank stays blank; local path and missing file rejected with the specified messages in the processed file.
- No zip: file-name row fails, plain row succeeds.
- Tenants: `IdProofAttachmentUrl` resolved to a `/document/` URL.

## Codex's open question → fix-up
Non-admin uploaders can't read `GET /api/settings` (admin-only by design). **Decision:** add `GET /api/upload/attachments-zip/limits` (upload authorization; returns only the 3 limits + allowed extensions). Prompt: [../prompts/BATCH-4-backend-fixup.md](../prompts/BATCH-4-backend-fixup.md).

## Other noticed (pre-existing, not changed)
- Startup initializer also runs a fallback schema tweak (`progress_percentage`) and legacy permission migration — existing behaviour; to note in the release log when the API starts.

## Fix-up 1 review — `e399c28` (limits endpoint)
`GET /api/upload/attachments-zip/limits` verified live: admin → `{"maxZipSizeMb":100,"maxFileSizeMb":10,"maxFiles":1000,"allowedExtensions":[".doc",".docx",".jpeg",".jpg",".pdf",".png",".webp",".xls",".xlsx"]}`; no login → 401; viewers denied. **Issue:** the extension list was read via reflection over private fields of `BulkAttachmentLimits` (fragile) → fix-up 2: [../prompts/BATCH-4-backend-fixup-2.md](../prompts/BATCH-4-backend-fixup-2.md).

## Fix-up 2 review — `bbdd0be` (public extension list) — **PASSED**
2 files: `BulkAttachmentLimits.AllowedExtensions` (built from the private sets, distinct, ordinal order); reflection and unused usings removed from `UploadController`. Build 0 errors, warnings unchanged (34). Live: response identical to fix-up 1 (same JSON byte for byte), no login → 401. Codex report: [BATCH-4-backend-fixup-2-codex.md](BATCH-4-backend-fixup-2-codex.md).

**Batch 4 backend: complete.**
