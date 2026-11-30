# Codex task — Batch 4 FIX-UP, FRONTEND (Bulk Upload dialog: dark-mode design)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Visual fix only — no behaviour change. The developer reviewed the Bulk Upload dialog in **dark mode** and three parts look wrong.

## Causes found
1. **Tabs (Upload / History)** — `src/components/shared/BulkUpload/BulkUploadDialog.jsx`: the track uses `bg-secondary/20` (bright accent blue tint) and the active tab `text-primary`; inactive `text-dark-gray`. On dark this reads as a blue blob with low-contrast blue text.
2. **Template notice** — `src/components/shared/BulkUpload/BulkUploadTemplateDownload.jsx`: hard-coded light-only colours (`border-blue-100 bg-blue-50/40`, `text-blue-900`, `text-blue-700`, `text-blue-600`). In dark it becomes a grey box with unreadable blue text.
3. **"Choose zip"** — `src/components/shared/BulkUpload/BulkUploadAttachmentsPicker.jsx`: a `<label>` styled with `buttonVariants({ variant: "outline" })`; in dark it shows as plain text with no visible border, unlike "Browse Files" (a real `<Button variant="outline" size="sm" className="font-semibold text-xs h-auto py-2 px-4">` in `BulkUploadDropzone.jsx`).

## Change
- Use the app's **theme tokens only** (`bg-card`, `bg-muted`, `border-border`/`border-muted`, `text-dark-accent`, `text-dark-gray`, `text-secondary`, `bg-secondary/10`, `ring`, … as defined in `src/css/index.css` for light **and** dark). **No hard-coded Tailwind palette colours** (`blue-*`, `gray-*`, hex) in these files.
1. **Tabs:** neutral segmented control — track `bg-muted` (+ subtle border), active tab `bg-card text-dark-accent shadow-sm`, inactive `text-dark-gray hover:text-dark-accent`. Keep the History icon. Add `type="button"` to both tab buttons.
2. **Template notice:** readable info card in both themes — e.g. `border-secondary/30 bg-secondary/10`, icon `text-secondary`, title `text-dark-accent`, body `text-dark-gray`, download link `text-secondary` (hover underline). Same content and behaviour.
3. **Zip picker:** make it look like part of the same design as the Excel dropzone: a compact bordered card (dashed border like the dropzone, smaller height) with an archive icon (`lucide-react` `FileArchive`), the label/help/limits text, and a **"Choose zip" button that looks exactly like "Browse Files"** (same component/variant/size/classes; if the button must stay a `<label>` for the file input, give it the identical classes and confirm the border renders in dark). Keep: keyboard focus ring, disabled state while uploading, "Replace zip" text when a file is chosen, inline error, uploading status, selected-file row. Drag-and-drop for the zip is **not** required.
- Check every part in **both light and dark** (theme toggle in the header) and at phone width (no horizontal scroll). Light mode must look at least as good as before.

## Hard rules
- Confirm branch `roy` and a clean tree. Change only `BulkUploadDialog.jsx`, `BulkUploadTemplateDownload.jsx`, `BulkUploadAttachmentsPicker.jsx` (and `BulkUploadSelectedFile.jsx` only if needed for dark readability).
- No behaviour/API changes, no new dependencies.
- `npm run build` passes; `npm run lint` totals not worse than 29 errors / 15 warnings, nothing new in touched files.
- One commit. Do **not** push.

## Report
Write `docs/tracking/reports/BATCH-4-frontend-fixup-codex.md` **in the backend repo** (`C:\Users\ROY\Desktop\works\ARDH-Backend`; do not commit it): Status · Commit · Files changed · What changed per item 1–3 · Light/dark/phone check · Build/lint.
Then reply in chat with just the Status line and the report path.
