# Codex task — Batch 4 FIX-UP, BACKEND (limits endpoint for non-admin uploaders)

Same repo and branch as your Batch 4 task: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. This answers your open question.

## Decision
Do **not** open up `GET /api/settings` (it returns company details and is admin-only on purpose). Add a small read-only endpoint instead.

## Change
### F1. `UploadController` — `GET /api/upload/attachments-zip/limits`
- Same authorization as the other upload endpoints (any user allowed to upload).
- Returns, from the settings row (falling back to the `BulkAttachmentLimits` defaults if there is no row):
  `{ maxZipSizeMb, maxFileSizeMb, maxFiles, allowedExtensions }` — `allowedExtensions` as the list from `BulkAttachmentLimits` (e.g. `[".pdf", ".jpg", ...]`).
- Use the same response style as `UploadAttachmentsZip` (top-level object, not a custom wrapper), XML summary + Swagger attributes like its neighbours.
- No other data from Settings in this response.

### F2. Docs + Postman
- `docs/bulk-upload-attachments.md`: mention the endpoint.
- `postman/Ardh_Postman_Collection.json`: add the request next to the ZIP upload request. Keep the JSON valid.

## Hard rules
- Confirm branch `roy` first. Change only `UploadController.cs`, `docs/bulk-upload-attachments.md`, the Postman collection.
- No migration, no other files. `dotnet build` passes with no new warnings. If files are locked by a running app, report it — do not kill processes.
- One commit, staging only those files. Do **not** push.

## Report (required)
Write `docs/tracking/reports/BATCH-4-backend-fixup-codex.md` (do not commit it): Status · Commit · Files changed · F1–F2 · Build.
Then reply in chat with just the Status line and the report path.
