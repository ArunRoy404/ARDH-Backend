Status: COMPLETE ? implemented on roy; build passes; lint matches the existing 22-problem baseline; ready for review.

## Files changed

Frontend (all uncommitted):
- `src/pages/dashboard/OccupancyReportsPage.jsx` ? controlled report tabs below shared filters, URL selection, active-tab query gates and variance summary/export wiring.
- `src/hooks/occupancyReports.hook.js` ? useVarianceReport, useVarianceReportSummary, useDownloadVarianceReportXlsx.
- `src/api/queryClient.js` ? occupancyReports.varianceList and occupancyReports.varianceSummary keys.
- `src/components/DataTableColumns/varianceReportColumns.jsx` ? seven monthly variance columns.
- `src/components/OccupancyReports/VarianceReportList.jsx` ? responsive table/cards, skeleton, empty state and shared pagination.
- `src/components/DataTable/DataTable.jsx` ? optional emptyMessage prop; existing default remains "No results found." for all existing callers.
- `src/utils/occupancyReportHelpers.js` ? extracted the existing page formatCurrency unchanged for reuse; reused getVarianceColor.

Backend: only this requested report was written. No packages added.

## Tabs & URL

CommonTab appears below the unchanged shared Building, Flat, From and To filters. Occupancy is the default; Variance (monthly) uses `view=variance` through useUrlFilters. Missing/unrecognized view values render Occupancy. Switching tabs retains filters and explicitly resets page to 1. URL-derived selection survives refresh and follows restored browser-history URLs using the existing hook. Its existing replace-history policy is unchanged; tab clicks do not create separate Back/Forward entries. No route, sidebar or permission changes.

## Hooks/fetching

Occupancy list/summary are enabled only when both dates are present and Occupancy is selected. Variance list/summary require both dates and the Variance tab. Separate query keys prevent report cache collisions. Query hooks remain unconditional, with enabled gates controlling fetching.

Variance list calls `/occupancy-reports/variance` with the same buildingId, apartmentId, fromDate and toDate filters plus page/pageSize. Summary calls `/occupancy-reports/variance/summary` with filters only. Export calls `/occupancy-reports/variance/export` with those same filters, no pagination, responseType blob, and downloads `variance-report.xlsx` through the existing downloadBlobResponse helper. Each tab displays its own query/export errors.

## Variance tab (tiles, columns, cards)

Four shared stat tiles: Flats, Expected Rent, Received in bank, Variance. Variance colour uses getVarianceColor (red positive, green negative, grey zero).

Header: `Monthly Variance ( {totalCount} )`, with Export XLSX. Included the requested help text about occupied days, dated flat rent and Expected minus Received.

Table columns: Month, Building, Flat, Occupied Days, Expected Rent, Received in bank, Variance. Money uses the unchanged INR whole-rupee formatter. Variance is coloured and font-semibold.

Mobile cards show month, building and flat on top; large coloured variance; occupied days, expected rent and received-in-bank details. Card keys combine apartmentId and month. Shared pagination uses URL page/pageSize and API totalCount. ListSkeleton uses the seven-column count. Both desktop and mobile empty states say `No data for these filters.`

## Occupancy tab unchanged (how checked)

Reviewed the diff and used local Node assertions against git HEAD to verify the existing filterParams/queryParams construction, record normalization, eight stats, export handler and error aggregation remain identical. The currency formatter was verified unchanged after extraction. Existing occupancy endpoints/hooks, columns, list, cards, filters and pagination components were retained. The previous content is wrapped inside the Occupancy tab; enabled gates now suspend its queries while Variance is selected, as requested. The shared DataTable default empty message remains unchanged.

## Build/lint results

- `npm.cmd run build`: PASS (exit 0).
- Initial `npm.cmd run lint`: 22 existing problems (7 errors, 15 warnings), exit 1.
- Final `npm.cmd run lint -- --format json --output-file <TEMP>/ardh-batch-l2-lint.json`: same 22 problems (7 errors, 15 warnings), exit 1; no new problems. Existing react-hooks findings were left unchanged.
- `git diff --check`: PASS (exit 0); Git only noted the working-copy LF/CRLF conversion policy for the helper file.
- Local Node assertions: PASS for unchanged occupancy sections/currency, tab reset, both active-tab/date query gates, and mocked variance query keys, endpoints, params, blob export and filename. Mocked checks made no network requests.
- Frontend branch confirmed `roy` with a clean tree before edits and rechecked `roy` at completion. Backend branch also confirmed `roy` before writing this report.
- No browser, visual or screenshot testing. No production connections, commits, pushes or staging. All requested changes remain uncommitted for review. Screen checks remain with the developer/client.
