# Codex task — Batch K1, BACKEND (Dated rent / maintenance / water ranges per flat: API, rules, bulk upload)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client request R3-04 (see `docs/tracking/STATUS.md`, `docs/tracking/ISSUES.md` → Round 3). This is part 1 of 3: K1 = ranges API + rules + bulk upload. **The occupancy report is NOT changed in K1** (that is K2).

## Decisions (agreed with the developer, 2026-12-14)
- Each flat has dated ranges per charge type (`Rent`, `Maintenance`, `Water`) in the **existing** `ApartmentChargeHistory` table (`apartment_charge_history`: id, apartment_id, charge_type, amount, effective_from, effective_to, created_at). Staff can add, edit and delete ranges; existing rows are kept as they are and become editable. **We never change data ourselves** — only staff actions through the API.
- **Rules per flat + charge type:** ranges must **not overlap**; **gaps are allowed**; at most **one open-ended range** (`EffectiveTo = null`). Dates are whole days (`.Date`), `EffectiveTo >= EffectiveFrom`. Amount `>= 0`. Future-dated ranges are allowed.
- **Sync with the flat's fields** (`Apartment.ExpectedRent` / `MaintenanceCharge` / `WaterCharge`): when a range that **covers today** is added or its amount/dates are edited, set the flat's matching field to that range's amount (directly — do not create another history row). Editing the flat form keeps creating ranges automatically as today (`ApplyChargeHistoryChangeAsync`), but must respect the no-overlap rule (see change 5).
- **Access:** same as editing apartments (routes under `/api/apartments/...`, so the existing `apartments` permission rules apply). **Delete needs the admin password** in the `X-Admin-Password` header, like other deletes.

## Background (verified in code)
- Entity `Domain/Entities/ApartmentChargeHistory.cs`; EF config `Infrastructure/Data/Configurations/ApartmentChargeHistoryConfiguration.cs` (charge_type stored as string; dates `date`; index on apartment_id + charge_type + effective_from). No soft-delete column → delete is a hard delete of that row.
- Enum `CleanArchitecture.Shared/Enums/ApartmentChargeType.cs` (`Rent`, `Maintenance`, `Water`).
- View model `Shared/Models/ApartmentChargeHistory/ApartmentChargeHistoryViewModel.cs` (no `Id` today).
- `Application/Services/ApartmentService.cs`: `ApplyChargeHistoryChangeAsync` (~line 501: no open segment → creates one from `apartment.CreatedAt.Date`; open segment from today or later → amount changed in place; else close it at yesterday and open a new one today), `GetChargeHistory` (~544). Activity logging via `_activityService.CreateActivity(...)` (~387).
- `Web/Controller/ApartmentController.cs`: `GET {id}/charge-history` (~78); delete pattern with `AdminPasswordHelper.IsValidAsync(_unitOfWork, adminPassword)` and `[FromHeader(Name = "X-Admin-Password")]` (~127).
- Bulk upload `Application/Services/BulkUploadService.cs`: required columns (~629), parse dispatch (~651), `ValidateRowAsync` (~664), `CreateRecord` (~680), `ToModuleString` / `ToModuleEnum` (~1310), templates `TemplateRows` (~1416) and valid-values sheet (~1454), attachments-zip refusal for Apartments/Owners (~92). Permission map `Web/Controller/BulkUploadController.cs` `ModulePermissionName` (~210). Enum `Shared/Enums/BulkUploadModule.cs` (stored as a string in `bulk_uploads.module`).

## Changes
1. **View model:** add `Id` to `ApartmentChargeHistoryViewModel`; `GetChargeHistory` returns it. `IsCurrent` = the range covers today (`EffectiveFrom <= today && (EffectiveTo == null || EffectiveTo >= today)`) — keep the property name.
2. **Requests + validators:** `ApartmentChargeRangeCreateRequest` / `ApartmentChargeRangeUpdateRequest` (`ChargeType`, `Amount`, `EffectiveFrom`, `EffectiveTo?`) with FluentValidation (enum valid, amount >= 0, from required, to >= from). The update request has the same fields.
3. **Service** (`IApartmentChargeHistoryService` / `ApartmentChargeHistoryService`, or methods on `ApartmentService` — your choice, keep it tidy), one shared rule helper used by add, edit, bulk and the automatic flat-form path:
   - **Add:** if the new range is open-ended and an open range already exists with `EffectiveFrom < new.EffectiveFrom`, **close that open range at `new.EffectiveFrom − 1 day`** (this is how staff record "new rent from date X"). After that, any overlap with any other range of the same flat + type → 400 naming the conflicting range, e.g. `"Rent range 01/01/2025 – 31/03/2025 for flat 101 overlaps an existing range 01/03/2025 – open. Edit or delete that range first."` Two open ranges → 400.
   - **Edit:** same checks excluding the range itself (no automatic closing on edit).
   - **Delete:** removes the row. Deleting may leave a gap — allowed.
   - **Sync** the flat field as described in Decisions whenever the affected range covers today.
   - Activity log entries for add / edit / delete with flat, type, old and new values (dates + amount) so changes are traceable.
4. **API** (`ApartmentController`, Swagger annotations like the others):
   - `GET  /api/apartments/{id}/charge-history` (existing; now includes `id`).
   - `POST /api/apartments/{id}/charge-history`
   - `PUT  /api/apartments/{id}/charge-history/{rangeId}` (range must belong to that flat → else 404)
   - `DELETE /api/apartments/{id}/charge-history/{rangeId}` with `X-Admin-Password` (invalid → 400 `"Invalid Admin password."`).
5. **Automatic flat-form path (`ApplyChargeHistoryChangeAsync`)** must never create an overlap:
   - No open range: start the new open range on the **later** of `apartment.CreatedAt.Date` and the day after the latest existing range's `EffectiveTo` for that type (if that day is after today, use it anyway — still no overlap).
   - Open range exists and starts before today: close it at yesterday and open today — but if a **future-dated** range of that type exists, do not open a range that overlaps it: close the new range the day before that future range instead.
   - Keep the in-place amount change for an open range starting today or later.
   - Flat saves where the amounts don't change stay a no-op, exactly as today.
6. **Bulk upload — new module `ChargeHistory`** (append to the enum, do not reorder): module string `"chargehistory"`, permission `"apartments"`, no attachments zip (add to the refusal). Columns: `BuildingName`, `FlatNumber`, `ChargeType` (Rent/Maintenance/Water), `Amount`, `EffectiveFrom`, `EffectiveTo` (optional, empty = open). Required: all except `EffectiveTo`. Strict date/enum parsing like the other modules; flat resolved with the existing lookup; each row validated by the create validator and saved through the **same service add method** (so the overlap rules and messages apply per row; rows are processed in file order). Template with one sample row + valid-values sheet (ChargeType list, date format, "EffectiveTo empty = still current").
7. **Docs:** `docs/apartment-charge-history.md` — rules, endpoints, bulk columns, sync behaviour.
8. Do **not** change the occupancy report, tenants/`TenantRentHistory`, income, expenses, or any other module. No migration.

## Checks
- `dotnet build`: 0 errors, no new warnings. **No migration files created** (`git status` shows none).
- Local checks (**local DB or a throw-away harness in ignored `obj/`; never production**; no test projects/packages):
  - Add closed range in the past with no overlap; overlapping add rejected with the message; touching ranges (end 31 Mar, next starts 1 Apr) allowed; gap allowed.
  - Add open-ended range after an existing open range → existing closed at the day before; flat field synced when the new range covers today.
  - Edit amount of the range covering today → flat field updated, no extra history row; edit creating an overlap rejected; edit to an invalid to<from rejected.
  - Delete with wrong / missing / right admin password; range of another flat → 404.
  - Flat form rent change: with only an open range (same as before); with no ranges; with a future-dated range present → never an overlap; unchanged amounts → no new rows.
  - Existing rows created by the old automatic logic are returned with `id` and can be edited.
  - Bulk: valid file (several flats, several ranges), overlapping row → row error with the message, bad ChargeType/date → row error, template download, permission mapping.
  - Leave no test data in the local DB (or report exactly what was added and removed).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production.

## Report
Write `docs/tracking/reports/BATCH-K1-backend-codex.md` (not committed): Status · Files changed · Rules (where, messages) · Endpoints · Automatic flat-form path (cases) · Bulk upload · Checks run and results.
Then reply in chat with just the Status line and the report path.
