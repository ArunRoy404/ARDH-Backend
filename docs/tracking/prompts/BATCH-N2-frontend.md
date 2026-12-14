# Codex task — Batch N2, FRONTEND (Variance tab: one row per flat for the whole date range)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. Client follow-up on R3-05; the backend part (N1) is done on the backend `roy` branch. Tracker: `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\STATUS.md`, row R3-07.

## Client feedback (2026-12-14)
"The report should not show multiple entries of a flat … one line per flat in the selected date range, and then its corresponding values, variances etc."

## Backend contract after N1 (verified in backend code)
- `GET /api/occupancy-reports/variance` rows: `apartmentId`, `buildingId`, `buildingName`, `flatNumber`, `occupiedDays`, `expectedRent`, `receivedRent`, `variance`. **`month` and `monthLabel` no longer exist.** One row per flat; figures equal the Occupancy tab's Occupied days / Expected Occupied Rent / Received in bank / Variance for the same filters.
- `GET /api/occupancy-reports/variance/summary`: `flatCount`, `totalExpectedRent`, `totalReceivedRent`, `totalVariance` (**no `monthCount`**).
- Export: same route; columns Building, Flat, Occupied days, Expected, Received, Variance + TOTAL row.
- Sort keys: `buildingName`, `flatNumber`, `occupiedDays`, `expectedRent`, `receivedRent`, `variance`. **`sortBy=monthLabel` now returns 400.**

## Files (verified)
- `src/components/DataTableColumns/varianceReportColumns.jsx` — first column `{ accessorKey: "monthLabel", header: "Month" }`.
- `src/components/OccupancyReports/VarianceReportList.jsx` — mobile card key `` `${row.apartmentId}-${row.month}` ``; card title `{row.monthLabel} · {row.buildingName} · Flat {row.flatNumber}`.
- `src/pages/dashboard/OccupancyReportsPage.jsx` — tab label `"Variance (monthly)"` (~270); heading `Monthly Variance ( {varianceTotalCount} )` (~280); help text (~289); `varianceStats` (~127) already uses `flatCount` only.
- `useListSorting` / `getSorting` ignore a `sortBy` that is not a column, so an old URL with `sortBy=monthLabel` falls back to the default order once the column is removed. No extra handling needed.

## Changes
1. `varianceReportColumns.jsx`: remove the Month column. Remaining order: Building, Flat, Occupied Days, Expected Rent, Received in bank, Variance (unchanged cells).
2. `VarianceReportList.jsx`: mobile card key `row.apartmentId`; title `{row.buildingName} · Flat {row.flatNumber}`. Nothing else changes.
3. `OccupancyReportsPage.jsx`:
   - Tab label `"Variance"`.
   - Heading `Variance ( {varianceTotalCount} )`.
   - Help text: one line per flat for the selected dates; same figures as the Occupancy tab; keep the existing "Expected rent counts occupied days only… Variance = Expected − Received (red = short, green = more received)" meaning. Keep it short.
   - Summary tiles stay: Flats, Expected Rent, Received in bank, Variance.
4. Search the repo for any other `monthLabel` / `month` / `monthCount` / "monthly" use tied to the variance report and remove it. Do not touch the Occupancy tab, filters, hooks' routes, query keys, the shared sorting code or any other screen.

## Checks
- `npm run build`: passes. `npm run lint`: no new problems (currently 22, all pre-existing).
- `grep` shows no `monthLabel`, `monthCount` or "Variance (monthly)" left in `src`.
- **No browser / visual testing.** List the screens the developer should check (Variance tab desktop table + sort on each column, mobile cards, tiles, export, switching tabs).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main` (a push to frontend `main` redeploys production). Never connect to production.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-N2-frontend-codex.md`: Status · Files changed · What changed · Checks run and results · Screens to check.
Then reply in chat with just the Status line and the report path.
