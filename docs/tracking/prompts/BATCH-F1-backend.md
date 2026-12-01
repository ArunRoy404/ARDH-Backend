# Codex task — Batch F1, BACKEND (validate every value: list fields + full rules for forms and bulk upload)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client issue R2-03/04 (CRITICAL). Full analysis and agreed decisions: `docs/tracking/ISSUES.md` → section "R2-03/04".

## Goal
The backend must reject any value that isn't allowed, whether it comes from the Add/Edit API or from bulk upload, with a plain, non-technical error message. **Existing records in the database must not be changed, hidden or deleted by this work.**

## Background (verified in code)
- `Application/Services/BulkUploadService.cs`: each row is parsed (`ParseApartment`, `ParseTenant`, `ParseOwner`, `ParseIncome`, `ParseExpense`, `ParseMaintenance`, `ParseEquipment`, ~lines 691-888), then `CreateRecord` calls `*Service.Create(...)` directly. Bad rows fail on their own and the processed XLSX gets `status` + `error` columns (`ProcessAsync` ~lines 250-278). **Keep this behaviour.**
- The FluentValidation validators in `Web/Validations/*RequestValidation.cs` run only through MVC auto-validation (HTTP requests). **Bulk upload never runs them.** Everything is one project (`CleanArchitecture.csproj`), so `BulkUploadService` can take `IValidator<T>` from DI.
- Fields the screens restrict to a fixed list are free text in the backend: `ExpenseRecord.ExpenseHead`, `SpecificItem`, `PaymentMethod`; `Apartment.ApartmentType`; `MaintenanceRequest.Category`; `Equipment.Type`, `Equipment.Status`. The lists exist only in the frontend.
- `GetEnum<T>` (~line 1229) uses `Enum.TryParse`, which accepts numbers (`"99"`) and comma lists (`"Paid,Draft"`).
- `GetDate` (~line 1214) uses `DateTime.TryParse` with InvariantCulture, so the text `01/02/2026` becomes 2 January. Real Excel date cells reach the parser as `yyyy-MM-dd` or `yyyy-MM-dd HH:mm:ss` (`Application/Common/Utilities/XlsxHelper.cs` ~line 105).
- Silent defaults when a cell is blank: expense Category → Utility; tenant/owner IdType → Aadhar; tenant MoveInDate/LeaseStartDate → today; equipment InstallDate → today; equipment Status → "Operational".
- Expenses already have a duplicate check (`ExpenseRecordService.EnsureNoDuplicateExpense`, run on create, and on update only when the key fields change, ~lines 274, 379-382, 693). **Income has none.**
- `ReminderBackgroundService` (~line 119) creates recurring maintenance requests by copying an old request's `Category` straight into a new entity. **It must keep working even if that category is not on the list.** That is why list checks go in validators / request handling only, never in entity, repository or `SaveChanges` code.

## Changes

### 1. One backend source for the lists
Create `Application/Common/ReferenceData/ReferenceLists.cs` (static, read-only) holding the lists **copied exactly** (same spelling, same order) from the frontend repo `C:\Users\ROY\Desktop\works\ardh-frontend` (read only, do not edit it):

| List | Frontend source |
|---|---|
| Expense heads → category + items (30 heads) | `src/components/Expenses/AddNewExpensesRecord/AddNewExpensesRecordForm.jsx` `EXPENSE_HEAD_DATA` |
| Expense payment methods (6, use the `value`) | same file, `PAYMENT_METHOD_OPTIONS` |
| Apartment types (6) | `src/data/apartmentOptions.js` `APARTMENT_TYPE_OPTIONS` |
| Maintenance categories (14) | `src/data/maintenanceOptions.js` `MAINTENANCE_CATEGORY_OPTIONS` |
| Equipment types (14) | `src/data/equipmentOptions.js` `EQUIPMENT_TYPE_OPTIONS` |
| Equipment statuses (4, use the `value`: Operational, UnderMaintenance, OutOfService, Decommissioned) | `src/data/equipmentOptions.js` `EQUIPMENT_STATUS_OPTIONS` |

Add a comment at the top: the lists must match the frontend; a future version will move them into database tables.

**Matching rule (lenient):** compare ignoring case, spaces, hyphens and underscores (`2bhk`, `2 BHK` and `2-BHK` all match `2 BHK`). Provide one helper, e.g. `bool TryMatch(IEnumerable<string> list, string? input, out string canonical)`, that returns the list's own spelling.

### 2. Validators (Add/Edit API)
In the **Create and Update** validators for Expense, Apartment, Maintenance and Equipment, plus `EquipmentStatusUpdateRequestValidation`, add list checks:
- **Expense:** `ExpenseHead` must be on the list. `SpecificItem` must be one of **that head's** items. `PaymentMethod` must be on the list. `Category` (a non-nullable enum in the request): if the head is not "Other", it must equal the head's category; if the head is "Other", any valid category is accepted. The frontend already sends the head's category.
- **Apartment:** `ApartmentType`. **Maintenance:** `Category`. **Equipment:** `Type`, `Status`. **Equipment status update:** `Status`.
- Do **not** add list checks to the other quick actions (expense/income/maintenance status updates, deletes, bulk delete). They keep their current rules.
- **Strict edit (agreed):** the Update validators check every list field on every full update, even if it wasn't changed. An old record with an off-list value can't be saved until a valid value is chosen. This is intended.

**Error messages** must be plain and name the bad value and the choices. Examples:
- `'Water' is not a valid Expense Head. Choose one of: Electrical Bill, Sweet Water Bill, ...`
- `'Pipe fix' is not a valid Specific Item for 'Plumbing Works'. Choose one of: Pipe Leakage Repair, Tap/Mixer Replacement, ...`
- `Category must be 'Utility' for Expense Head 'Plumbing Works'.`
- `'Pump' is not a valid Equipment Type. Choose one of: Plumbing, Electrical, ...`

### 3. Save the list's spelling
In the services' `Create` and `Update` (Expense, Apartment, Maintenance, Equipment, plus the equipment status update), replace each list field with the canonical spelling from the list before saving (`2bhk` → `2 BHK`; for expenses this includes `ExpenseHead`, `SpecificItem` and `PaymentMethod`). Only the record being saved is touched.

### 4. Bulk upload runs the full validation
- Inject `IValidator<T>` for the 7 create requests into `BulkUploadService`. After a row parses with no errors, run the matching Create validator. Add every message to that row's error column (joined with `; `, no duplicates), and fail only that row.
- **Enum cells** (`GetEnum`): accept names only, matched with the same lenient rule (so `In Progress` → `InProgress`, `Pending Payment` → `PendingPayment`, `Bi-Weekly` → `BiWeekly`). Reject numbers and comma lists with: `Status '99' is invalid. Valid values: Draft, PendingPayment, Paid.`
- **Dates** (`GetDate`): accept only `yyyy-MM-dd` and `yyyy-MM-dd HH:mm:ss` (exact, invariant). Anything else fails: `ExpenseDate '01/02/2026' is not a valid date. Format the cell as a Date in Excel or type it as YYYY-MM-DD (e.g. 2026-08-07).`
- **No silent defaults for required columns:** every column listed in `RequiredColumns` must have a non-blank cell, otherwise `<Column> is required.` Remove the blank → default fallbacks listed in Background for those columns. Expense Category is the only exception: a blank Category cell is filled from the matched head's category (heads other than "Other"), and is required when the head is "Other".
- Keep: optional columns stay optional with their current defaults (e.g. owner Status → Active, numeric optional defaults); missing **column** still fails the whole file; name lookups (building, owner, flat, vendor, equipment) unchanged.

### 5. Income duplicate check
In `IncomeRecordService`, add `EnsureNoDuplicateIncome`, modelled on `EnsureNoDuplicateExpense`. A duplicate is a non-deleted income record with the same `ApartmentId` (both null counts as the same), `IncomeType`, `Amount`, `PaymentDate` (date part) and `TransactionReference` (trimmed, case-insensitive; null/blank counts as the same as blank).
- Run it on **Create** always, and on **Update** only when one of those fields changed (exclude the record itself).
- Message: `An income record with the same flat, type, amount, payment date and reference already exists.` Throw the module's user-friendly bad-request exception so the API returns 400 and bulk upload shows the message in the row's error column.

### 6. Templates
- Fix the sample rows so they pass the new rules: expenses → `Utility`, `Electrical Bill`, `Common area electricity + Motors`, payment `Cash`, a past date. Equipment Type → `Water Motor / Pump`. Check that every other sample value is valid too (sample building/owner names may stay as placeholders).
- Add a second sheet **"Valid values"** to each template: one column per list/enum field of that module (header = column name, below = allowed values; for expenses add an `ExpenseHead → SpecificItem` two-column table). Extend `XlsxHelper` with a multi-sheet builder; the reader must keep reading only the **first** sheet.

### 7. Do not change
Read/list/filter/report/export code, the database schema, entities, repositories, `ReminderBackgroundService`, auth, response shapes, or any existing data. No frontend changes.

## Checks
- `dotnet build`: 0 errors, no new warnings.
- Local only (`http://localhost:5240`, local `ArdhDb`), **never production**. Use a throw-away harness in ignored `obj/` if needed; no test projects or packages.
  1. **API:** create expense with head `Water` → 400 with the readable message; wrong item for head → 400; valid → 201/200. Apartment type `2bhk` → saved as `2 BHK`. Equipment status update `Broken` → 400.
  2. **Strict edit:** for a local record with an off-list value (set one up **in the local DB only** and remove it afterwards), a full update with that value unchanged → 400; with a valid value → OK. A quick status update on the same record → still OK.
  3. **Bulk upload** (one file per module, mixed good and bad rows): good rows succeed; bad rows fail with readable messages in the processed XLSX for an off-list value, a numeric enum (`99`), the text date `01/02/2026`, a future expense date, amount `0`, a blank required cell, a "Water Tanker" row without tanker fields, and a duplicate income row.
  4. **Template:** download each template; both sheets present; uploading the unchanged template's sample row gives no list/enum/date error (a "not found" for placeholder building/owner names is fine).
  5. **Recurring maintenance:** `ReminderBackgroundService` code is unchanged (state it in the report).
- Leave the local DB as you found it, or report exactly what you added.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push. Leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production.

## Report
Write `docs/tracking/reports/BATCH-F1-backend-codex.md` (not committed): Status · Files changed · Lists (where, and confirmation each matches the frontend) · Validator changes · Canonical spelling · Bulk changes (validators, enums, dates, required cells) · Income duplicate check · Templates · Checks run and results · Anything left undone.
Then reply in chat with just the Status line and the report path.
