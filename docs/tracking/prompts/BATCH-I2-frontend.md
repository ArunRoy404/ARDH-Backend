# Codex task — Batch I2, FRONTEND (Water tankers report page)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. **No new packages.** Client request R3-02 (see `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\STATUS.md`). The backend part (I1) is done — API reference: `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\water-tanker-report.md`.

## API (I1, verified)
- `GET /expenses/water-tankers?fromDate&toDate&buildingId&page&pageSize` → `{ items, totalCount, page, pageSize }`. Row fields: `expenseId`, `expenseDate`, `buildingId`, `buildingName`, `apartmentId`, `flatNumber`, `tankerNumber`, `timeOfDelivery`, `deliveryDriverName`, `managerInAttendance`, `litersFilled`, `amount`, `vendorId`, `vendorName`, `status` (string enum), `paymentMethod`, `reference`.
- `GET /expenses/water-tankers/summary?fromDate&toDate&buildingId` → `{ deliveryCount, totalLiters, totalAmount }`.
- `GET /expenses/water-tankers/export?fromDate&toDate&buildingId` → XLSX blob.
- `fromDate` and `toDate` are required (`yyyy-MM-dd`); `buildingId` optional.

## Pattern to copy (verified) — the Occupancy Reports page
- Page: `src/pages/dashboard/OccupancyReportsPage.jsx` (URL filters via `useUrlFilters`, `useFilterMemoryStore`, react-hook-form `FormProvider`, stats, `ExportCsvButton` "Export XLSX", list with pagination, `ShowApiErrors`).
- Filter: `src/components/OccupancyReports/OccupancyReportFilter/OccupancyReportFilter.jsx` (`FormEntitySelect` building with "All Buildings", `CommonDatePicker` from/to).
- Stats: `OccupancyReportsStats`; list: `OccupancyReportsList` (table + mobile cards `OccupancyReportCardsContainer`).
- Hooks: `src/hooks/occupancyReports.hook.js`; query keys: `src/api/queryClient.js` (~line 129); download: `downloadBlobResponse`, `XLSX_MIME_TYPE` from `@/utils/apiHelpers`.
- Routing/permissions: `src/router/lazyPages.jsx`, `src/router/DashboardRoute.jsx` (~line 82), `src/components/shared/PrivateRoute.jsx` (`getRequiredPermission`, ~line 40), sidebar `src/data/navData.js` + icon map in `src/components/app-sidebar.jsx` (~line 41).
- Expense status badge: `StatusBadge` + `getExpenseStatusBadge`, `getTagLabel` (see `src/components/DataTableColumns/expenseColumns.jsx` ~line 53).
- Dates: `formatDateOnly` from `@/utils/dateInputHelpers` for `expenseDate`. Delivery time: show it the same way the expense details page does (`src/pages/ExpensesDetails/ExpensesDetailsPage.jsx` ~line 24, local `formatTime`); if you reuse it, move it to a shared util and import it in both places without changing its output.

## Changes
1. **Route** `/water-tanker-report`, page `WaterTankerReportPage` (lazy, like occupancy). Title "Water Tanker Report", description "Water tanker deliveries from expenses for a date range."
2. **Access = Expenses permission:** `PrivateRoute.getRequiredPermission` → `"expenses"` for `/water-tanker-report` (place it so `/expenses` matching is not affected). Sidebar: new item **"Water Tanker Report"** in the **Finance** section directly after "Expenses", `permissions: ["expenses"]`; icon: reuse `ExpensesIcon` (no new icon).
3. **Filters** (own small filter component, same look as occupancy): Building (`FormEntitySelect`, "All Buildings") · From Date · To Date. Defaults: From = first day of the current month, To = today. `max` = today on both; To `min` = From. Persist in the URL and filter memory like occupancy; changing a filter resets to page 1. No flat filter.
4. **Hooks** `src/hooks/waterTankerReport.hook.js`: list, summary, export (`water-tanker-report.xlsx`). Query keys `waterTankerReport.list/summary` in `queryClient.js`. Queries only run when both dates are set.
5. **Stats (3 tiles):** "Deliveries" (`deliveryCount`), "Total Litres" (`totalLiters`, `en-IN` number format), "Total Amount" (`totalAmount`, INR like occupancy's `formatCurrency`).
6. **Table columns** (in this order): Date · Building · Flat · Tanker No. · Time of Delivery · Driver · Manager · Litres · Amount · Vendor · Status (badge) · Reference. Missing values → "-". Litres `en-IN` number; Amount INR. Header: "Water Tanker Deliveries ( {totalCount} )" + "Export XLSX" button. Loading skeleton sized to the column count. Empty message: "No water tanker deliveries in this date range."
7. **Mobile cards** like occupancy: top line date · building · flat, big amount, detail lines for tanker no., time, driver, manager, litres, vendor, status, reference.
8. **Row link:** clicking the Tanker No. (or a small "View" link) opens the expense details page `/expenses/{expenseId}` (the existing route). Keep it simple; no new detail view.
9. Do not change the Expenses page, expense forms, bulk upload, other reports or any other screen.

## Checks
- `npm run build` passes; `npm run lint` — no new problems (baseline 22). Use `npm.cmd` if PowerShell blocks `npm.ps1`.
- Check in code: sidebar item visible for roles with `expenses` (admin, property_manager, accountant defaults in `src/data/permissionsData.js`) and hidden otherwise; direct URL without permission redirects like other pages.
- **No browser testing** (the developer checks the screen).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main` (a push to frontend `main` redeploys production). Never connect to production.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-I2-frontend-codex.md` (not committed): Status · Files changed · Route & permission · Sidebar · Filters/defaults · Columns · Cards · Build/lint results.
Then reply in chat with just the Status line and the report path.
