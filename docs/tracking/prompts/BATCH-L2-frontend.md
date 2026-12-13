# Codex task — Batch L2, FRONTEND (Occupancy Reports: "Variance (monthly)" tab)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. **No new packages.** Client request R3-05. Backend L1 is done — API reference: `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\occupancy-report.md` ("Monthly variance" section).

## Decision (agreed with the developer)
The variance report is a **second tab on the Occupancy Reports page**, not a new page or menu item. Both tabs share the **same filters** (Building, Flat, From, To), so staff set them once and switch views. No new route, sidebar item or permission.

## API (L1, verified)
- `GET /occupancy-reports/variance?fromDate&toDate&buildingId&apartmentId&page&pageSize` → `{ items, totalCount, page, pageSize }`; item: `apartmentId`, `buildingId`, `buildingName`, `flatNumber`, `month` (first day of month), `monthLabel` ("Mar 2026"), `occupiedDays`, `expectedRent`, `receivedRent`, `variance` (expected − received; positive = shortfall).
- `GET /occupancy-reports/variance/summary` (same filters) → `{ flatCount, monthCount, totalExpectedRent, totalReceivedRent, totalVariance }`.
- `GET /occupancy-reports/variance/export` (same filters) → XLSX blob.

## Files (verified)
- Page: `src/pages/dashboard/OccupancyReportsPage.jsx` (filters via `useUrlFilters` + `FormProvider`, `formatCurrency`, stats, `ExportCsvButton`, `OccupancyReportsList`, `ShowApiErrors`).
- Filter: `src/components/OccupancyReports/OccupancyReportFilter/OccupancyReportFilter.jsx`; stats: `OccupancyReportsStats`; list/cards: `OccupancyReportsList`, `OccupancyReportCardsContainer`.
- Hooks: `src/hooks/occupancyReports.hook.js`; query keys `src/api/queryClient.js` (`occupancyReports`, ~129).
- Variance colour helper: `src/utils/occupancyReportHelpers.js` `getVarianceColor` (red > 0, green < 0, grey 0) — reuse it.
- Tabs component used elsewhere: `src/components/shared/CommonTab/CommonTab.jsx` (see `src/components/ApartmentDetails/ApartmentDetailsTab.jsx` ~31–65).

## Changes
1. **Tabs** on the Occupancy Reports page, placed **below the shared filters**: "Occupancy" (default, exactly today's content: stats, table/cards, export) and **"Variance (monthly)"**. Use `CommonTab`. Keep the selected tab in the URL (e.g. `view=variance`, default `occupancy`) via the existing `useUrlFilters`, so refresh / back keeps it. Switching tabs keeps the filters; page resets to 1.
2. **Hooks** in `occupancyReports.hook.js`: `useVarianceReport`, `useVarianceReportSummary`, `useDownloadVarianceReportXlsx` (file `variance-report.xlsx`); query keys `occupancyReports.varianceList/varianceSummary`. Only fetch the active tab's data (variance queries `enabled` only on the variance tab and when both dates are set; occupancy queries only on the occupancy tab).
3. **Variance tab content:**
   - Stats (4 tiles): "Flats", "Expected Rent", "Received in bank", "Variance" (variance tile coloured with `getVarianceColor`).
   - Header "Monthly Variance ( {totalCount} )" + "Export XLSX".
   - Table columns: Month · Building · Flat · Occupied Days · Expected Rent · Received in bank · Variance (coloured, `font-semibold`). Amounts with the page's `formatCurrency`.
   - Mobile cards like the occupancy cards: top line month · building · flat, big variance (coloured), detail lines for occupied days, expected, received.
   - Pagination like occupancy; loading skeleton sized to the column count; empty message "No data for these filters."
   - One short help line above the table: "Expected rent counts occupied days only, at the flat's rent for each date. Variance = Expected − Received (red = short, green = more received)."
4. Keep "Received in bank" wording consistent with the Occupancy tab.
5. Do not change the Occupancy tab's behaviour, the filters, other pages or the sidebar.

## Checks
- `npm run build` passes; `npm run lint` — no new problems (baseline 22). Use `npm.cmd` if PowerShell blocks `npm.ps1`.
- Code check: Occupancy tab renders and requests exactly as before (same params); only the active tab fetches; export uses the variance endpoint with the same filters; tab survives refresh via URL.
- **No browser testing** (the developer checks the screen).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main` (a push to frontend `main` redeploys production). Never connect to production.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-L2-frontend-codex.md` (not committed): Status · Files changed · Tabs & URL · Hooks/fetching · Variance tab (tiles, columns, cards) · Occupancy tab unchanged (how checked) · Build/lint results.
Then reply in chat with just the Status line and the report path.
