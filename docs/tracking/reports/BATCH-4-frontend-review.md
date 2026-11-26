# Batch 4 — Frontend review (Claude)

_Date: 2026-11-27 · Repo `ardh-frontend`, branch `roy` · Commits reviewed: `e615e36` (Settings limits + info hints), `cc46078` (optional zip in bulk upload) · Codex report: [BATCH-4-frontend-codex.md](BATCH-4-frontend-codex.md)_

## Verdict: **PASSED** — no fix-up needed

## Code review against the spec / prompt
| Item | Result |
|---|---|
| B1 Settings | Section "Bulk upload attachments" above the admin password; 3 number fields loaded from settings (fallback 100/10/1000) and sent as ints in the existing PUT. zod: whole numbers, 10–500 / 1–100 / 1–5000, per-file ≤ zip (message on per-file). Existing fields unchanged. |
| Info hints | New `InfoHint` (Base UI popover: hover, tap, keyboard focus-visible; Escape / outside closes); trigger `type="button"`; texts exactly as the spec. `CommonInput` gains an optional `labelHint` prop (no change for other callers). |
| B2 picker | Only tenants/income/expenses/maintenance/equipment (one `Set`); limits from `GET /upload/attachments-zip/limits`, fetched only while an eligible dialog is open; failure → picker still usable. |
| B2 upload/start | `.zip` + size check before upload; upload on select (`timeout: 0`, abortable); server 400 message inline; remove/replace; Start disabled during either upload; `attachmentsZipUrl` sent only when a zip was uploaded; reset/close clears zip state. Excel URL parser also accepts the top-level `{ url }` (additive). |
| Security | No form-data logging; admin password only goes to `PUT /settings` (checked in the browser run). |
| Build / lint | Build passes; lint 29 errors / 15 warnings = baseline, nothing new in touched files (Codex report). |

## Acceptance (local frontend → local API → local DB; settings + admin password restored; all test rows and 7 new upload files removed; folders back to original)
**Browser 38/38 + DB 6/6 passed:**
- Settings: values 100/10/1000; hover opens / mouse-away closes; keyboard focus opens / Escape closes; exact texts; 600 MB, per-file > zip, 2.5 and 0 files blocked with clear messages and **no PUT sent**; valid 10/5/20 saved as ints and still shown after reload.
- Phone (iPhone 13 emulation): tap opens, tap outside closes, no horizontal scroll.
- Picker hidden for apartments/owners (no limits request), shown for the 5 modules; limits line "Max 10 MB · up to 20 files · 5 MB per file" reflects the saved settings.
- Non-zip and 11 MB zip → inline error, no upload; duplicate-name zip → server message inline; valid zip → name + count; remove and re-choose work.
- Import with zip: start body has `attachmentsZipUrl`; result "1 of 2" (missing file row fails); DB row has a `/document/` link whose file bytes equal the original. Import without zip: no `attachmentsZipUrl`, all rows imported.
- No page errors.

## Cosmetic (not blocking — added to cleanup list)
- "Choose zip" button outline barely visible in dark mode (unlike "Browse Files").
- File count text says "1 files" for a single file.

## Fix-up review — `19282cf` (Bulk Upload dialog design, light + dark) — **PASSED**
Requested after the developer's dark-mode look ([prompt](../prompts/BATCH-4-frontend-fixup.md), [Codex report](BATCH-4-frontend-fixup-codex.md)). 4 files, visual only: tabs = neutral segmented control (theme tokens); template notice = theme-token info card (hard-coded `blue-*` removed); zip picker = compact dashed card with archive icon and a real `Button` "Choose zip" identical to "Browse Files". Checked: developer's dark screenshot, light desktop and dark phone screenshots (no horizontal scroll); Batch 4 browser suite re-run 38/38 + 7/7 (behaviour unchanged). Build OK, lint = baseline (Codex).

## Fix-up 2 review — `14ebfce` (zip card behaves like the Excel dropzone) — **PASSED**
1 file (`BulkUploadAttachmentsPicker.jsx`): card is `role="button"` (Tab + Enter/Space), click anywhere opens the zip picker, dropzone-identical hover / drag-over / uploading styles with its own drag state, drop goes through the same `onSelect` checks, inner "Choose zip" is a non-interactive span (no double open), selected-file row/remove outside the clickable area. Browser test **11/11**: click on text and on the button open the chooser, Enter opens it, drag-over highlights only the zip card, dropped non-zip → inline error and no upload, dropped zip uploads and shows name + count, highlight clears after drop, remove does not open the chooser, no page errors. Batch 4 suite re-run 38/38 + 7/7. Test files removed (folders back to 0).
