# Codex task — Batch A, FRONTEND (quick UI fixes)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`** (on top of `e793a57`). Three small, independent UI fixes. Frontend only — no backend or API changes.

## A1 — Occupancy report loading placeholder has the wrong column count
`src/components/OccupancyReports/OccupancyReportsList/OccupancyReportsList.jsx` passes `tableColumns={8}` to `ListSkeleton`, but the table (`occupancyReportColumns`) now has **10** columns. Make the skeleton match the real table: derive the count from the `columns` prop (`columns.length`, falling back to 10 if it is empty) rather than hard-coding another number. Nothing else on the page changes.

## A2 — Bulk Upload: "1 files" wording and faint "Choose zip" button in dark mode
File: `src/components/shared/BulkUpload/BulkUploadAttachmentsPicker.jsx` (and `BulkUploadDropzone.jsx` only for the button styling below).
1. **Plural:** the selected-zip row shows `"<n> files"`. Use `"1 file"` for exactly one and `"<n> files"` otherwise (keep the `toLocaleString("en-US")` formatting, so `1,234 files`).
2. **Dark mode button:** the "Choose zip" / "Replace zip" button outline is barely visible in dark mode. Make it clearly visible in dark mode. The Excel dropzone's "Choose file" button uses the same outline style — **both buttons must look identical** to each other in light and dark. Fix it with classes on these two buttons only; do **not** change the shared `outline` variant in `src/components/ui/button-variants.js` (it is used across the app). Light mode must look the same as now.
3. Everything else (click-anywhere, hover, drag-and-drop, keyboard, uploading state) stays exactly as it is.

## A3 — Owner details: the "Search" box above the properties list does nothing
File: `src/components/OwnerDetails/OwnerPropertiesList.jsx` renders `<CommonSearch />` with no `onSearch`, so typing does nothing. **Make it work** (client-side; the list is already fully loaded):
1. Keep a `search` state; pass `onSearch={setSearch}` and `value={search}` to `CommonSearch`, with placeholder `"Search flat, building or type..."`.
2. Filter `data` case-insensitively (trimmed) on flat number, building name and apartment type — use the same fallbacks the columns use: `flatNumber || flat`, `buildingName || building`, `apartmentType || type`. Empty search = all rows.
3. Pass the **filtered** list to both `OwnerPropertiesTable` and `OwnerPropertiesCardsContainer`. When the search changes, both must go back to **page 1** (e.g. give each a `key` based on the search text, or lift/reset their page state — pick the simplest clean option).
4. The heading keeps showing the **total** count, `Properties ( N )`. When nothing matches, show the existing empty message of the table/cards (or `"No properties match your search."` if there is none).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. Touch only the files named above. No new dependencies.
- `npm run build` passes; `npm run lint` totals not worse than **29 errors / 15 warnings**, and nothing new in touched files.
- Check light, dark and phone width for A2 and A3.
- One commit on `roy`. Do **not** push, do **not** touch `main`.

## Report
Write `docs/tracking/reports/BATCH-A-frontend-codex.md` **in the backend repo** (`C:\Users\ROY\Desktop\works\ARDH-Backend`; do not commit it): Status · Commit · Files changed · A1 · A2 (1–3) · A3 (1–4) · Light/dark/phone check · Build/lint.
Then reply in chat with just the Status line and the report path.
