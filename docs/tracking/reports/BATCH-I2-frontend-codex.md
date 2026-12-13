Status: COMPLETE — implemented on roy, uncommitted, ready for review.

## Files changed

New frontend files:
- `src/pages/dashboard/WaterTankerReportPage.jsx`
- `src/hooks/waterTankerReport.hook.js`
- `src/utils/waterTankerReportHelpers.js`
- `src/components/DataTableColumns/waterTankerReportColumns.jsx`
- `src/components/WaterTankerReport/WaterTankerReportFilter.jsx`
- `src/components/WaterTankerReport/WaterTankerReportList.jsx`
- `src/components/WaterTankerReport/WaterTankerReportCards.jsx`
- `src/components/WaterTankerReport/WaterTankerDeliveryCells.jsx`

Modified frontend files:
- `src/api/queryClient.js` — list/summary query keys.
- `src/router/lazyPages.jsx` — lazy page export.
- `src/router/DashboardRoute.jsx` — report route.
- `src/components/shared/PrivateRoute.jsx` — Expenses permission guard.
- `src/data/navData.js` — Finance sidebar item.
- `src/components/app-sidebar.jsx` — reuse ExpensesIcon.
- `src/utils/dateInputHelpers.js` — shared formatTime, extracted unchanged from expense details.
- `src/pages/ExpensesDetails/ExpensesDetailsPage.jsx` — import shared formatTime; same output and behavior.

The only backend file written is this report. No packages added. No changes to Expenses lists/forms, bulk upload, or other reports.

## Route & permission

Lazy route `/water-tanker-report`, title "Water Tanker Report", description "Water tanker deliveries from expenses for a date range."

PrivateRoute requires `expenses`; the existing `/expenses` matching is unaffected. Unauthorized direct navigation follows the existing first-allowed-module redirect, or Notifications when no modules are allowed. Code review confirms admin, property_manager, and accountant defaults include `expenses`; viewer defaults do not. Effective permissions govern access.

## Sidebar

"Water Tanker Report" appears directly after Expenses in Finance, with `permissions: ["expenses"]` and the existing ExpensesIcon. The existing permission filter hides it for users without Expenses access.

## Filters/defaults

Building uses FormEntitySelect/useBuildings with a pinned "All Buildings" option. From Date defaults to the first day of the current local month; To Date defaults to local today. Both have max=today; To Date has min=From Date. No flat filter.

useUrlFilters and useFilterMemoryStore retain building/date filters and pagination in the URL and module memory. Filter changes reset page to 1. React Hook Form's subscription API writes changes; reactive form values mirror URL changes.

List and summary hooks call the documented water-tanker endpoints only when both dates are present. Only list requests include page/pageSize; summary/export use the same building/date filters. Export downloads `water-tanker-report.xlsx` through downloadBlobResponse/XLSX_MIME_TYPE and is disabled when required dates are absent. API failures use ShowApiErrors.

Three tiles reuse the existing OccupancyReportsStats component: Deliveries, Total Litres (en-IN), Total Amount (INR with occupancy's zero-decimal/negative formatting).

## Columns

Date · Building · Flat · Tanker No. · Time of Delivery · Driver · Manager · Litres · Amount · Vendor · Status · Reference.

Missing values render "-"; zero quantities/amounts remain visible. Dates use formatDateOnly; delivery times use the unchanged expense-details formatter; litres use en-IN and amounts use INR. Status uses StatusBadge/getExpenseStatusBadge/getTagLabel. A View link beside Tanker No. opens `/expenses/{expenseId}`, including when the tanker number is missing.

Header: "Water Tanker Deliveries ( {totalCount} )" and Export XLSX. Loading skeleton uses the 12-column count. Empty message: "No water tanker deliveries in this date range." Shared TablePagination handles page changes. The desktop table has horizontal overflow for its 12 columns.

## Cards

Below md, cards show date · building · flat, a prominent amount, and tanker number/View link, time, driver, manager, litres, vendor, status badge, and reference. Cards and table share normalized values, status rendering, expense links, and pagination.

## Build/lint results

- `npm.cmd run build`: PASS (exit 0); lazy WaterTankerReportPage chunk generated.
- `npm.cmd run lint`: existing baseline unchanged, 22 problems (7 errors, 15 warnings), exit 1. No findings in new or modified files.
- `git diff --check`: PASS.
- Code reviewed routing, sidebar permission filtering, role defaults, query/date gating, API response wrapping, export blob handling, column/card parity, missing/zero values, and unchanged extracted time formatter.

Frontend started clean on `roy`; frontend and backend branches confirmed `roy` before their respective writes. Nothing staged, committed, pushed, or deployed. No production connections, API calls, browser, visual, or screenshot testing. Developer/client screen verification remains pending as instructed.
