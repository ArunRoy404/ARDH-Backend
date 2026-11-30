# Codex task — Batch E2, FRONTEND (Income filter bar: Building → Flat, Owner, date range; export = list)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Client issue R2-01/02. The backend (Batch E1, already on `roy`) now supports on `GET /income` **and** `GET /income/download-xlsx`: `buildingId`, `apartmentId`, `ownerId` (flat's current owner), `startDate`, `endDate` (`yyyy-MM-dd`, end day included), plus the existing `search`, `incomeType`, `status`. All filters are ANDed.

Follow the reusability rules in `CLAUDE.md`: reuse the existing shared components — **no new filter components**.

## Change — `src/components/Income/IncomeList/IncomeList.jsx`
1. **New filters** in the toolbar, in this order: `Search` · **Building** · **Flat** · **Owner** · **Date range** · Type · Status · Export.
   - **Building:** `EntitySelect` with `useBuildings`, static option "All Buildings" — copy the pattern of `src/components/Apartments/ApartmentsList/ApartmentsList.jsx` (building/owner filters there).
   - **Flat:** `EntitySelect` with `useApartments`, `filters={{ buildingId }}`, option label = flat number, static "All Flats"; **disabled until a building is selected** (flat numbers repeat across buildings) — same idea as `src/components/OccupancyReports/OccupancyReportFilter/OccupancyReportFilter.jsx` (incl. a `fallbackOption` via `useApartmentDetail` so the selected flat's label still shows when it is not on the current options page). Search placeholder "Search flats...".
   - **Owner:** `EntitySelect` with `useOwners`, label `fullName || name`, static "All Owners" (same as ApartmentsList). Search placeholder "Search owners...".
   - **Date range:** the shared `CommonDateRangePicker` (`src/components/shared/CommonDateRangePicker/`, used on the dashboard) with placeholder "All Dates"; it commits `startDate`/`endDate` as `yyyy-MM-dd`. Do not modify the shared component. Make sure the user can clear the range (if the component has no clear action, add a small clear/"x" next to it in IncomeList only, or use an "All Time" preset if one exists — report which).
2. **State:** add `buildingId`, `apartmentId`, `ownerId`, `startDate`, `endDate` to `FILTER_DEFAULTS` so they live in the URL via `useUrlFilters` (filters survive "View Details" and back; page resets to 1 on change — already handled by `useUrlFilters`). When **Building changes**, clear `apartmentId` in the same `setFilters` call.
3. **Query + export:** pass all filters (empty → `undefined`) to `useIncomeList(...)` **and** to the export (`useDownloadIncomeCSV` → `/income/download-xlsx`), so the file matches the list exactly. The existing `apartmentId` prop (embedded use) must still win.
4. **Embedded use** (`IncomeList apartmentId={...}` on the Apartment Details tab, `persist: false`): hide **Building, Flat and Owner** there (the flat is fixed); keep Search, Date range, Type, Status. The page-level Income page shows everything.
5. **Layout:** keep the existing toolbar wrapping (`flex flex-col sm:flex-row flex-wrap ...`); everything must remain usable at phone width (no horizontal scroll). Match the height of existing filter controls.
6. Keep the general search box (still searches notes, references, building name, flat number) and everything else on the page unchanged (table, cards, bulk delete, selection reset on filter change, skeleton).

Touch only `IncomeList.jsx`, plus `src/hooks/income.hook.js` **only if** needed (it shouldn't be — both hooks already pass `params` through).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** No new dependencies.
- `npm run build` passes; `npm run lint` not worse than **22 problems**, nothing new in touched files.

## Report
Write `docs/tracking/reports/BATCH-E2-frontend-codex.md` **in the backend repo** (`C:\Users\ROY\Desktop\works\ARDH-Backend`, not committed): Status · Files changed · Filters added (component + props) · URL state · Export params · Embedded behaviour · How the date range is cleared · Build/lint.
Then reply in chat with just the Status line and the report path.
