# Batch 4 — Spec (for Codex)

Issues: **P-03** (attachments via zip for Excel bulk upload, with admin-configurable limits) · **R-01** (persistent storage for uploaded documents)
Background: [../ISSUES.md](../ISSUES.md) (P-03, R-01) · Plan: [../PLAN.md](../PLAN.md)

## Rules for the implementer

- Work on branch **`roy`**. Do not touch `main`. Do not push.
- Change **only** what your part lists. Anything else → put it in your report.
- **Exactly one EF migration, schema-only** (Part A, A2). It may only add columns. **No** `migrationBuilder.Sql(...)`, `InsertData`, `UpdateData`, `DeleteData`, no data scripts.
- Match the surrounding code style. Stage only files you changed (`git add <paths>`), never `git add -A` / `git add .`.

## Agreed business rules (do not change)

**Zip attachments**
- In the Excel bulk upload, the user may add **one optional `.zip`** containing the documents for that sheet. In the sheet's attachment column the user writes **only the file name** (e.g. `receipt-001.pdf`).
- Attachment columns: tenants `IdProofAttachmentUrl`, income `AttachmentUrl`, expenses `AttachmentUrl`, equipment `AttachmentUrl`, maintenance `ReceiptAttachmentUrl`. Apartments and owners have no attachment column → no zip.
- Matching is by **file name only, case-insensitive**, ignoring folders inside the zip.
- A cell that is already a web link (`http://` / `https://`) is **kept as-is** (current behaviour, used in prod).
- A cell that is a **local computer path** → the row fails with a clear message (never saved as a broken link).
- A file name that is not in the zip (or no zip given) → the row fails with a clear message.
- **Two files with the same name** in one zip → the zip is rejected.
- **Allowed file types inside the zip:** `.pdf .jpg .jpeg .png .webp .doc .docx .xls .xlsx`. Ignore system junk silently: anything under `__MACOSX/`, `.DS_Store`, `Thumbs.db`, `desktop.ini`, and folder entries.
- Stored exactly like manual uploads: images (`.jpg .jpeg .png .webp`) in the image folder, everything else in the document folder, under a new GUID file name; URL built the same way as `UploadController.SaveFileAsync` (`BaseURL`, falling back to `AppUrl`).

**Admin-configurable limits** (Settings; only `admin` can save Settings — already enforced)
| Setting | Range | Default |
|---|---|---|
| Max zip size (MB) | 10 – **500** | **100** |
| Max size per file in the zip (MB) | 1 – 100, and ≤ max zip size | **10** |
| Max number of files in the zip | 1 – 5,000 | **1,000** |
- 500 MB is the **fixed server ceiling** (Kestrel endpoint limit + Nginx). Settings choose within it.

**Persistent storage (R-01)**
- `/app/document` and `/app/bulk-upload` must be on named Docker volumes, like `/app/image` already is.

---

## Part A — Backend (`C:\Users\ROY\Desktop\works\ARDH-Backend`)

### A1. Docker volumes (R-01) — `docker-compose.yml`
Add named volumes `api-documents:/app/document` and `api-bulk-uploads:/app/bulk-upload` to the `api` service and declare them under `volumes:`. Change nothing else in the file.

### A2. Settings limits + migration
- `Domain/Entities/Setting.cs`: add `int BulkZipMaxSizeMb = 100`, `int BulkZipMaxFileSizeMb = 10`, `int BulkZipMaxFiles = 1000`.
- `Domain/Entities/BulkUpload.cs`: add `string? AttachmentsZipUrl`.
- EF configurations: map the new columns in the existing naming style, with database default values 100 / 10 / 1000; `AttachmentsZipUrl` nullable, same max length as the existing file-URL columns.
- One migration, e.g. `AddBulkAttachmentLimits` — adds the 4 columns only (see Rules).
- Constants (e.g. in `Domain/Constants` next to `ApplicationConstants`): ceiling 500 MB, ranges above, defaults above, allowed extensions, junk-entry rules — one place, used by both the settings validation and the zip validation.
- `SettingViewModel`: expose the 3 limits. `SettingUpdateRequest`: 3 **optional** (`int?`) fields — `null` keeps the current value (existing clients keep working). Validate ranges and "per-file ≤ zip size" on update → 400 with a clear message, following how `SettingService` / the request currently validate.

### A3. Zip upload endpoint — `UploadController`
`POST /api/upload/attachments-zip` (multipart field `file`), same authorization as the other upload endpoints.
- Endpoint-level limits: `[RequestSizeLimit(...)]` and `[RequestFormLimits(MultipartBodyLengthLimit = ...)]` = 500 MB + 20 MB overhead (other endpoints unchanged).
- Validate, in order, each failure → 400 `{ message }`:
  1. a file is present and its extension is `.zip`;
  2. size ≤ current `BulkZipMaxSizeMb`;
  3. it opens as a zip;
  4. after ignoring junk/folder entries: count ≤ `BulkZipMaxFiles`;
  5. every entry's extension is allowed (message lists the offending names, max 10);
  6. every entry's uncompressed size ≤ `BulkZipMaxFileSizeMb` (list offenders, max 10);
  7. no duplicate file names (case-insensitive, by file name without folders) (list duplicates, max 10).
- Save the zip unchanged into the bulk-upload folder as `<guid>.zip`; return `{ url, fileCount }`.
- Never write zip entries to disk using their own paths (zip-slip safe by design).

### A4. Start + processing — `BulkUploadStartRequest`, `BulkUploadService`
- `BulkUploadStartRequest`: optional `string? AttachmentsZipUrl`. In `StartAsync`, if provided: apply the same duplicate-`https://` trimming as `FileUrl`, resolve it with `ResolveLocalFilePath`, require the file to exist, store it in `BulkUpload.AttachmentsZipUrl`; otherwise 400.
- In `ProcessAsync`: if the job has a zip, open it **once** for the whole job (dispose at the end) and build a case-insensitive file-name → entry map (junk ignored).
- After each row is parsed (before `CreateRecord`), resolve that module's attachment field:
  - empty → leave empty;
  - starts with `http://` / `https://` → keep as-is;
  - local path (contains `:\` or `:/`, starts with `\\`, `/` or `file:`, or contains `\`) → row error: `"'<value>' is a file path on a computer and can't be opened online. Put the file in the attachments zip and write only its file name (e.g. receipt.pdf)."`;
  - otherwise a file name: no zip on the job → `"Attachment '<name>' needs the attachments zip. Upload a zip that contains this file."`; not in the zip → `"File '<name>' was not found in the attachments zip."`; found → copy the entry to storage (image/document folder by extension, GUID name) **counting bytes while copying** and failing the row if it exceeds `BulkZipMaxFileSizeMb`; set the field to the new URL.
  - Cache per job: the same file name used by several rows is stored **once** and reused.
- Row errors flow into the existing processed-file "error" column and failed count exactly like other row errors.

### A5. Nginx example + docs + Postman
- `deploy/nginx-ardh-api.conf.example`: add a `location /api/upload/attachments-zip` block (same proxy settings as `/`) with `client_max_body_size 520m;` and `proxy_read_timeout 300s; proxy_send_timeout 300s; client_body_timeout 300s;`. Add a comment that the **frontend** site config (which also proxies `/api/`) needs the same block.
- New `docs/bulk-upload-attachments.md`: how users prepare the zip, the rules, the limits and where admins change them, the error messages.
- Postman: the zip upload request; `attachmentsZipUrl` on the bulk-upload start request (disabled/optional); the 3 settings fields on the settings update request. JSON must stay valid.

### Backend acceptance (reviewer runs locally; Codex: build only)
1. Migration applies on the local DB; existing settings row gets 100 / 10 / 1000; `bulk_uploads` gains a nullable column; no data rows changed.
2. Settings: GET returns the 3 limits; PUT with valid values saves them; out-of-range or per-file > zip → 400; PUT without the fields leaves them unchanged.
3. Zip endpoint: valid zip → `{ url, fileCount }`; wrong extension, too big, too many files, bad extension inside, oversize entry, duplicate names, not-a-zip → each a clear 400; junk entries ignored; limits follow the current Settings values.
4. Income bulk upload with a zip: rows with a file name get a working `/document/…` (or `/image/…`) URL that downloads the same bytes; same file in two rows → stored once; web-link cells unchanged; local path → row error; missing file → row error; file name without zip → row error.
5. Same for one more module (e.g. tenants `IdProofAttachmentUrl`).
6. Bulk upload without a zip and without file-name cells behaves exactly as before.
7. `docker compose config` shows the two new volumes.

---

## Part B — Frontend (`C:\Users\ROY\Desktop\works\ardh-frontend`)

### B1. Settings — limits with info icons (`src/components/Settings/GeneralSettingsForm.jsx`, `src/zodSchema/settingsZodSchema.js`, settings hook if needed)
- New section **"Bulk upload attachments"** with three number inputs bound to the settings fields: Max zip size (MB), Max size per file (MB), Max number of files. Load current values; save with the existing Save flow.
- Validation (zod): integers, the ranges above, per-file ≤ zip size, clear messages.
- Each field has an **info icon**. It shows the recommendation **on hover on desktop and on tap/click on mobile/touch** (use the existing `src/components/ui/popover.jsx` and/or `tooltip.jsx`; keyboard focus must also open it; tapping outside closes it). Texts:
  - Max zip size: "Recommended: 100 MB. Bigger zips take longer to upload and are more likely to fail on slow or mobile connections — split very large batches into several uploads. Allowed: 10–500 MB."
  - Max size per file: "Recommended: 10 MB. Scanned receipts and ID proofs are usually 0.2–2 MB. Increase only if your scans are larger. Allowed: 1–100 MB, and not more than the max zip size."
  - Max number of files: "Recommended: 1,000. One zip normally covers one Excel sheet. Very high numbers make processing slower. Allowed: 1–5,000."

### B2. Bulk upload dialog — optional zip (`src/components/shared/BulkUpload/*`, `src/hooks/bulkUpload.hook.js`)
- For modules with an attachment column (**tenants, income, expenses, maintenance, equipment**) show a second, optional picker **"Attachments (.zip, optional)"** under the Excel picker, with: "Put the documents in one .zip and write only each file's name (e.g. receipt-001.pdf) in the attachment column." and the current limits ("Max 100 MB · up to 1,000 files · 10 MB per file", read from settings).
- Apartments and owners: no zip picker.
- Client-side checks before uploading: `.zip` only; size ≤ max zip size → otherwise a clear inline error.
- Flow: upload the Excel (existing) → if a zip is chosen, `POST /upload/attachments-zip` (multipart) → start with `{ module, fileUrl, attachmentsZipUrl }`. Show upload progress for the zip if the existing Excel upload shows progress; show the server's 400 message on failure (e.g. duplicate names). Removing/replacing the chosen zip must be possible before starting.
- Everything else in the dialog (template download, history, progress, results) unchanged.

### Frontend acceptance (reviewer runs in the local app)
1. Settings shows the 3 fields with current values; info icons open on hover (desktop) and on tap (mobile emulation); invalid values blocked with clear messages; saving works and persists.
2. Bulk upload for income/tenants/expenses/maintenance/equipment shows the zip picker with the current limits; apartments/owners don't.
3. Non-zip or oversize zip → inline error, no upload.
4. Excel + valid zip → job runs; rows with file names get working attachment links; rows with errors show the messages in the result.
5. Server rejection (e.g. duplicate names) shows the server message.
6. Upload without a zip works exactly as before.
7. `npm run build` passes; lint totals not worse than before (29 / 15).

## Report
Each part writes its own report (path in the prompt): Status · Commits · Files changed · Spec mapping per item · Migration contents (backend) · Build/lint · Not changed but noticed · Open questions.
