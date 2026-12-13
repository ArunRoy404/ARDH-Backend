# Codex task — Batch I1, BACKEND (Water tankers report: list, summary, export)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Read-only report — **no change to existing expense create/edit/bulk-upload/export behaviour.** Client request R3-02 (see `docs/tracking/STATUS.md`, `docs/tracking/ISSUES.md` → Round 3).

## Decisions (agreed with the developer)
- A tanker delivery = a non-deleted `ExpenseRecord` with `ExpenseHead == "Supplemental Water Supply"` **and** `SpecificItem == "Water Tanker"` (the only pair in `ReferenceLists`; since Batch F1 add/edit/bulk store this exact canonical spelling).
- All statuses are included; status is shown as a column.
- Access = same as Expenses. Put the routes **under `/api/expenses/water-tankers`** so `PermissionAuthorizationFilter` applies the existing `/api/expenses` rules unchanged (GET open to signed-in users like other expense reads; no filter change needed).

## Background (verified in code)
- Entity `Domain/Entities/ExpenseRecord.cs`: `ExpenseDate`, `Amount`, `Status`, `PaymentMethod`, `Reference`, `Description`, `VendorId`, `BuildingId`, `ApartmentId`, tanker fields `TankerNumber`, `TimeOfDelivery`, `DeliveryDriverName`, `ManagerInAttendance`, `LitersFilled` (int?).
- `ExpenseRecord`, `Vendor`, `Building`, `Apartment` have global soft-delete query filters (`ApplicationDbContext` ~lines 37–46).
- Reference list: `Application/Common/ReferenceData/ReferenceLists.cs` ~line 14 (`"Supplemental Water Supply"` → `"Water Tanker"`). Use these values from `ReferenceLists` (or constants next to them), not new hard-coded strings scattered in the service.
- Pattern to follow: `Web/Controller/OccupancyReportsController.cs` + `Application/Services/OccupancyReportService.cs` (list paginated, summary, XLSX via `XlsxHelper.BuildXlsx` / `XlsxHelper.ContentType`), registered in `Application/ConfigureServices.cs`.
- Name lookups pattern: `ExpenseRecordService.GetPaginated` (~line 33) loads building / apartment / vendor maps for the page.
- Note: the existing expense list uses `ExpenseDate <= endDate`, which drops entries later on the end day if a time is stored. **Do not change it**; the new report uses whole-day bounds (below).

## Changes
1. **Service** `IWaterTankerReportService` / `WaterTankerReportService` (Application), registered like the occupancy service. One private filter helper used by list, summary and export so all three always match:
   - Tanker head + item as above (case-insensitive match is fine).
   - `fromDate`, `toDate` **required**; `ExpenseDate >= fromDate.Date` and `ExpenseDate < toDate.Date.AddDays(1)` (whole "To" day). `fromDate > toDate` → 400 with a clear message (use the same exception style as `OccupancyReportService`).
   - Optional `buildingId` (empty Guid = no filter, like occupancy).
   - Order: `ExpenseDate` ascending, then `TimeOfDelivery` ascending, then `TankerNumber`.
2. **Row view model** `WaterTankerReportItemViewModel` (Shared, e.g. `Models/WaterTanker/`): `ExpenseId`, `ExpenseDate`, `BuildingId?`, `BuildingName?`, `ApartmentId?`, `FlatNumber?`, `TankerNumber?`, `TimeOfDelivery?`, `DeliveryDriverName?`, `ManagerInAttendance?`, `LitersFilled?`, `Amount`, `VendorId?`, `VendorName?`, `Status`, `PaymentMethod`, `Reference?`. Names resolved with lookup maps as in `ExpenseRecordService` (deleted building/vendor → null).
3. **Summary view model** `WaterTankerReportSummaryViewModel`: `DeliveryCount`, `TotalLiters` (sum of `LitersFilled`, nulls as 0), `TotalAmount`.
4. **Controller** `WaterTankerReportsController`, `[Authorize]`, `[Route("api/expenses/water-tankers")]`, Swagger annotations like the occupancy controller:
   - `GET /api/expenses/water-tankers?fromDate&toDate&buildingId&page=1&pageSize=10` → `PaginatedList<WaterTankerReportItemViewModel>` (pageSize clamped 1–100).
   - `GET /api/expenses/water-tankers/summary?fromDate&toDate&buildingId`
   - `GET /api/expenses/water-tankers/export?fromDate&toDate&buildingId` → file `water_tanker_report.xlsx`.
   - Make sure these routes do not clash with `ExpensesController`'s `{id:guid}` routes.
5. **Export columns** in this order: `ExpenseDate` (yyyy-MM-dd), `BuildingName`, `FlatNumber`, `TankerNumber`, `TimeOfDelivery` (yyyy-MM-dd HH:mm, empty if null), `DeliveryDriverName`, `ManagerInAttendance`, `LitersFilled`, `Amount` (`F2`), `VendorName`, `Status`, `PaymentMethod`, `Reference`. Nulls → empty cells. Then **one totals row** at the end: `TOTAL (n deliveries)` in the first column, total litres under `LitersFilled`, total amount (`F2`) under `Amount`, all other cells empty. With no matching rows, export the header row only (no totals row).
6. **Docs:** add `docs/water-tanker-report.md` (short, like `docs/occupancy-report.md`): what counts as a delivery, filters, endpoints, fields, export columns, access.
7. Do not change `ExpensesController`, `ExpenseRecordService`, `PermissionAuthorizationFilter`, bulk upload, templates, or any other module.

## Checks
- `dotnet build`: 0 errors, no new warnings.
- Local check (local DB at `http://localhost:5240`, or a throw-away harness in ignored `obj/` with in-memory fixtures; **never production**; no test projects/packages added):
  - Only tanker expenses appear (other heads/items, including other "Supplemental Water Supply"-like text, are excluded); deleted expenses excluded.
  - An expense on the "To" day with a time component is included; one the day after is not.
  - Building filter; empty Guid = no filter; `fromDate > toDate` → 400.
  - List total count, summary and export rows agree for the same filters; totals row correct; null litres count as 0.
  - Paging and ordering as specified.
  - Route check: `GET /api/expenses/water-tankers` is not captured by `ExpensesController` and `GET /api/expenses/{guid}` still works.
  - Leave no test data in the local DB (or report exactly what was added).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production.

## Report
Write `docs/tracking/reports/BATCH-I1-backend-codex.md` (not committed): Status · Files changed · Filter (where) · Endpoints · Export columns · Checks run and results.
Then reply in chat with just the Status line and the report path.
