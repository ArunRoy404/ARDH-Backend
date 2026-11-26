## Status

Partially done

## Commits

`2c7c605 Preserve list pagination when filters are unchanged`

## Files changed

- `src/hooks/useUrlFilters.js` compares normalized values before resetting pagination or writing filter state.
- `src/components/shared/CommonSearch/CommonSearch.jsx` suppresses mount-time search callbacks and echoes of values received through props.

## Spec mapping

- **A1** — Both modes compare nullish and empty values as equivalent and compare other values as strings. A real filter change resets the page when the update omits `page`. A normalized no-op skips URL and memory writes in persist mode and returns the existing state object in local mode. The hook comment documents the reset condition. No deviation.
- **A2** — The search field starts with its current value recorded in a ref. The value-resync effect records incoming defined values and synchronizes the form as before. Search emits only when the debounced value matches the current field and differs from the last emitted or received value. No deviation.

## Lint / build

- `npm run lint` failed with 29 errors and 15 warnings, the same totals as before the edits. All errors are outside the two allowed files. Examples include `react-hooks/rules-of-hooks` in `DashboardStat.jsx`, `no-unused-vars` in `OwnerPropertiesList.jsx`, and `no-undef` in `vite.config.js`. Targeted lint passed with zero errors and the existing React Hook Form `watch()` warning.
- `npm run build` passed. Vite warned that it could not resolve the literal `<path-to-image>` reference at build time.

## Callers checked

- Both `useUrlFilters` and `CommonSearch` — `AmcContractsList`, `ApartmentsList`, `BuildingsPage`, `EquipmentList`, `ExpensesList`, `IncomeList`, `MaintenanceList`, `OwnersList`, `TenantsList`, `UserManagementList`, and `VendorsList`. Each passes the existing search value and uses the callback for filter updates. None relied on the mount-time call.
- `useUrlFilters` — `NotificationsPage`, `OccupancyReportsPage`, `ReportsPage`, and `SettingsDeletedHistory`.
- `CommonSearch` — `OwnerPropertiesList`, which supplies no `onSearch` callback.

## Not changed but noticed

- A focused Chrome check with the real hook, search component, router, and memory store passed Back and sidebar navigation, page 3 on refresh, search and status resets, clear filters, explicit page handling, no-op updates, and isolation between local list instances. The acceptance checks on each authenticated dashboard page with real records remain unverified.
- `OwnerPropertiesList` renders a search input without wiring it to the properties list.

## Open questions

None.
