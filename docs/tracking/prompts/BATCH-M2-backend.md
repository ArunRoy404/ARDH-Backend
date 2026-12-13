# Codex task — Batch M2, BACKEND (Server-side column sorting for the remaining lists)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client request R3-06, round 2. Round 1 (M1) is done: read `docs/list-sorting.md` and `Application/Common/Utilities/ListSorting.cs` first and **reuse that helper and those rules exactly** (whitelisted `sortBy` = frontend column ids, `sortDir` asc|desc, sort before paging, nulls/empty last, natural order for flat numbers, stable ties via the existing default order then Id, related-name maps loaded for all filtered rows only when that column is sorted, invalid input → 400 with the allowed list, **no `sortBy` → exactly today's output**).

## Lists in M2
| Screen | List endpoint | Export | Service (default order today) | Frontend column file (read-only) |
|---|---|---|---|---|
| Owners | `GET /api/owners` | `download-xlsx` | `OwnerService.GetPaginated` (~21), `ExportToXlsx` (~75) | `ownerColumns.jsx` |
| Vendors | `GET /api/vendors` | — | `VendorService.GetPaginated` (~23, CreatedAt desc) | `vendorColumns.jsx` |
| Equipment | `GET /api/equipment` | `download-xlsx` | `EquipmentService.GetPaginated` (~27, CreatedAt desc), `ExportToXlsx` (~108) | `equipmentColumns.jsx` |
| Maintenance | `GET /api/maintenance` | `download-xlsx` | `MaintenanceRequestService.GetPaginated` (~33, CreatedAt desc), `ExportToXlsx` (~156) | `maintenanceColumns.jsx` |
| AMC Contracts | `GET /api/amc-contracts` | — | `AmcContractService.GetPaginated` (~27, CreatedAt desc) | `amcContractsColumns.jsx` |
| Users | `GET /api/users` | — | `UserService.GetPaginated` (~56) | `userColumns.jsx` |
| Reports — income | `GET /api/reports/income` | `GET /api/reports/export?type=income` | `ReportService.GetIncomeReport` (~27) → `IncomeRecordService` | `reportColumns.jsx` (income column set) |
| Reports — expenses | `GET /api/reports/expenses` | `GET /api/reports/export?type=expenses` | `ReportService.GetExpenseReport` (~46) → `ExpenseRecordService` | `reportColumns.jsx` (expense column set) |

Frontend repo: `C:\Users\ROY\Desktop\works\ardh-frontend` — **read only**. Use each column file's `accessorKey`/`id` as the `sortBy` names; skip actions, selection, attachment and image columns. The **Reports page uses its own ids** (e.g. `tenant`, `date`, `method`, `category`, `description`) that differ from the Income/Expenses screens: give the report endpoints their own whitelist and map each id to the matching value (reuse the M1 income/expense selectors where they exist; add e.g. tenant name if needed). The **combined** report export (`type=combined`, ledger by date) keeps its current order and ignores sorting — document that.

Find the export endpoint names in the controllers (`OwnerController`, `EquipmentController`, `MaintenanceController`, `ReportsController`); callers inside the backend must keep working (new parameters optional, at the end).

## Changes
1. Add optional `sortBy`/`sortDir` to the 8 list endpoints and the 5 exports above (service + interface + controller with Swagger remarks listing allowed values). Use `ListSorting`.
2. Extend `docs/list-sorting.md` with the M2 endpoints and their allowed values (and the combined-export note).
3. Do not change filters, search, paging limits, response shapes, M1 endpoints' behaviour, or the frontend.

## Checks
- `dotnet build`: 0 errors, no new warnings. No migration files.
- Harness in ignored `obj/` (EF InMemory fixtures + read-only local DB like M1; **never production**; no test projects/packages; no writes):
  - **No sortBy → list pages, counts and exports identical** to pre-M2 copies for all 8 lists (with/without filters/search), including the combined report export.
  - Every allowed `sortBy` asc/desc per list: page 1 + page 2 = fully sorted set; nulls last; stable ties; name-column sorts correct beyond page 1.
  - Export order = list order for the same sort; invalid input → 400 with allowed list.
  - M1 endpoints unchanged (spot-check no-sort and one sort per M1 list).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. Do not edit the frontend repo. **No browser testing.** Never connect to production. No writes to the local DB.

## Report
Write `docs/tracking/reports/BATCH-M2-backend-codex.md` (not committed): Status · Files changed · Per list: allowed `sortBy` values and mapping · Exports · Default-order proof · Checks run and results.
Then reply in chat with just the Status line and the report path.
