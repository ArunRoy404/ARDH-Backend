## Status

Done

## Commits

`ce47b10 Add bulk delete to five module lists`

## Files changed

- `src/components/DataTable/DataTable.jsx` adds the optional controlled selection column.
- `src/components/shared/BulkDeleteBar/BulkDeleteBar.jsx` adds the selection count, Clear action, and password confirmation.
- `src/hooks/income.hook.js` adds the income bulk-delete mutation.
- `src/hooks/expense.hook.js` adds the expense bulk-delete mutation.
- `src/hooks/maintenance.hook.js` adds the maintenance bulk-delete mutation.
- `src/hooks/equipment.hook.js` adds the equipment bulk-delete mutation.
- `src/hooks/amcContracts.hook.js` adds the AMC contract bulk-delete mutation.
- `src/components/Income/IncomeList/IncomeList.jsx` manages selection and the bulk toolbar on the Income page.
- `src/components/Income/IncomeList/IncomeTable.jsx` forwards income selection props to `DataTable`.
- `src/components/Expenses/ExpensesList/ExpensesList.jsx` manages selection and the bulk toolbar on the Expenses page.
- `src/components/Expenses/ExpensesList/ExpenseTable.jsx` forwards expense selection props to `DataTable`.
- `src/components/Maintenance/MaintenanceList/MaintenanceList.jsx` manages selection and the bulk toolbar on the Maintenance page.
- `src/components/Maintenance/MaintenanceList/MaintenanceTable.jsx` forwards maintenance selection props to `DataTable`.
- `src/components/Equipment/EquipmentList/EquipmentList.jsx` manages selection and the bulk toolbar on the Equipment page.
- `src/components/Equipment/EquipmentList/EquipmentTable.jsx` forwards equipment selection props to `DataTable`.
- `src/components/AmcContracts/AmcContractsList/AmcContractsList.jsx` manages selection and the bulk toolbar on the AMC Contracts page.
- `src/components/AmcContracts/AmcContractsList/AmcContractsTable.jsx` forwards AMC contract selection props to `DataTable`.

## Spec mapping

- **B1** defaults selection to off. Opted-in tables use the shared checkbox and controlled IDs, with `row.id` as the default ID. The header selects or clears the displayed rows and shows a mixed state when some are selected. Checkbox cell clicks stop propagation, and the selection column is omitted from the Columns menu.
- **B2** shows the count, Clear, and Delete selected. The destructive action opens one `CommonDeleteDialog` with the record count and module label, and confirmation forwards the admin password. The bar blocks selections over 100 from submitting, while the header can still select every displayed row.
- **B3** sends `{ ids, password }` in the JSON body, reads the wrapped result, and uses `handleAPIPromise` to show the deleted count or API error. Partial results also show the specified failure-count warning. Each hook invalidates the same query key families as its corresponding single-delete hook.
- **B4** limits the toolbar and selection to the desktop table on each module's own route. Each list resets IDs when page, page size, search, or any filter value changes, and after any successful API response, including partial success. An invalid password leaves the selection available for retry.

| Module | B3 endpoint and invalidation | B4 selection and reset scope |
| --- | --- | --- |
| Income | `POST /api/income/bulk-delete` invalidates income, deleted history, dashboard, and reports. | `/income` desktop table, including resets on income type and status. The Apartment Details Income tab keeps its original table. |
| Expenses | `POST /api/expenses/bulk-delete` invalidates expenses, deleted history, dashboard, and reports. | `/expenses` desktop table, including resets on category, nature, and status. The Apartment Details Expenses tab keeps its original table. |
| Maintenance | `POST /api/maintenance/bulk-delete` invalidates maintenance, deleted history, and dashboard. | `/maintenance` desktop table, including resets on category, priority, and status. The Apartment Details and Building Details Maintenance tabs keep their original tables. |
| Equipment | `POST /api/equipment/bulk-delete` invalidates equipment, deleted history, maintenance, and AMC contracts. | `/equipment` desktop table, including resets on building, type, and status. |
| AMC Contracts | `POST /api/amc-contracts/bulk-delete` invalidates AMC contracts and deleted history. | `/amc-contracts` desktop table, including resets on contract type, status, vendor, and equipment. |

B1–B4 follow the specified behavior.

## Other DataTable users

The nine callers that omit `selectable` continue to receive the original columns, visibility menu, and row click behavior.

- `ApartmentChargeHistory`
- `ApartmentsTable`
- `OccupancyReportTable`
- `OwnerPropertiesTable`
- `OwnerTable`
- `ReportTable`
- `TenantTable`
- `UserTable`
- `VendorTable`

The three Apartment Details lists and the Building Details Maintenance list use the same opt-out behavior. The Buildings overview and Equipment Details have no `DataTable` caller and retain their existing UI.

## Lint / build

- `npm run lint` reported 29 errors and 15 warnings both before and after the changes. Targeted lint on the 17 changed files reported zero errors and the existing TanStack Table compatibility warning in `DataTable.jsx`.
- `npm run build` passed. Vite reported the existing unresolved `<path-to-image>` reference.
- Chromium smoke checks with mocked API responses covered all five module flows, including row clicks, keyboard selection and focus, the mixed header state, current-page select and clear, column visibility, selection resets, one password prompt, invalid-password retry, and successful removal. The checks also covered a partial result, the 100-record limit, mobile cards, the Tenants table, and the Apartment and Building Details tabs. The reviewer’s local acceptance run covers the live backend.

## Not changed but noticed

- The existing `CommonDeleteDialog` logs submitted form data, including the admin password, to the browser console. Its confirmation copy describes deletion as permanent, while the records use soft deletion. The dialog is outside the permitted file list.
- The existing Maintenance single-delete hook does not invalidate equipment queries, even though deleting a linked maintenance request can change the equipment status. Bulk deletion follows the requested cache invalidation parity.

## Open questions

None.
