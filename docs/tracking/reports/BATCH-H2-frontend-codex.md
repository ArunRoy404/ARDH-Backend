Status: COMPLETE — implemented on roy; build passes; lint matches the existing 22-problem baseline. All changes uncommitted.

## Files changed

- `src/components/DataTableColumns/occupancyReportColumns.jsx`: reordered columns, renamed received header, replaced Other Received with Variance.
- `src/pages/dashboard/OccupancyReportsPage.jsx`: mapped formatted `variance` and raw `varianceValue: rec.variance ?? 0`; updated summary tiles.
- `src/components/OccupancyReports/OccupancyReportsList/OccupancyReportCardsContainer.jsx`: updated labels, detail order, and variance styling.
- `src/utils/occupancyReportHelpers.js` (new): shared `getVarianceColor` helper used by table, tiles, and cards. Positive = `text-red-600`; negative = `text-emerald-600`; zero/missing = `text-dark-gray`. Table and card variance values use `font-semibold`.
- This report in the backend repository.

## Column order

10 columns: Building · Flat · Occupied · Vacant · Occupancy % · Total Potential Rent · Vacancy Rent Value · Expected Occupied Rent · Received in bank · Variance.

Existing columns retain their original cell styling. The column count remains 10, so the loading skeleton is unchanged.

## Tiles

8 tiles, original order: Apartments Covered · Total Occupied Days · Total Vacant Days · Expected Occupied Rent · Vacancy Rent Value · Total Potential Rent · Received in bank · Variance.

Received in bank retains `totalReceivedRent` and its original colour. Variance uses `formatCurrency(summaryData?.totalVariance)` and the shared raw-value colour rule. Existing negative currency formatting is preserved.

## Cards

Total Potential Rent remains the large amount at the top. Detail order: Occupied · Vacant · Vacancy Rent Value · Expected Occupied Rent · Received in bank · Variance. Variance displays the formatted amount and chooses colour using the raw `varianceValue`.

## Search results for old names

Before changes, searching all `src/` found 7 matching lines, exclusively in the three specified existing files: 2 in column definitions, 2 in cards, and 3 in the page mapping/summary. No other uses needed updating.

After changes, `rg -n 'otherReceived|totalOtherReceived|Other Received' src` returns no matches.

## Build/lint results

- `npm.cmd run build`: PASS (exit 0; Vite built successfully). A plugin timing advisory was printed.
- `npm.cmd run lint`: exit 1 with 22 existing problems (7 errors, 15 warnings), matching the documented baseline. No new problems in touched files. The page retains its two pre-existing warnings: `react-hooks/incompatible-library` on `methods.watch` and `react-hooks/exhaustive-deps` on `rawItems`. Other touched files have no lint diagnostics.
- The initial `npm run` invocations were blocked by PowerShell's execution policy for `npm.ps1`; running the same scripts through `npm.cmd` completed without changing system policy.
- `git diff --check`: PASS.
- Code review confirmed the required column and card orders, retained received values/styling, and raw-value variance colours.

## Scope and safety

Frontend branch confirmed `roy` with a clean tree before implementation; backend branch confirmed `roy` before writing this report. No packages added. Filters, pagination, export, API hooks, and other screens unchanged. No browser, visual, or screenshot testing. No production connections. No staging, commits, pushes, or deployment; all changes left uncommitted for review.
