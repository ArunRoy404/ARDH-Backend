Status: COMPLETE - implemented; build passes; lint unchanged at 22 problems; ready for review.

Date: 2026-12-14
Task: BATCH-M1-frontend (R3-06)

Safety and scope
- Read frontend AGENTS.md and CLAUDE.md before implementation, and backend AGENTS.md before writing this report.
- Frontend started on roy with a clean working tree. Both repositories remain on roy. No staging, commits, pushes, deployments, production connections, browser tests, screenshots, or package changes.
- Reports page, M2 screens, sidebar, existing filters and paging behavior were not changed. Sorting explicitly resets page to 1 as requested. Existing list/export filter contracts remain intact.

Files changed (frontend paths)
- `src/components/Apartments/ApartmentsList/ApartmentsList.jsx`
- `src/components/Apartments/ApartmentsList/ApartmentsTable.jsx`
- `src/components/DataTable/DataTable.jsx`
- `src/components/DataTableColumns/apartmentColumns.jsx`
- `src/components/DataTableColumns/expenseColumns.jsx`
- `src/components/DataTableColumns/incomeColumns.jsx`
- `src/components/DataTableColumns/tenantColumns.jsx`
- `src/components/Expenses/ExpensesList/ExpenseTable.jsx`
- `src/components/Expenses/ExpensesList/ExpensesList.jsx`
- `src/components/Income/IncomeList/IncomeList.jsx`
- `src/components/Income/IncomeList/IncomeTable.jsx`
- `src/components/OccupancyReports/OccupancyReportsList/OccupancyReportTable.jsx`
- `src/components/OccupancyReports/OccupancyReportsList/OccupancyReportsList.jsx`
- `src/components/OccupancyReports/VarianceReportList.jsx`
- `src/components/Tenants/TenantsList/TenantTable.jsx`
- `src/components/Tenants/TenantsList/TenantsList.jsx`
- `src/components/WaterTankerReport/WaterTankerReportList.jsx`
- `src/components/shared/CommonSelect/CommonSelect.jsx`
- `src/pages/dashboard/OccupancyReportsPage.jsx`
- `src/pages/dashboard/WaterTankerReportPage.jsx`
- `src/components/shared/MobileSortControl.jsx`
- `src/hooks/useListSorting.js`
- `src/utils/listSortingHelpers.js`

DataTable (opt-in, how)
- Optional sorting ({ sortBy, sortDir } or null) and onSortChange props flow through the M1 table wrappers.
- Only onSortChange enables native keyboard-accessible header buttons, visible focus, neutral ArrowUpDown icons, active ascending/descending triangles, and aria-sort on sortable column headers.
- Shared cycle: new column ascending, same column descending, same column default. Changing columns starts ascending.
- TanStack manualSorting is enabled for opted-in tables; controlled TanStack sorting reflects the active column without rearranging the supplied page.
- Without onSortChange, original header rendering and table behavior remain in place, including direct table consumers on other pages.
- Income, expense, apartment and tenant actions have enableSorting: false. The shared selection column already had it. Occupancy, variance and water tanker definitions contain only sortable data columns; there are no attachment columns in these seven definitions.

Shared state and request handling
- useListSorting adapts each existing useUrlFilters instance; all seven screen states now default sortBy and sortDir to empty strings.
- Every sort change, including Default, explicitly supplies page: 1.
- getSorting uses each endpoint's column IDs, giving explicit IDs priority over accessorKey. Unknown/non-data URL column IDs are not sent to the API. A valid column with omitted direction uses ascending.
- getSortParams(null) returns {}; neither sortBy nor sortDir exists in default list/export parameter objects. No empty sortBy= can be introduced by this feature.
- Existing API hooks pass parameters through and include list parameters in their query keys, so no hook transport changes were needed.
- Summary requests continue using the original filter-only parameter objects.

Per screen (sortBy IDs, export, embedded behavior)

| Screen | sortBy IDs | Export and embedded behavior |
|---|---|---|
| Income | type, amount, flat, building, date, method, status | List and income download share queryFilters with conditional sort parameters. Apartment embedding retains persist: false and server sorting; embedded export remains disabled. |
| Expenses | category, summary, amount, building, vendor, date, status | List and expense download receive the same conditional sort parameters. Apartment embedding retains persist: false and server sorting; embedded export remains disabled. Existing expense export filter differences are preserved. |
| Apartments | flatNumber, nestawayId, apartmentType, floor, currentTenantName, expectedRent, status | API list and apartment download receive the same conditional sort parameters. Embedded parent-supplied arrays retain persist: false and sort a copied array locally; status derives from currentTenantId. Default returns the original supplied order. |
| Tenants | name, phone, building, flat, moveIn, rent, status | API list and tenant download receive the same conditional sort parameters. Embedded parent-supplied arrays retain persist: false and sort a copied array locally using accessorKey for the explicit column IDs. Default returns the original supplied order. |
| Occupancy | building, flat, occupiedDuration, vacantDuration, occupancyRate, totalPotentialRent, vacancyRentValue, expectedOccupiedRent, receivedRent, variance | Occupancy list and export receive the active conditional sort. Summary remains unsorted. Switching tabs clears both sort keys and resets page 1. |
| Variance (monthly) | monthLabel, buildingName, flatNumber, occupiedDays, expectedRent, receivedRent, variance | Variance list and export receive the active conditional sort. Summary remains unsorted. Switching tabs clears both sort keys and resets page 1. |
| Water Tanker Report | expenseDate, buildingName, flatNumber, tankerNumber, timeOfDelivery, deliveryDriverName, managerInAttendance, litersFilled, amount, vendorName, status, reference | Water tanker list and export receive the same conditional sort. Summary remains unsorted. |

ID mapping: all seven column sets exactly match docs/list-sorting.md; no API or screen mapping correction was necessary. Tenant accessor names differ by design, and the existing explicit IDs (name/building/flat/moveIn/rent) are used in requests.

Embedded scope: the local adapter sorts the records supplied by the parent without mutating them or changing existing paging/filter/export scope. BuildingDetails currently fetches up to 100 apartments; that existing parent limit is unchanged. Direct owner-page tables without onSortChange retain their original behavior.

Mobile sort control
- One shared MobileSortControl is reused on all seven lists, hidden at md and larger to match the existing card/table breakpoint.
- Uses CommonSelect for sortable column selection, an ascending/descending toggle, and Default to clear sorting. Direction and Default are disabled when no sort is active.
- Uses the exact same sorting object and change callback as desktop headers. Non-data columns never appear in the select.
- CommonSelect gains optional triggerProps so the visible Sort by label names the underlying select trigger; existing select callers are unaffected.

Build/lint results and verification
- npm.cmd run build: PASS (including final build after helper refinement).
- npm.cmd run lint: baseline unchanged, 22 problems (7 errors, 15 warnings), exit 1. Existing react-hooks diagnostics remain; no new problems. DataTable and OccupancyReportsPage retain their existing warnings.
- git diff --check: PASS.
- Executed local Node assertions: ascending/descending/default cycle, new-column ascending, omitted default request keys, rejected unknown/action/accessor-only tenant sort IDs, default ascending direction, page reset and cleared state, numeric and natural flat ordering, null-last order in both directions, non-mutating embedded sorting and default-order restoration.
- Executed TanStack core assertion: manualSorting retains incoming row order despite an active sort state.
- Executed whitelist comparison for every data column in all seven definitions against the backend reference: PASS.
- Reviewed list/export request construction per screen: no sort leaves original parameters; explicit sort is shared with exports; embedded useUrlFilters persistence options are unchanged; tab switching clears sorting; summary requests and non-opted-in tables retain their behavior.
- No live API requests or browser/visual checks were performed. Developer/client screen checks and Claude review remain to be done.

Report artifact: docs/tracking/reports/BATCH-M1-frontend-codex.md in the backend repository, left uncommitted.
