# Batch E2 frontend report

Status: COMPLETE - implemented on roy; build passes; lint remains at 22 problems; changes uncommitted.

Date: 2026-12-01

## Files changed

- Frontend: `src/components/Income/IncomeList/IncomeList.jsx` only.
- Backend: this requested report only, `docs/tracking/reports/BATCH-E2-frontend-codex.md`.
- `src/hooks/income.hook.js` needs no changes: both hooks already forward params.
- Confirmed frontend branch `roy` and a clean working tree before editing. Confirmed backend branch `roy` before creating this report. No staging, commits, pushes, deployment, production access, new dependencies, or browser/visual/screenshot testing.

## Filters added (components and props)

Toolbar order: Search, Building, Flat, Owner, Date range, Type, Status, Export.

- Building: existing `EntitySelect`, `useListHook={useBuildings}`, label `buildingName || name`, static `All Buildings` with empty value, and `Search buildings...` search placeholder.
- Flat: existing `EntitySelect`, `useListHook={useApartments}`, label `flatNumber`, static `All Flats` with empty value, and `Search flats...`. Its `filters` supplies the selected `buildingId`; `enabled` and `disabled` prevent fetching or selection until a building is selected. `useApartmentDetail` supplies `fallbackOption` so the selected flat number remains available outside the current options page, including restored URL selections.
- Owner: existing `EntitySelect`, `useListHook={useOwners}`, label `fullName || name`, static `All Owners` with empty value, and `Search owners...` search placeholder.
- Date range: existing `CommonDateRangePicker`, controlled `startDate`/`endDate`, `onChange={setFilters}`, placeholder `All Dates`, and `className="h-7"`. Its existing commit logic supplies `yyyy-MM-dd` strings. The shared component was not modified.
- Kept the existing `flex flex-col sm:flex-row flex-wrap` toolbar. Entity triggers retain the compact `h-7` sizing with `max-w-full` to constrain long labels, while the shared date trigger already constrains and truncates its label. Layout was reviewed at code level only.

## URL state

- Added `buildingId`, `apartmentId`, `ownerId`, `startDate`, and `endDate` with empty defaults to `FILTER_DEFAULTS`.
- Page-level state uses the existing `useUrlFilters` URL and per-path memory behavior, preserving filters across details navigation and back.
- Existing hook behavior resets pagination to page 1 when filters change.
- Building selection and flat clearing happen together: `setFilters({ buildingId: val, apartmentId: "" })`.
- Existing selection reset keys already include the complete filters object, so all new filter changes clear bulk selection.

## Export params

One shared `queryFilters` object supplies both `useIncomeList` and `useDownloadIncomeCSV`:

`search`, `buildingId`, `apartmentId`, `ownerId`, `startDate`, `endDate`, `incomeType`, `status`.

Empty values become `undefined`. Only the list additionally receives `page` and `pageSize`; the XLSX export receives the same filters for the full matching result set through `/income/download-xlsx`. The embedded `apartmentId` prop takes precedence over the apartment filter.

## Embedded behaviour

- An `apartmentId` prop keeps `persist: false`, with local filter state.
- Building, Flat, and Owner controls are hidden; the flat detail fallback query is disabled.
- Search, Date range, Type, and Status remain available, with the apartment prop fixing the queried flat.
- Export remains hidden in embedded use. Tables, cards, bulk-delete behavior, record normalization, general search, and loading skeleton remain unchanged.

## How the date range is cleared

Use the existing **Clear** action inside the shared date picker popover. It commits both dates as empty strings in one change, restores the `All Dates` label, removes the date URL parameters, and omits dates from list/export requests. No extra clear button or shared component change was needed.

## Build/lint

- `npm.cmd run build`: PASS (exit 0).
- `npm.cmd run lint`: 22 problems (7 errors, 15 warnings; exit 1), matching the documented baseline. No diagnostics in the changed `IncomeList.jsx` file; every reported diagnostic is in an untouched file.
- Used `npm.cmd` because PowerShell blocks the `npm.ps1` launcher under its existing execution policy; no policy settings changed.
- `git diff --check`: PASS.
- Code review confirmed shared list/export params, atomic building/flat reset, selected-flat fallback, date format and clearing behavior, URL pagination handling, and embedded prop precedence. Browser/runtime interaction and visual checks were not performed, as instructed.
