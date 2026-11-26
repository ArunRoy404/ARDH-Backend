# Codex task — Batch 4, FRONTEND (zip attachments for bulk upload + limits in Settings)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Read `AGENTS.md` first.
Spec: `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\specs\BATCH-4.md` — **Part B** (read it fully; the info-icon texts there are exact). Do not change the backend repo.

## Backend contract (already built and verified — use exactly this)
All responses go through the axios interceptor, which returns `response.data`.
- `GET /settings` (admin only) → envelope `{ success, message, data }`; `data` now also has `bulkZipMaxSizeMb`, `bulkZipMaxFileSizeMb`, `bulkZipMaxFiles` (ints; defaults 100 / 10 / 1000).
- `PUT /settings` → same body as today **plus** optional `bulkZipMaxSizeMb`, `bulkZipMaxFileSizeMb`, `bulkZipMaxFiles`. Server rules: zip 10–500, per-file 1–100 and ≤ zip size, files 1–5000. 400 returns `{ message }`.
- `GET /upload/attachments-zip/limits` (any user who can upload) → **top-level object, no envelope**: `{ maxZipSizeMb, maxFileSizeMb, maxFiles, allowedExtensions: [".doc", ...] }`. **Use this in the bulk upload dialog, not `/settings`** (non-admin uploaders cannot read settings).
- `POST /upload/attachments-zip` (multipart field `file`) → **top-level** `{ url, fileCount }`; 400 → `{ message }` naming the problem (e.g. duplicate names, file too large, too many files, not a zip). Use `timeout: 0` like the xlsx upload.
- `POST /bulk-upload` → `{ module, fileUrl, attachmentsZipUrl }` (`attachmentsZipUrl` optional; omit or null when no zip).

## B1 — Settings (`src/components/Settings/GeneralSettingsForm.jsx`, `src/zodSchema/settingsZodSchema.js`)
- New section heading **"Bulk upload attachments"** above the admin-password field, with 3 number inputs (Max zip size (MB), Max size per file (MB), Max number of files) loaded from settings (fall back to 100/10/1000 if missing) and sent in the existing PUT.
- zod: integers, ranges above, per-file ≤ zip size (message on the per-file field). Existing fields/validation unchanged.
- Info icon next to each label: opens on **hover (desktop)**, **tap (touch)**, and **keyboard focus**; tap outside / Escape closes. Use the existing `src/components/ui/popover.jsx` (and `tooltip.jsx` if helpful). Make one small reusable component (e.g. `src/components/shared/InfoHint.jsx`); the icon must be a `type="button"` so it never submits the form. Texts exactly as in the spec.

## B2 — Bulk upload dialog (`src/components/shared/BulkUpload/*`, `src/hooks/bulkUpload.hook.js`)
- Show the zip picker only for `tenants, income, expenses, maintenance, equipment` (not `apartments`, `owners`). Keep the list in one constant.
- Under the Excel picker: label **"Attachments (.zip, optional)"**, help text from the spec, and the limits line built from the limits endpoint, e.g. "Max 100 MB · up to 1,000 files · 10 MB per file". Fetch limits only when the dialog is open for a zip module (a `useQuery` hook with a `QUERY_KEYS` entry). If the limits request fails, still allow choosing a zip but show the line without numbers — the server checks anyway.
- On choosing a zip: client checks `.zip` extension and size ≤ `maxZipSizeMb` → otherwise inline error, no upload. If valid, upload immediately (same pattern as the Excel file) and keep `attachmentsZipUrl` + `fileCount`; show the chosen name, size and "N files" when done. Show the server's 400 `message` inline on failure. The user can remove/replace the zip before starting.
- **Start Import** is disabled while either upload is running. Start sends `attachmentsZipUrl` only when a zip was uploaded. `handleReset` also clears the zip state.
- Everything else (template, history, progress, SSE, results) unchanged. Upload without a zip must behave exactly as today.

## Hard rules
- Confirm branch `roy` and a clean tree first. Change only files needed for B1/B2 (plus the new hint component and `QUERY_KEYS` entry).
- No `console.log` of form data or passwords. No new dependencies.
- `npm run build` passes. `npm run lint`: totals **not worse than 29 errors / 15 warnings**, and no new problems in files you touch.
- Small, focused commits (e.g. B1, B2). Do **not** push.

## Report (required)
Write `docs/tracking/reports/BATCH-4-frontend-codex.md` **in the backend repo** (`C:\Users\ROY\Desktop\works\ARDH-Backend`; do not commit it): Status · Commits · Files changed · Spec mapping B1/B2 · Build/lint numbers · Not changed but noticed · Open questions.
Then reply in chat with just the Status line and the report path.
