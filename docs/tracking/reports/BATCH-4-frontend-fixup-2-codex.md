# Batch 4 — Frontend fix-up 2

2026-11-27 · Branch `roy`

## Status

Done. The frontend fix is committed locally. Build and browser checks passed.

## Commit

`14ebfce` Make the bulk-upload ZIP card a dropzone

## Files changed

- `src/components/shared/BulkUpload/BulkUploadAttachmentsPicker.jsx`

## Items 1–6

1. Clicking the ZIP card opens the existing ZIP picker. Choose zip and Replace zip keep the same outline styling as Browse Files. The visible labels share the card's single interactive target.
2. Hover uses `hover:border-primary/50 hover:bg-secondary/10` and `cursor-pointer`, matching the Excel dropzone.
3. The ZIP card manages its own drag state and uses the Excel dropzone's drag highlight. Dragover and drop suppress browser defaults. Drop passes the first file to the existing ZIP selection handler, including its extension and size checks and inline server errors.
4. During upload, the card uses `cursor-not-allowed` and the Excel dropzone's uploading colors. Click, keyboard activation, and drop leave the current upload alone.
5. The selected file and remove control sit directly below the clickable area, alongside upload status and inline errors. Clicking remove only clears the ZIP selection.
6. Tab reaches the card and shows a focus ring. Enter and Space open the picker. During upload the card is marked disabled and removed from the tab order.

## Light, dark, and phone checks

- Checked Chromium in light and dark modes at 1,250, 390, and 320 pixels with mocked API responses. The outline styling matched Browse Files, desktop hover matched the Excel dropzone, and the phone layout had no horizontal overflow.
- Verified one picker opening per click or keypress, successful tap on the card text, independent Excel and ZIP drag states, first-file selection, inline validation for non-ZIP and oversized drops, inline server rejection, and upload-time blocking. Removing a ZIP did not open the picker.
- The Batch 4 regression smoke checks also passed for ZIP replacement, limits fallback, and import with and without attachments.

## Build and lint

- `npm run build` passed with the existing unresolved `<path-to-image>` warning.
- `npm run lint` matched the baseline of 29 errors and 15 warnings. No new diagnostics appeared in the changed file.
