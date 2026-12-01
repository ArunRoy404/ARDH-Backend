# Batch F1 backend — Codex report

**Status: Implemented; local checks passed; ready for Claude review. Changes are uncommitted on `roy`, not deployed.**

Date: 2026-12-01. Started on `roy` with a clean tree. No commits, pushes, browser testing, or production connections.

## Files changed

All code paths below are relative to `src/CleanArchitecture/`:

- New `Application/Common/ReferenceData/ReferenceLists.cs`.
- `Application/Common/Utilities/XlsxHelper.cs`.
- `Application/Services/ApartmentService.cs`, `BulkUploadService.cs`, `EquipmentService.cs`, `ExpenseRecordService.cs`, `IncomeRecordService.cs`, `MaintenanceRequestService.cs`.
- Create and Update validators in `Web/Validations/` for Apartment, Equipment, ExpenseRecord and MaintenanceRequest (eight files), plus `EquipmentStatusUpdateRequestValidation.cs`.
- Tracking: this report and `docs/tracking/STATUS.md`.

Disposable console harness, scripts, logs and generated XLSX files are in ignored `obj/batch-f1-*`. No tracked test project, packages, or client data were added.

## Lists

`ReferenceLists.cs` holds read-only collections and expense-head definitions with read-only item collections. Its opening comment requires frontend parity and records the future move to database tables.

An independent comparison script verified **exact spelling, order and contents** against the read-only frontend sources:

| Backend list | Frontend source | Result |
|---|---|---|
| 30 expense heads, categories and all associated items | `src/components/Expenses/AddNewExpensesRecord/AddNewExpensesRecordForm.jsx`, `EXPENSE_HEAD_DATA` | Exact match |
| 6 expense payment methods | Same file, `PAYMENT_METHOD_OPTIONS` values | Exact match |
| 6 apartment types | `src/data/apartmentOptions.js` | Exact match |
| 14 maintenance categories | `src/data/maintenanceOptions.js` | Exact match |
| 14 equipment types | `src/data/equipmentOptions.js` | Exact match |
| 4 equipment statuses | Same file, `EQUIPMENT_STATUS_OPTIONS` values | Exact match |

`TryMatch` ignores case, whitespace, hyphens and underscores, returning the list's own spelling. It also supplies the bulk enum-name matching rule. Empty/only-separator input is rejected.

## Validator changes

Both Create and full Update validators check every relevant list field. Equipment's status-only validator also checks its list. Messages identify the invalid value and choices, using the canonical head when describing its Specific Items or Category.

Expense items must belong to the matched head. Category must equal that head's category, except `Other`, which accepts any defined expense category. Undefined enum categories still fail the existing enum validation.

Full updates deliberately reject unchanged legacy off-list values. Expense/income/maintenance quick status actions, deletes and bulk deletes retain their rules. The tanker check also recognizes lenient `water-tanker`/`water_tanker` spellings, so accepted spelling variants cannot bypass delivery-field requirements.

## Canonical spelling

Create and Update service entry points canonicalize apartment type, maintenance category, equipment type/status, and expense head/item/payment method before duplicate checks or saving. Equipment status-only updates canonicalize status too. Only the request and the record being saved are affected; there is no data cleanup or read-time conversion.

## Bulk changes

- Injected the seven existing Create validators. Each successfully parsed row runs its module's full validator before attachment handling and creation. All validation messages are joined with `; ` and deduplicated in the processed XLSX. Other rows continue normally.
- Required-column checks still fail the whole file. Required **cells** now fail their own row with the template column's name, including dates, enum fields and required numeric fields. Required enum/date placeholders are never saved when parsing fails.
- Blank Expense Category derives from a matched head's category; `Other` requires Category. An unknown head with blank Category reports the invalid head and its choices.
- Enum parsing accepts a single name only, with lenient matching. Numbers and comma combinations fail with allowed names.
- Date parsing accepts exactly invariant `yyyy-MM-dd` or `yyyy-MM-dd HH:mm:ss`, with the requested Excel/ISO guidance for failures. Typed Excel dates still work.
- Optional owner Status still defaults to Active; other optional numeric defaults and existing name lookup behavior remain.
- Necessary interaction found during integration checks: blank optional `LitersFilled` previously became `0`. Running the full validator then treated every ordinary expense as a tanker delivery. Blank now stays null; explicitly supplied tanker values still run all existing rules.
- Preserved opening apostrophes in processed errors: ClosedXML otherwise consumes the first apostrophe as Excel's text prefix. This escaping is limited to processed error cells, leaving export behavior intact.

## Income duplicate check

The actual starting code already had a duplicate check, contrary to the prompt's background: it rejected matching flat/type/amount within a whole month and skipped null flats. Replaced it with the agreed `EnsureNoDuplicateIncome` rule:

- Same nullable flat, type, amount, payment **day**, and trimmed case-insensitive reference.
- Null and blank references compare as the same; soft-deleted records are excluded.
- Always checked on Create. Full Update checks only when one of those five fields changes and excludes itself. Status/notes-only edits of unchanged historical duplicates remain possible.
- Uses `IncomeRecordException.BadRequestException` with the exact requested message; HTTP returns 400 and bulk upload records it against the row.

## Templates

Every template has ordered `Template` and `Valid values` worksheets. The latter includes each list/enum column; expenses also include a head/item association table. Import still reads only the first worksheet.

Expense sample: Utility / Electrical Bill / Common area electricity + Motors / Cash / 2026-08-07. Equipment sample type: Water Motor / Pump. Maintenance sample now supplies StartDate for its Monthly recurrence. Other sample list, enum and date values were checked. Building/owner/vendor/equipment names remain placeholders as allowed.

## Checks run and results

- Final `dotnet build`: **0 errors, 0 warnings** (incremental). A forced `dotnet build -t:Rebuild` also passed: **0 errors, 28 pre-existing nullable warnings, no new warnings**. Initial baseline compilation showed those same 28 compiler warnings; its output copy failed because the existing local API process held the DLL. The local process was stopped for builds and restored afterwards; its protected expenses endpoint returned the expected unauthenticated 401.
- Ignored console harness: **636 checks passed**, using the actual MVC controllers/configuration, validators, services, repositories and SQL Server at **localhost\SQLEXPRESS / ArdhDb**, HTTP **http://localhost:5240**.
- Harness isolation: the test host supplies an admin principal instead of using login, stubs notification/activity delivery and the background queue, and explicitly processes each upload. Real repositories run inside an outer SQL rollback transaction; a harness-only unit-of-work wrapper avoids nested service transactions. No application auth or startup code was changed, and the test host runs no startup migrations or reminder services.
- API: invalid expense head `Water`, wrong item, category mismatch and payment method return readable 400 errors; valid lenient expense fields save canonical spelling. `2bhk` saves as `2 BHK`. Equipment status `Broken` returns 400; `under-maintenance` saves as `UnderMaintenance`.
- Strict edit: inserted a disposable local legacy `Water` expense, confirmed unchanged full Edit returns 400, confirmed quick status succeeds without altering its head, then corrected it through full Edit successfully.
- Income API/SQL: same-day reference duplicates reject with 400, including trimmed/case variants; different day/reference/type/amount/flat succeed; null flat and null/blank reference equivalence checked; soft-deleted matches ignored; reference-only update collisions reject; unchanged legacy duplicate signatures still allow status edits.
- **45 mixed rows across seven module-specific XLSX files:** Apartments 5, Tenants 5, Owners 5, Income 7, Expenses 12, Maintenance 6, Equipment 5. Exactly one good row per file succeeded; the remaining rows failed independently with expected processed-XLSX messages. Cases include off-list fields, numeric/comma enums, ambiguous dates, future expense date, amount zero, missing required cells, negative floor, zero area, invalid email, overlong name, missing recurrence StartDate, tanker fields, blank Other Category, category mismatch and duplicate income.
- Downloaded all seven templates through the actual controller; both sheets populated and first-sheet-only import confirmed. Uploaded every unchanged template sample: no list/enum/date error (placeholder lookup failures allowed). Owner sample creation was within the rollback transaction.
- Additionally checked every non-exempt required cell individually, every canonical list value with lenient spelling in both full validators, all expense head/item/category associations, all categories for Other, undefined categories, and real Excel date/time cells.
- Verified bulk canonical spelling for apartment, equipment and maintenance, plus blank expense Category derivation for a Maintenance head.
- Local data: **all fixture inserts/legacy values/edits/upload-history rows were rolled back**; all table row counts matched the pre-test snapshot after rollback. No test records remain. Generated XLSX files exist only under ignored `obj/batch-f1-check/files/`.
- `git diff --check`: passed. Frontend working tree unchanged/clean. Branch remains `roy`; changes unstaged and uncommitted.
- **`ReminderBackgroundService` is unchanged.** Entities, repositories, schema/migrations, auth, read/list/filter/report/export methods and response shapes are unchanged. No existing records were rewritten or hidden.

## Anything left undone

No requested implementation or local code/API checks remain. Claude review is pending. Developer/client screen checks and deployment are outside this batch; no browser/visual testing or production access was performed.

## Claude review (2026-12-01): passed with one fix

- **Reverted:** `IncomeRecordService.cs` is back to the committed version. The prompt wrongly said income had no duplicate check. The existing check (same flat + type + amount in the same calendar month, flat income only) is stricter than the proposed same-day + reference rule, so it stays. Bulk upload already goes through it via `IncomeRecordService.Create`. The income-duplicate results in "Checks run" above apply to the reverted version and no longer hold.
- Lists compared independently against the frontend: all 6 match (heads, items, categories, payment methods, apartment types, maintenance categories, equipment types and statuses).
- Full Edit forms are the only callers of the PUT endpoints. Status changes and Assign Vendor use PATCH endpoints, so strict edit affects only full Edit saves, as agreed.
- No changes to entities, migrations, Infrastructure or `ReminderBackgroundService`. Build: 0 errors.
- Minor, left as is: a blank Expense Head or Equipment Status sent straight to the API returns both the "required" and the "not a valid" message. The screens never send blanks, and bulk upload catches them earlier.
