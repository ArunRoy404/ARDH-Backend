# Batch 3 — Spec (for Codex)

Issue: **P-02** — Bulk delete with a single admin-password authorization
Background: [../ISSUES.md](../ISSUES.md) (P-02) · Plan: [../PLAN.md](../PLAN.md)

## Rules for the implementer

- Work on branch **`roy`**. Do not touch `main`. Do not push.
- Change **only** what your part lists. Anything else you think should change → put it in your report.
- **No database migrations, no entity/DbContext/configuration changes, no data scripts.**
- Match the surrounding code style. Stage only files you changed (`git add <paths>`), never `git add -A` / `git add .`.

## Agreed business rules (do not change)

- **Modules in scope (exactly 5):** Income, Expenses, Maintenance, Equipment, AMC Contracts. No other module gets bulk delete.
- **One password per bulk action**, sent in the request **body** (never in the URL).
- **Max 100 ids per request** (after removing duplicates).
- **Partial success:** each record is deleted on its own; failures don't block the others. The response reports how many were deleted and which failed and why.
- Each deleted record must end up exactly as if it had been deleted one at a time (soft delete, deleted-history row, activity where the single delete writes one, and the Maintenance → equipment "Operational" side effect) — **except notifications**: a bulk action sends **one summary notification**, not one per record.
- The existing single-record delete endpoints and their behaviour stay unchanged.

---

## Part A — Backend (`C:\Users\ROY\Desktop\works\ARDH-Backend`)

### A1. Shared models — new folder `src/CleanArchitecture.Shared/Models/BulkDelete/`
- `BulkDeleteRequest { List<Guid> Ids; string? Password }`
- `BulkDeleteResult { int Deleted; List<BulkDeleteFailure> Failed }` (initialize the list)
- `BulkDeleteFailure { Guid Id; string Reason }`

### A2. Admin password check — new `src/CleanArchitecture/Application/Common/Utilities/AdminPasswordHelper.cs`
`public static async Task<bool> IsValidAsync(IUnitOfWork unitOfWork, string? password)` — same logic the delete controllers use today: load the settings row, `false` if no settings or empty password, else `StringHelper.Verify(password, settings.AdminPassword)`. (Do **not** refactor the existing single-delete controllers to use it — out of scope.)

### A3. Endpoints — one per module controller
`[HttpPost("bulk-delete")]` on `IncomeController` (`/api/income/bulk-delete`), `ExpensesController` (`/api/expenses/bulk-delete`), `MaintenanceController` (`/api/maintenance/bulk-delete`), `EquipmentController` (`/api/equipment/bulk-delete`), `AmcContractController` (`/api/amc-contracts/bulk-delete`). Body: `BulkDeleteRequest`.
Order of checks:
1. `Ids` null/empty, or contains `Guid.Empty` → `400` `{ message: "Select at least one record." }` / `"Invalid record id."`
2. More than 100 distinct ids → `400` `{ message: "You can delete at most 100 records at a time." }`
3. Password invalid (`AdminPasswordHelper`) → `400` `{ message: "Invalid Admin password." }` (same text as single delete)
4. Call the service; return `Ok(result)` (`BulkDeleteResult`).
Add `SwaggerResponse` attributes and an XML summary like the neighbouring actions (`[I-xx]`-style tag optional).

### A4. Services — `IncomeRecordService`, `ExpenseRecordService`, `MaintenanceRequestService`, `EquipmentService`, `AmcContractService` (+ their interfaces)
- Add `Task<BulkDeleteResult> BulkDelete(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)` to each interface and service.
- **Refactor without changing single-delete behaviour:** move everything the current `Delete` does between "record loaded" and "notification sent" into a private method (e.g. `SoftDeleteAsync(<entity>, DateTime now, Guid userId, CancellationToken ct)`) — soft delete, side effects (Maintenance → equipment status), deleted-history row, `SaveChangesAsync`, and the activity call where the single delete has one (Income, Expenses). `Delete` = load-or-throw-NotFound → private method → existing notification (unchanged text/category).
- `BulkDelete`:
  1. De-duplicate ids, keep order.
  2. For each id: load the record. If it does not exist **or** `IsDeleted == true` → add failure `"Record not found or already deleted."` and continue. Otherwise call the private method and count it as deleted.
  3. If the private method throws: add a failure for this id with the exception message, add a failure `"Not processed because an earlier error stopped the bulk delete."` for every remaining id, and **stop the loop** (the change tracker may hold the failed changes — do not keep saving).
  4. After the loop, if `Deleted > 0`: send **one** notification with the same category the module's single delete uses, title `"<Module> Records Deleted"` (e.g. "Income Records Deleted", "Expense Records Deleted", "Maintenance Requests Deleted", "Equipment Deleted", "AMC Contracts Deleted"), detail `"<n> <module item plural> were deleted."`.
  5. Return the result.

### A5. Postman
Add a "Bulk delete" request for each of the 5 modules to `postman/Ardh_Postman_Collection.json` next to the module's existing delete request: `POST {{baseUrl}}/api/<module>/bulk-delete`, JSON body `{ "ids": ["<uuid>", "<uuid>"], "password": "<admin password>" }`, short description of limits and the result shape. Keep the JSON valid.

### Backend acceptance (reviewer runs locally; Codex: build only)
1. Per module: bulk-delete 3 records → `deleted: 3, failed: []`; each record soft-deleted with a deleted-history row; Income/Expenses: one activity per record; **exactly one** new notification.
2. Mixed ids: 2 valid + 1 random + 1 already deleted + 1 duplicate of a valid id → `deleted: 2`, 2 failures with the "not found or already deleted" reason, duplicate ignored.
3. Wrong password → 400, nothing deleted. 101 ids → 400. Empty list → 400.
4. Maintenance request (open, linked to equipment) bulk-deleted → equipment status becomes "Operational" (same as single delete).
5. Single `DELETE /api/<module>/{id}` still works exactly as before (record deleted, one notification).
6. Records deleted in bulk can be restored from Deleted History like any other.

---

## Part B — Frontend (`C:\Users\ROY\Desktop\works\ardh-frontend`)

### B1. Opt-in row selection — `src/components/DataTable/DataTable.jsx`
Used by 14 components, so selection must be **off by default** (no visual or behavioural change when not enabled).
- New optional props: `selectable` (default `false`), `selectedIds` (array), `onSelectedIdsChange(ids)`, `getRowId` (default `(row) => row.id`).
- When `selectable`: prepend a checkbox column using `src/components/ui/checkbox.jsx` — header checkbox selects/clears **all rows currently shown** (indeterminate when some are selected), each row has its own checkbox. Clicking a checkbox must not trigger `onRowClick` (stop propagation, like the `actions` column). The column is excluded from the column-visibility menu.
- Selection is controlled by the parent via `selectedIds` / `onSelectedIdsChange`.

### B2. Shared bar — new `src/components/shared/BulkDeleteBar/BulkDeleteBar.jsx`
Props: `count`, `itemLabel` (plural, e.g. "income records"), `onClear`, `onDelete(password)`, `isDeleting`. Renders "`<count>` selected", a "Clear" button and a destructive "Delete selected" button that opens the existing `CommonDeleteDialog` (itemName = `"<count> <itemLabel>"`, itemType = the module). On confirm → `onDelete(adminPassword)`. Renders nothing when `count === 0`.

### B3. Hooks — one per module hook file (`income.hook.js`, `expense.hook.js`, `maintenance.hook.js`, `equipment.hook.js`, `amcContracts.hook.js`)
`useBulkDelete<Module>()` → `POST /<module>/bulk-delete` with body `{ ids, password }` (no password in params/headers), via `handleAPIPromise` like the single-delete hooks. On success: toast `"<n> <items> deleted."`; if `failed.length > 0` also a warning toast `"<k> could not be deleted (already deleted or not found)."`. Invalidate **the same query keys** as that module's single-delete hook.

### B4. Lists — Income, Expenses, Maintenance, Equipment, AMC Contracts
In each `*List.jsx` (+ its `*Table.jsx` to pass the new props through to `DataTable`):
- Enable selection **only on the module's own page** (where the list uses persisted URL filters — i.e. not when embedded in an apartment/equipment details tab).
- Keep `selectedIds` in the list component; **clear the selection** when the page, page size, search or any filter changes, and after a successful bulk delete.
- Show `BulkDeleteBar` above the table (e.g. via the existing `toolbarLeft` slot) when something is selected.
- Desktop table only; the mobile card views do not get selection (out of scope).

### Frontend acceptance (reviewer runs in the local app)
1. On each of the 5 pages: checkboxes appear; select 2 rows → bar shows "2 selected"; Delete selected → one password prompt → records disappear, success toast, selection cleared.
2. Header checkbox selects all rows on the current page; again clears them; indeterminate when partially selected.
3. Clicking a checkbox does not open the details page; clicking elsewhere on the row still does.
4. Changing page / filter / search clears the selection.
5. Wrong password → error toast, nothing deleted, selection kept.
6. Other tables (Tenants, Apartments, Owners, Vendors, Users, Buildings, embedded tabs) look and behave exactly as before — no checkboxes.
7. `npm run build` passes; lint totals not worse than before (29 errors / 15 warnings, pre-existing).

## Report
Each part writes its own report (path in the prompt): Status · Commits · Files changed · Spec mapping per item · Build/lint · Not changed but noticed · Open questions.
