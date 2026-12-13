Status: COMPLETE ? implemented; build passes; lint unchanged at 22 baseline problems; ready for review.

# Batch M2 frontend Codex report

Date: 2026-12-14
Frontend branch: `roy`. Confirmed a clean tree before starting. All changes are uncommitted and unstaged. No commits, pushes, production connections, browser, screenshot, or visual testing. No new packages or backend implementation changes.

## Implementation

Reused the existing M1 `DataTable` opt-in props, `useListSorting`, `sortEmbeddedRecords`, and `MobileSortControl`. Shared M1 components/helpers and existing M1 screens are unchanged.

API lists store `sortBy`/`sortDir` with empty defaults in their existing URL filters. The shared hook resets page to 1 and omits both request parameters for default/invalid-column sorting. Headers cycle ascending ? descending ? default. Mobile controls appear above cards and use the same state as desktop tables. Action columns are explicitly non-sortable; the existing DataTable selection column remains non-sortable.

## Per screen

| Screen | Enabled sortBy IDs | Export | Embedded behavior |
|---|---|---|---|
| Owners | `fullName`, `phone`, `email`, `city`, `status` | `/owners/download-xlsx` receives the same sort | Standalone URL state; no embedded usage found |
| Vendors | `name`, `company`, `phone`, `service`, `status` | None | Standalone URL state; no embedded usage found |
| Equipment | `name`, `type`, `building`, `brand`, `status` | `/equipment/download-xlsx` receives the same sort | URL state on `/equipment`; local filters/sort if embedded elsewhere |
| Maintenance | `title`, `category`, `building`, `flat`, `priority`, `vendor`, `status` | `/maintenance/download-xlsx` receives the same sort; apartment export remains hidden | Local filters/sort on detail pages; apartmentId remains in requests; main `/maintenance` uses URL state |
| AMC Contracts | `amcCode`, `title`, `type`, `equipment`, `vendor`, `frequency`, `amount`, `status` | None | Standalone URL state; no embedded usage found |
| User Management | `name`, `phone`, `email`, `city`, `role`, `receiveEmailNotifications`, `status` | None | Standalone URL state; no embedded usage found |
| Reports income | `type`, `amount`, `building`, `flat`, `date`, `method`, `status` | `/reports/export?type=income` receives the same sort | Page owns sorting; passes it through ReportsList and ReportTable |
| Reports expenses | `category`, `description`, `amount`, `building`, `vendor`, `date`, `status` | `/reports/export?type=expenses` receives the same sort | Page owns sorting; passes it through ReportsList and ReportTable |

All enabled IDs match `docs/list-sorting.md`, including explicit vendor `company`/`service` and equipment `building` IDs. Reports type changes clear sorting, including shared IDs such as amount/date/status. Requests suppress the previous type's sort during a type transition. Combined export and report stats receive no sorting parameters. Income Tenant is explicitly non-sortable; its existing tenantName mapping is unchanged.

Building Details already passes data/isLoading to MaintenanceList, whose existing signature accepts only apartmentId and performs its own query. This pre-existing data-scoping behavior was not changed in this sorting task. Its sort/filter state is now local because it is embedded.

## Browser-sorted tables

?Browser-sorted? here describes application behavior; no browser was launched or used for testing.

- Owner properties: sorting is local in OwnerPropertiesList so cards and table share the same order. `sortEmbeddedRecords` sorts the complete loaded, search-filtered set before each existing 10-row pagination slice. Search/sort changes reset both paginators through their component keys. Sortable IDs: `flatNumber`, `buildingName`, `apartmentType`, `expectedRent`, `status`; actions are disabled. The new reusable `ownerPropertySortingHelpers.js` matches legacy field fallbacks, numeric rent, and occupancy derived from currentTenantId. The existing ownerId/pageSize=100 API loading is unchanged.
- Flat Charge History: local `useState` sorting applies after the existing type filter using `sortEmbeddedRecords`. Sortable IDs: `chargeType`, `amount`, `effectiveFrom`, `effectiveTo`, `isCurrent`. The type filter and edit/delete behavior are retained; the actions column is non-sortable. Raw amounts and ISO dates sort before rendering; null/open end dates sort last. No URL or API changes.

## Validation

- `npm.cmd run build`: PASS, exit 0 (Vite production build).
- `npm.cmd run lint`: exit 1 with the existing 22 problems (7 errors, 15 warnings), all React Hooks rules. No new problems. A programmatic ESLint comparison against HEAD for every modified/new file confirmed identical rule/severity diagnostics: 0 errors and 2 warnings before and after, both warnings in ReportsPage.
- `git diff --check`: PASS.
- Local Node/AST checks: PASS for all eight API view whitelists; disabled actions/Tenant; empty sort omission; unchanged pre-existing list/export request object properties after excluding the added sort spread; three-state sorting cycle; default order preservation; numeric rent/amount, natural flat order, occupancy status, chronological dates, and null-last ordering.
- Code review: sort props reach each DataTable, mobile and desktop share sorting, sorted export params follow list params, combined export/stats are unsorted, embedded state stays local, and selection reset keys include sort changes. M1 screens and unrelated tables are untouched.
- No API calls or production access were used for validation. Screen review remains for the developer/client as instructed.

## Files changed

- `src/components/AmcContracts/AmcContractsList/AmcContractsList.jsx`
- `src/components/AmcContracts/AmcContractsList/AmcContractsTable.jsx`
- `src/components/ApartmentDetails/ApartmentChargeHistory.jsx`
- `src/components/DataTableColumns/amcContractsColumns.jsx`
- `src/components/DataTableColumns/equipmentColumns.jsx`
- `src/components/DataTableColumns/maintenanceColumns.jsx`
- `src/components/DataTableColumns/ownerColumns.jsx`
- `src/components/DataTableColumns/ownerPropertiesColumns.jsx`
- `src/components/DataTableColumns/reportColumns.jsx`
- `src/components/DataTableColumns/userColumns.jsx`
- `src/components/DataTableColumns/vendorColumns.jsx`
- `src/components/Equipment/EquipmentList/EquipmentList.jsx`
- `src/components/Equipment/EquipmentList/EquipmentTable.jsx`
- `src/components/Maintenance/MaintenanceList/MaintenanceList.jsx`
- `src/components/Maintenance/MaintenanceList/MaintenanceTable.jsx`
- `src/components/OwnerDetails/OwnerPropertiesList.jsx`
- `src/components/OwnerDetails/OwnerPropertiesTable.jsx`
- `src/components/Owners/OwnersList/OwnerTable.jsx`
- `src/components/Owners/OwnersList/OwnersList.jsx`
- `src/components/Reports/ReportsList/ReportTable.jsx`
- `src/components/Reports/ReportsList/ReportsList.jsx`
- `src/components/UserManagement/UserManagementList/UserManagementList.jsx`
- `src/components/UserManagement/UserManagementList/UserTable.jsx`
- `src/components/Vendors/VendorsList/VendorTable.jsx`
- `src/components/Vendors/VendorsList/VendorsList.jsx`
- `src/pages/dashboard/ReportsPage.jsx`
- `src/utils/ownerPropertySortingHelpers.js`

Report only outside the frontend repo: `docs/tracking/reports/BATCH-M2-frontend-codex.md` in ARDH-Backend.
