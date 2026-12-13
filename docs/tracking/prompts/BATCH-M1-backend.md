# Codex task — Batch M1, BACKEND (Server-side column sorting for the main lists)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client request R3-06, round 1 of 2 (M1 = main screens; M2 = the rest later).

## Decisions (agreed with the developer, 2026-12-14)
- Lists are paged on the server, so sorting is done **on the server, before paging**.
- New optional query parameters **`sortBy`** and **`sortDir`** (`asc` | `desc`, default `asc` when `sortBy` is given).
- **No `sortBy` → exactly today's order and output** (must be proven).
- **The XLSX export follows the same sort** as the list (same parameters).
- Every data column of the screen is sortable, including calculated ones. Not sortable: actions, selection checkboxes, attachment links.
- `sortBy` values are a **fixed whitelist per list** = the frontend column ids (below). Unknown `sortBy` or `sortDir` → 400 `"Cannot sort by 'x'. Allowed: a, b, c."`.

## Lists in M1 (list endpoint + its export)
| Screen | List | Export | Service | Frontend column file (read-only reference) |
|---|---|---|---|---|
| Income | `GET /api/income` | `GET /api/income/download-xlsx` | `IncomeRecordService.GetPaginated` (~31, default `PaymentDate` desc), `ExportToXlsx` (~668) | `ardh-frontend/src/components/DataTableColumns/incomeColumns.jsx` |
| Expenses | `GET /api/expenses` | `GET /api/expenses/download-xlsx` | `ExpenseRecordService.GetPaginated` (~33, `ExpenseDate` desc), `ExportToXlsx` (~594) | `expenseColumns.jsx` |
| Apartments | `GET /api/apartments` | `GET /api/apartments/download-xlsx` | `ApartmentService.GetPaginated` (~27), `ExportToXlsx` (~120) | `apartmentColumns.jsx` (also used by the owner page) |
| Tenants | `GET /api/tenants` | `GET /api/tenants/download-xlsx` | `TenantService.GetPaginated` (~25), `ExportToXlsx` (~112) | `tenantColumns.jsx` |
| Occupancy | `GET /api/occupancy-reports` | `/export` | `OccupancyReportService` (rows built in memory; default building, flat) | `occupancyReportColumns.jsx` |
| Variance (monthly) | `GET /api/occupancy-reports/variance` | `/variance/export` | `OccupancyReportService` (default building, flat, month) | `varianceReportColumns.jsx` |
| Water tankers | `GET /api/expenses/water-tankers` | `/export` | `WaterTankerReportService` (default date, time, tanker no.) | `waterTankerReportColumns.jsx` |

Frontend repo path: `C:\Users\ROY\Desktop\works\ardh-frontend` — **read only**, do not edit it. Use each column file's `accessorKey` / `id` values as the `sortBy` names (skip actions/selection/attachment columns). If a column shows a value derived on the frontend (e.g. occupancy `occupancyRate` = occupied ÷ report days, `building`/`flat` renamed fields), sort by the same underlying value on the backend and list the mapping in the report.

Callers that must keep working unchanged: `ReportService.GetIncomeReport` / `GetExpenseReport` and their export (pass no sort → today's behaviour). Add the new parameters as optional with defaults at the end.

## Changes
1. **One shared helper** (e.g. `Application/Common/Utilities/ListSorting.cs`): takes the rows, `sortBy`, `sortDir`, a per-list dictionary `sortBy → key selector`, and the list's existing default ordering. Rules:
   - No `sortBy` → return the existing default order untouched.
   - Ties → then the existing default order, then `Id`, so paging is stable.
   - Strings compared case-insensitively; **flat numbers and tanker numbers in natural order** (2, 10, 101 — not 10, 101, 2).
   - Null / empty values **last** in both directions.
   - Invalid `sortBy` / `sortDir` → `BadRequestException` with the allowed list (case-insensitive match on input).
2. **Each list:** sort the full filtered set **before** `Skip/Take`. Where a sortable column is a name from another table (building, flat, owner, tenant, vendor, created-by user, etc.), load that name map for **all filtered rows only when that column is the sort key** (keep today's page-only lookups otherwise).
3. **Each export:** accept `sortBy` / `sortDir` and use the same helper and keys as its list.
4. Controllers: `[FromQuery] string? sortBy = null, [FromQuery] string? sortDir = null` on the 7 list and 7 export endpoints; Swagger remarks list the allowed `sortBy` values.
5. Docs: `docs/list-sorting.md` — parameters, rules, and the allowed `sortBy` values per endpoint.
6. Do not change filters, search, paging limits, response shapes, any other endpoint, or the frontend.

## Checks
- `dotnet build`: 0 errors, no new warnings. No migration files.
- Harness in ignored `obj/` (EF InMemory fixtures + read-only local DB like K2/L1; **never production**; no test projects/packages; no writes):
  - **No sortBy → list pages, counts and exports identical** to the pre-M1 service copies for all 7 lists (with and without filters/search), and `ReportService` income/expense report + export identical.
  - Every allowed `sortBy` in `asc` and `desc` for every list: order correct across page boundaries (page 1 + page 2 together = the fully sorted set), nulls last, ties stable, natural order for flat/tanker numbers, case-insensitive strings.
  - Name-column sort (e.g. building, owner, tenant, vendor) correct when the names are not on the first page.
  - Export order = list order for the same sort.
  - Invalid `sortBy` / `sortDir` → 400 with the allowed list.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. Do not edit the frontend repo. **No browser testing.** Never connect to production. No writes to the local DB.

## Report
Write `docs/tracking/reports/BATCH-M1-backend-codex.md` (not committed): Status · Files changed · Shared helper (rules) · Per list: allowed `sortBy` values and what each maps to · Exports · Default-order proof · Checks run and results.
Then reply in chat with just the Status line and the report path.
