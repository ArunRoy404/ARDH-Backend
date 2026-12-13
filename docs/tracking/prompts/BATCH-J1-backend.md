# Codex task — Batch J1, BACKEND (ARDH lease start date on apartments)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. Client request R3-03 (see `docs/tracking/STATUS.md`, `docs/tracking/ISSUES.md` → Round 3).

**One schema-only migration is approved** (developer, 2026-12-14): add **one nullable `date` column** `lease_start_date` to `apartments`. Nothing else in the database may change. Read `DEPLOYMENT_SAFETY.md` first.

## Decisions (agreed with the developer)
- New optional apartment field **`LeaseStartDate`** (`DateTime?`, date only) = the day ARDH took the flat over from the owner. UI label later: "ARDH Lease Start". Not the tenant's lease start (`Tenant.LeaseStartDate` is a different thing — do not touch it).
- **Optional.** A flat with no lease start behaves exactly as today everywhere.
- **Existing data is never changed.** No data migration, no back-fill, no `UPDATE`. Existing income dated before a flat's lease start stays as it is.
- **Income rule:** apartment income with `PaymentDate.Date < apartment.LeaseStartDate` is rejected on **create** (screen and bulk upload) and on **update only when the payment date or the flat changes**. Editing an old record without changing its date/flat (amount, notes, status, etc.) must still work. Status-only updates are never blocked.
- **Tenants are not blocked** by this date.
- **Occupancy report:** for a flat with a lease start, days before it are outside that flat's report (neither occupied nor vacant).

## Background (verified in code)
- Entity `Domain/Entities/Apartment.cs`; EF config `Infrastructure/Data/Configurations/ApartmentConfiguration.cs` (snake_case column names; date-only columns use `.HasColumnType("date")`, e.g. `TenantConfiguration` `lease_start_date`). Latest migration: `20260922143413_FixDateOnlyColumns`.
- Requests: `CleanArchitecture.Shared/Models/Apartment/ApartmentCreateRequest.cs`, `ApartmentUpdateRequest.cs`; validators `Web/Validations/ApartmentCreateRequestValidation.cs`, `ApartmentUpdateRequestValidation.cs`; view model `Shared/Models/Apartment/ApartmentViewModel.cs`.
- `Application/Services/ApartmentService.cs`: `GetPaginated` (~27), `ExportToXlsx` (~119, own header list ~179), `GetById` (~207), `Create` (~286), `Update` (~389, full replacement of fields from the request).
- Income: `Application/Services/IncomeRecordService.cs` `Create` (~221; apartment loaded ~242) and `Update` (~315; apartment loaded ~340; change detection ~355). `UpdateStatus` (~518) must stay unaffected.
- Bulk upload `Application/Services/BulkUploadService.cs`: income rows go through `_incomeRecordService.Create` (~707) → the service rule covers bulk income automatically (confirm and make sure the row error message is clear). Apartments: required headers (~629), `ParseApartment` (~751 area), template headers (~1417).
- Occupancy: `Application/Services/OccupancyReportService.cs` `BuildReportItems` (~103): `rangeStart`, `clampedTo`, `totalReportDays`, timeline/gaps per apartment; summary `TotalReportDays = items[0].TotalReportDays` (~56).

## Changes
1. **Entity + EF:** `public DateTime? LeaseStartDate { get; set; }` on `Apartment`; config `.HasColumnName("lease_start_date").HasColumnType("date")`, not required.
2. **Migration** `AddApartmentLeaseStartDate` via `dotnet ef migrations add`. `Up` must contain **only** `AddColumn<DateTime>(name: "lease_start_date", table: "apartments", type: "date", nullable: true)`; `Down` only the matching `DropColumn`. No other operations, no SQL. Model snapshot updated accordingly. Apply it to the **local** DB only and confirm row counts in `apartments` and `income_records` are unchanged.
3. **Requests/validators:** `DateTime? LeaseStartDate` on create and update requests. Optional; if set, it must not be in the future (today allowed). Store `.Date`.
4. **ApartmentService:** set it on create/update; return it in `ApartmentViewModel` from `GetPaginated` and `GetById`. Add `LeaseStartDate` as the **last** column of the apartment XLSX export (`yyyy-MM-dd`, empty if null). Other services that build an `ApartmentViewModel` for nested display may leave it null — do not touch them.
   - Note for safety: `Update` replaces fields from the request, so a request without `leaseStartDate` clears it. That is acceptable because the J2 frontend form always sends it and both parts are deployed together — but state this in the Swagger remarks of the update endpoint.
5. **Income rule** in `IncomeRecordService` (one private helper used by Create and Update), only when the record has an apartment with a lease start:
   - Create: reject if `paymentDate.Date < apartment.LeaseStartDate.Value`.
   - Update: reject only if (`paymentDate.Date != record.PaymentDate.Date` or `request.ApartmentId != record.ApartmentId`) **and** the new date is before the (new) flat's lease start.
   - Message: `"Income for flat {FlatNumber} cannot be dated before its ARDH lease start ({dd/MM/yyyy})."` via `IncomeRecordException.BadRequestException`.
   - Keep the existing checks (occupied flat, duplicate) and their order otherwise unchanged.
6. **Bulk upload, apartments:** optional column `LeaseStartDate` added at the **end** of the apartments template headers; parsed with the same strict date parsing used for other optional dates; empty = null; future date = row error. Files made from the old template (no such column) must still upload exactly as before. Do **not** add it to the required headers. Update the template's valid-values/help sheet if it lists columns.
7. **Occupancy report** (`BuildReportItems`):
   - Per apartment: `aptStart = max(rangeStart, apartment.LeaseStartDate ?? rangeStart)`. If `aptStart > clampedTo` the flat is **left out** of the report (not under ARDH in that period).
   - Use `aptStart..clampedTo` for that flat's lease clipping, timeline/gaps, `TotalReportDays`, occupied/vacant days, durations (`GetCalendarDurationFromDayCount(aptStart, …)`), expected and vacancy rent.
   - Received rent: count only rent with `PaymentDate.Date >= aptStart` for that flat (consistent with the window; old pre-lease income is not deleted, just outside this flat's report window).
   - Summary `TotalReportDays`: the full range day count (`rangeStart..clampedTo`), no longer `items[0]`. Totals otherwise unchanged.
   - Flats with **no** lease start: results must be **identical to today** (prove it with a before/after comparison).
8. **Docs:** `docs/occupancy-report.md` — one short section on lease start; mention the income rule in the income API docs if such a doc exists.
9. Do not change tenants, expenses, the dashboard, `ApartmentChargeHistory`, or any other module.

## Checks
- `dotnet build`: 0 errors, no new warnings.
- Migration file reviewed: only the one `AddColumn`/`DropColumn`. Applied locally; `apartments` and `income_records` row counts identical before/after; existing apartments have `lease_start_date = NULL`.
- Local checks (**local DB or a throw-away harness in ignored `obj/`; never production**; no test projects/packages):
  - Apartment create/update/get with and without lease start; future date rejected; export last column.
  - Income create before / on / after lease start; update of an old pre-lease record changing only amount → allowed; changing its date to another pre-lease date → rejected; moving it to a flat whose lease start is later → rejected; status update → allowed; flat without lease start → unchanged behaviour.
  - Bulk: apartments file with the new column (valid, empty, future) and an **old-template file without the column** → same result as before; income bulk row before lease start → row error with the message.
  - Occupancy: flats without lease start identical before/after; lease start inside the range (days, rents, received rent start at lease start); lease start after the range → flat left out; summary `TotalReportDays` = range days.
  - Leave no test data in the local DB (or report exactly what was added and removed).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production. No data-changing SQL in the migration.

## Report
Write `docs/tracking/reports/BATCH-J1-backend-codex.md` (not committed): Status · Files changed · Migration (full Up/Down) · Income rule (where, messages) · Bulk upload · Occupancy changes · Before/after comparison · Checks run and results.
Then reply in chat with just the Status line and the report path.
