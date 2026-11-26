# Batch 4 — Frontend Codex report

2026-11-27 · Branch `roy`

## Status

Done. Frontend implementation committed locally. Build and Chromium smoke checks passed. Lint matched the baseline.

## Commits

- `e615e36` Add bulk upload attachment limits to settings
- `cc46078` Support optional ZIP attachments in bulk imports

## Files changed

| File | Change |
| --- | --- |
| `src/components/Settings/GeneralSettingsForm.jsx` | Loads and saves the three limits and renders the Settings section above the admin password. |
| `src/zodSchema/settingsZodSchema.js` | Defines defaults, integer and range checks, and the per-file limit check. |
| `src/components/shared/Form/FormInput/CommonInput.jsx` | Accepts an optional hint beside the field label. |
| `src/components/shared/InfoHint.jsx` | Provides the Settings help popover. |
| `src/api/queryClient.js` | Registers the ZIP limits query key. |
| `src/hooks/bulkUpload.hook.js` | Fetches limits, validates and uploads the ZIP, manages reset, and sends the optional URL with the import. |
| `src/components/shared/BulkUpload/BulkUploadDialog.jsx` | Renders the picker for eligible modules and gates Start Import during uploads. |
| `src/components/shared/BulkUpload/BulkUploadAttachmentsPicker.jsx` | Renders the ZIP control, help, limits, upload status, and inline errors. |
| `src/components/shared/BulkUpload/BulkUploadSelectedFile.jsx` | Shows the optional ZIP file count and labels the ZIP remove action. |

## Spec mapping

- **B1 Settings.** The Bulk upload attachments section uses current settings and falls back to 100 MB, 10 MB per file, and 1,000 files when the corresponding fields are absent. The existing PUT receives the three fields as integers. Zod checks 10–500 MB, 1–100 MB, and 1–5,000 files, and puts the cross-field error on Max size per file if it exceeds the ZIP limit. The shared popover uses the exact recommendation texts and opens on mouse hover, touch tap, or keyboard focus. Outside press and Escape dismiss it. All hint triggers are non-submit buttons.
- **B2 picker and limits.** Tenants, income, expenses, maintenance, and equipment render the picker under Excel. Apartments and owners skip the picker and the limits request. The query is enabled only for an open, eligible dialog and reads the top-level response from `GET /upload/attachments-zip/limits`. On failure, the picker stays available and displays “Zip limits are checked during upload.”
- **B2 upload and start.** File selection checks the case-insensitive `.zip` extension and the current compressed size limit when available. A valid selection uploads immediately as multipart field `file` with `timeout: 0`. An activity indicator matches the Excel upload's indeterminate status. The picker shows the filename, size, and returned file count, and displays the server's 400 message inline. Users can remove or replace the ZIP. Reset and dialog close clear ZIP state and abort an in-flight ZIP upload. Start Import waits for both uploads and includes `attachmentsZipUrl` only after a successful ZIP upload. The Excel response parser also accepts the backend's top-level `{ url }`, in addition to its existing wrapped shapes, so both import paths can start against the current local contract.

## Build and lint

- `npm run build` passed.
- `npm run lint` exited 1 with the same 29 errors and 15 warnings as the baseline. The before and after diagnostic comparison found no new problems in any file.
- Chromium smoke checks with mocked API responses passed. They covered Settings values and defaults, desktop hover, keyboard focus and Escape, mobile tap and outside dismissal, integer and range validation, cross-field validation, and the PUT payload. Bulk checks covered all seven modules, request gating, failed limits lookup, invalid and oversized ZIPs, the upload status and Start Import gating, server rejection text, replacements, removal and reset, and both start payloads through the result screen.
- Real attachment link creation and processed-file row errors are part of the reviewer's local backend acceptance run.

## Not changed but noticed

- Vite reports the existing unresolved `<path-to-image>` reference.
- Existing lint findings include Settings image-state synchronization and the bulk import progress effects. The findings are counted in the baseline above.

## Open questions

None.
