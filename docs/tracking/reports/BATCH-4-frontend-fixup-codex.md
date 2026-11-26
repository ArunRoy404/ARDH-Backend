# Batch 4 — Frontend dark-mode fix-up

2026-11-27 · Branch `roy`

## Status

Done. The visual fix is committed locally. The build and browser checks passed.

## Commit

`19282cf` Refine bulk upload dialog for light and dark themes

## Files changed

- `src/components/shared/BulkUpload/BulkUploadDialog.jsx`
- `src/components/shared/BulkUpload/BulkUploadTemplateDownload.jsx`
- `src/components/shared/BulkUpload/BulkUploadAttachmentsPicker.jsx`
- `src/components/shared/BulkUpload/BulkUploadSelectedFile.jsx`

## What changed

1. **Upload and History tabs.** The segmented control uses a muted track, a subtle theme border, and a card-colored active tab. Active labels use `text-dark-accent` and inactive labels use `text-dark-gray`. Both tabs declare `type="button"` and History keeps its icon. At phone widths, the tabs sit below the title and clear the close button.
2. **Template notice.** The notice uses a muted surface in light mode and a card surface in dark mode, with an accent border and icon. Theme text colors keep the title and instructions readable and preserve the blue, hover-underlined download action. The existing template download passed a browser smoke check.
3. **ZIP picker.** The archive icon, instructions, limits, and control sit in a compact dashed card. Choose zip and Replace zip use the same outline button and sizing classes as Browse Files. The control retains keyboard focus, disables during upload, and keeps the uploading status, inline error, selected-file details, and remove action. The selected-file row truncates long filenames to keep the remove control visible, and inline errors wrap long filenames.

## Light, dark, and phone checks

- Checked the rendered dialog in Chromium at 1,250, 390, and 320 pixels using the app's header theme toggle. Reviewed light and dark screenshots and confirmed that Choose zip and Browse Files have matching computed borders and sizing in both themes.
- Checked the dialog and Upload view for horizontal overflow at both phone widths, including a selected ZIP and a server error with long filenames. Verified History switching, keyboard activation and focus, the upload-disabled state, replacement, and removal.
- Re-ran the Batch 4 browser smoke checks with mocked API responses. Settings and bulk imports with and without ZIP attachments passed.

## Build and lint

- `npm run build` passed with the existing unresolved `<path-to-image>` warning.
- `npm run lint` matched the baseline of 29 errors and 15 warnings. The diagnostic comparison found no new findings in the touched files.
