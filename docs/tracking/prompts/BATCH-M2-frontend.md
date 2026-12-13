# Codex task — Batch M2, FRONTEND (Column sorting on the remaining tables)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. **No new packages.** Client request R3-06, round 2. Backend M2 is done — API reference: `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\list-sorting.md` (allowed `sortBy` per endpoint).

**M1 already built the pattern — reuse it exactly, do not re-invent:** `DataTable` opt-in props `sorting` / `onSortChange`, `src/hooks/useListSorting.js`, `src/utils/listSortingHelpers.js` (`cycleSorting`, `getSortParams`, `sortEmbeddedRecords`), `src/components/shared/MobileSortControl.jsx`, `enableSorting: false` on non-data columns. Same rules: ▲ → ▼ → default, sort in the URL (`sortBy`/`sortDir` defaults `""`), page resets to 1, **no sort → no sort params sent**, export follows the sort, mobile "Sort by" control above cards.

## Server-sorted screens (API)
| Screen | List component | Column file | Export |
|---|---|---|---|
| Owners | `components/Owners/OwnersList/OwnersList.jsx` (+ table) | `ownerColumns.jsx` | owners download |
| Vendors | `components/Vendors/VendorsList/VendorsList.jsx` | `vendorColumns.jsx` | — |
| Equipment | `components/Equipment/EquipmentList/EquipmentList.jsx` | `equipmentColumns.jsx` | equipment download |
| Maintenance | `components/Maintenance/MaintenanceList/MaintenanceList.jsx` | `maintenanceColumns.jsx` | maintenance download |
| AMC Contracts | `components/AmcContracts/AmcContractsList/AmcContractsList.jsx` | `amcContractsColumns.jsx` | — |
| User Management | `components/UserManagement/UserManagementList/UserManagementList.jsx` | `userColumns.jsx` | — |
| Reports (income / expenses) | `pages/dashboard/ReportsPage.jsx` + `components/Reports/ReportsList/ReportsList.jsx` | `reportColumns.jsx` | `/reports/export?type=income|expenses` (combined export: no sort params) |

- Some of these lists may also be embedded elsewhere with `persist: false` (e.g. maintenance/equipment on detail pages): keep local state there, as M1 did.
- Reports: income and expense views have different column ids; switching report type clears the sort.
- **Reports income "Tenant" column: set `enableSorting: false`.** It is blank today (existing bug: the page reads `tenantName`, which the API does not send — logged separately, do not fix it here).

## Browser-sorted small tables (all rows already loaded)
- Owner page → properties table (`components/OwnerDetails/OwnerPropertiesTable.jsx`, `ownerPropertiesColumns.jsx`, data from `useApartments({ ownerId, pageSize: 100 })`).
- Flat → Charge History tab (`components/ApartmentDetails/ApartmentChargeHistory.jsx`, `apartmentChargeHistoryColumns.jsx`; keep its type filter and actions column non-sortable).
Use `sortEmbeddedRecords` with local state (not the URL). No API change.

## Checks
- `npm run build` passes; `npm run lint` — no new problems (baseline 22). Use `npm.cmd` if PowerShell blocks `npm.ps1`.
- Code check per screen: no sort → request params identical to before; sortBy ids match `docs/list-sorting.md`; export carries the sort; embedded lists keep local state; M1 screens and other tables unchanged.
- **No browser testing** (the developer checks the screens).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main` (a push to frontend `main` redeploys production). Never connect to production.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-M2-frontend-codex.md` (not committed): Status · Files changed · Per screen (sortBy ids, export, embedded behaviour) · Browser-sorted tables · Build/lint results.
Then reply in chat with just the Status line and the report path.
