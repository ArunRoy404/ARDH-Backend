# Codex task — Batch 4 FIX-UP 2, FRONTEND (zip card behaves like the Excel dropzone)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`** (on top of `19282cf`). The Excel dropzone (`src/components/shared/BulkUpload/BulkUploadDropzone.jsx`) is clickable anywhere, has a hover state and accepts drag-and-drop. The zip card (`BulkUploadAttachmentsPicker.jsx`) looks the same but only its button works — users will expect the same behaviour. Make it consistent.

## Change (`BulkUploadAttachmentsPicker.jsx`; `BulkUploadDialog.jsx` / `bulkUpload.hook.js` only if needed for wiring)
1. **Click anywhere** on the zip card opens the zip file picker (same as the Excel dropzone). The "Choose zip" / "Replace zip" button stays visible and looks the same, but must not cause a second open (follow the dropzone's pattern, e.g. `pointer-events-none` on the inner button, or stop propagation — no nested interactive elements).
2. **Hover state** identical in style to the dropzone's (`hover:border-primary/50 hover:bg-secondary/10`, `cursor-pointer`).
3. **Drag-and-drop** a file onto the card: drag-over state identical to the dropzone's (`border-primary bg-primary/5`); on drop, pass the first file to the **same** `onSelect` handler, so all existing checks apply unchanged (`.zip` only, size ≤ limit, server errors inline). Use its own drag state — dragging over the zip card must not highlight the Excel dropzone and vice versa. `preventDefault` on dragover/drop so the browser never opens the file.
4. **While a zip is uploading:** no hover effect, no click, no drop (`cursor-not-allowed`, same as the dropzone's uploading state).
5. **Selected-file row and its remove button:** clicking remove must only remove the zip — it must **not** open the file picker. If simplest, render the selected-file row, error and uploading status **outside** the clickable area (still inside or directly under the card visually).
6. **Keyboard:** the card is reachable with Tab and opens the picker with Enter/Space (`role="button"`, `tabIndex=0`, visible focus ring); disabled while uploading.
- Keep everything else unchanged (texts, limits line, design in light/dark, phone layout, behaviour of upload/remove/replace/start). Check light, dark and phone width.

## Hard rules
- Confirm branch `roy` and a clean tree. Touch only the files listed above. No new dependencies.
- `npm run build` passes; `npm run lint` totals not worse than 29 errors / 15 warnings, nothing new in touched files.
- One commit. Do **not** push.

## Report
Write `docs/tracking/reports/BATCH-4-frontend-fixup-2-codex.md` **in the backend repo** (`C:\Users\ROY\Desktop\works\ARDH-Backend`; do not commit it): Status · Commit · Files changed · Items 1–6 · Light/dark/phone check · Build/lint.
Then reply in chat with just the Status line and the report path.
