# Codex task — Batch M1, FRONTEND (Clickable column sorting on the main lists)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. **No new packages.** Client request R3-06, round 1. Backend M1 is done — API reference: `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\list-sorting.md` (allowed `sortBy` values per endpoint = the column ids).

## Decisions (agreed with the developer)
- Click a header: **1st = ascending ▲, 2nd = descending ▼, 3rd = back to the normal order** (no sort).
- Sort is kept in the URL like the filters (`sortBy`, `sortDir`); changing the sort goes back to **page 1**.
- **No sort → send no `sortBy`/`sortDir` at all** (the API rejects an empty `sortBy=`), so the list behaves exactly as today.
- **Export uses the same sort** as the screen.
- Sortable: every data column. Not sortable: actions, selection checkboxes, attachment links. A small neutral arrow icon shows a column is sortable; ▲/▼ shows the active one.

## Screens in M1
| Screen | List component | Column file | Export hook |
|---|---|---|---|
| Income | `components/Income/IncomeList/IncomeList.jsx` + `IncomeTable.jsx` | `incomeColumns.jsx` | income download hook |
| Expenses | `components/Expenses/ExpensesList/ExpensesList.jsx` + `ExpenseTable.jsx` | `expenseColumns.jsx` | expense download hook |
| Apartments | `components/Apartments/ApartmentsList/ApartmentsList.jsx` + `ApartmentsTable.jsx` | `apartmentColumns.jsx` | apartment download hook |
| Tenants | `components/Tenants/TenantsList/TenantsList.jsx` + `TenantTable.jsx` | `tenantColumns.jsx` | tenant download hook |
| Occupancy tab | `pages/dashboard/OccupancyReportsPage.jsx` + `OccupancyReportsList` | `occupancyReportColumns.jsx` | occupancy export |
| Variance (monthly) tab | same page + `components/OccupancyReports/VarianceReportList.jsx` | `varianceReportColumns.jsx` | variance export |
| Water Tanker Report | `pages/dashboard/WaterTankerReportPage.jsx` + `WaterTankerReportList` | `waterTankerReportColumns.jsx` | water tanker export |

The Income / Expenses / Apartments / Tenants list components are also **embedded** elsewhere (flat detail tabs, owner page) with `useUrlFilters(..., { persist: false })` — sorting there must keep using that local state (no URL bleed between tabs) and must still work.

## Changes
1. **`src/components/DataTable/DataTable.jsx` — opt-in server sorting.** New optional props `sorting` (`{ sortBy, sortDir } | null`) and `onSortChange(next)`. **Only when `onSortChange` is passed** do headers become clickable buttons with the arrow icons (keyboard accessible, `aria-sort`). Without it, tables render **exactly as today** (Reports page, owner page, charge history, every other table). Use TanStack's `manualSorting` so the table never re-sorts the current page itself. A column is sortable unless `enableSorting: false` (set that on actions/selection/attachment columns in the 7 column files).
2. **Each of the 7 screens:** add `sortBy: ""`, `sortDir: ""` to its `useUrlFilters` defaults; pass `sorting` + `onSortChange` to the table (cycle asc → desc → none; set `page: 1`); add `sortBy`/`sortDir` to the list request **and** the export request **only when set**. Occupancy and Variance tabs keep separate sorts (switching tabs clears the sort, since column ids differ).
3. **Mobile cards** (no headers): one small shared "Sort by" control above the cards on small screens only (column select + asc/desc toggle + "Default"), driven by the same state. Reuse it on all 7 screens.
4. The `sortBy` ids sent must be exactly the ones in `docs/list-sorting.md` for that endpoint; if a column file's id differs, fix the mapping in the screen (not the API) and report it.
5. Do not change filters, paging, the Reports page, M2 screens or the sidebar.

## Checks
- `npm run build` passes; `npm run lint` — no new problems (baseline 22). Use `npm.cmd` if PowerShell blocks `npm.ps1`.
- Code check per screen: no sort → request params identical to before (no `sortBy`/`sortDir` keys); asc/desc/none cycle; page resets to 1; export carries the sort; embedded lists keep local state; tables without `onSortChange` unchanged.
- **No browser testing** (the developer checks the screens).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main` (a push to frontend `main` redeploys production). Never connect to production.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-M1-frontend-codex.md` (not committed): Status · Files changed · DataTable (opt-in, how) · Per screen (sortBy ids, export, embedded behaviour) · Mobile sort control · Build/lint results.
Then reply in chat with just the Status line and the report path.
