Status: COMPLETE - implemented and locally verified; ready for review, uncommitted.

Date: 2026-12-14
Branch: roy (confirmed before changes; starting tree was clean).

## Files changed

- src/CleanArchitecture.Shared/Enums/BulkUploadModule.cs
- src/CleanArchitecture.Shared/Models/ApartmentChargeHistory/ApartmentChargeHistoryViewModel.cs
- src/CleanArchitecture.Shared/Models/ApartmentChargeHistory/ApartmentChargeRangeCreateRequest.cs (new)
- src/CleanArchitecture.Shared/Models/ApartmentChargeHistory/ApartmentChargeRangeUpdateRequest.cs (new)
- src/CleanArchitecture/Application/Common/Interfaces/IApartmentService.cs
- src/CleanArchitecture/Application/Services/ApartmentService.cs
- src/CleanArchitecture/Application/Services/ApartmentService.ChargeHistory.cs (new partial class)
- src/CleanArchitecture/Application/Services/BulkUploadService.cs
- src/CleanArchitecture/Web/Controller/ApartmentController.cs
- src/CleanArchitecture/Web/Controller/BulkUploadController.cs
- src/CleanArchitecture/Web/Validations/ApartmentChargeRangeRequestValidation.cs (new)
- docs/apartment-charge-history.md
- docs/tracking/reports/BATCH-K1-backend-codex.md (this report)

## Rules and messages

ApartmentService.ChargeHistory.cs contains the shared ValidateChargeRange helper
used by manual add, manual edit, bulk add, and automatic flat-form changes.
Request validators share the create rules through Include for updates.

Dates are normalized with .Date; inclusive intervals may be adjacent or have gaps.
Amounts must be nonnegative; enum values must be defined; EffectiveFrom cannot
be default; EffectiveTo cannot precede EffectiveFrom. Future ranges are allowed.
A second open range conflicts unless an add can first close the earlier open row.

An open-ended add closes an earlier open row at the day before its start.
The proposed closure and candidate are validated before attaching mutations.
An edit excludes only its own ID and never automatically closes another row.
Delete is a hard delete, scoped to the apartment, and may leave a gap.

Overlap errors are HTTP 400 business errors and identify type, flat, dates,
amount and conflicting range, ending:
"Edit or delete that range first."
Other validation messages include:
- "ChargeType must be Rent, Maintenance or Water."
- "Amount cannot be negative."
- "EffectiveFrom is required."
- "EffectiveTo must be on or after EffectiveFrom."

Add/edit of a range covering today directly syncs the matching apartment field;
no extra history row is created. Today uses UTC, matching existing code.
Delete does not recalculate the flat field. Editing a range away from today or
to another charge type does not reset its previous field. Future dates do not
schedule an automatic field rollover in K1.

Activity entries record add/edit/delete, flat, charge type and old/new dates and
amounts. Add also records any automatic closure of the preceding open range.

## Endpoints

Under /api/apartments/{id}/charge-history:

| Method | Suffix | Result |
| --- | --- | --- |
| GET | none | Existing timeline, now with id; isCurrent means covers today |
| POST | none | Add using ApartmentChargeRangeCreateRequest |
| PUT | /{rangeId} | Edit using ApartmentChargeRangeUpdateRequest |
| DELETE | /{rangeId} | Hard delete with X-Admin-Password |

Mutations return 200 on success, 400 on invalid fields/conflicts and 404 for
missing apartments or ranges belonging to another flat.
Missing/incorrect delete password returns 400, "Invalid Admin password."
The password check runs before the range lookup, as with other deletes.
Existing authorization applies: apartment permission for writes, viewer mutation
restriction, and existing authenticated apartment GET access.
Swagger annotations added for the new routes.

## Automatic flat-form path

- Unchanged amounts: immediate no-op.
- No open row: starts at max(apartment creation date, latest closed end + 1 day),
  including a future start. A maximum-date end returns a business error.
- Open starts today/future: amount updated in place after conflict validation.
- Open starts earlier: closes yesterday; replacement starts today and ends the
  day before the next future row, when one exists.
- Shared validation prevents a new overlap, including pre-existing inconsistent
  timelines. Existing rows are not repaired or backfilled by this batch.

## Bulk upload

ChargeHistory appended to the enum; existing numeric values unchanged.
Stored module string: chargehistory. Permission: apartments.
Attachments ZIP refused. Template includes one sample and a Valid values sheet.

Columns: BuildingName, FlatNumber, ChargeType, Amount, EffectiveFrom, EffectiveTo.
All except EffectiveTo required; empty end is open. Existing building/flat lookup
and strict date/enum parsers reused. Every row uses the create validator and
ApartmentService.AddChargeRange. Rows execute in file order; conflicts produce
per-row business messages in the processed XLSX.

The new module clears saved EF tracking before each row because the existing
repositories return detached objects, and successive rows can update the same
flat or range. Other modules' processing behavior is unchanged.

## Checks run and results

- Read AGENTS.md, DEPLOYMENT_SAFETY.md, STATUS.md and the complete K1 prompt.
- dotnet build --no-restore: passed, 0 errors.
- dotnet build -t:Rebuild -v:minimal: passed, 0 errors, 28 existing warnings.
  Warning file/code/message signatures match the existing pre-K1 build log
  obj/batch-i1-final-build.log; no new warning signatures.
- Isolated throw-away harness in ignored obj/k1-harness/: 39 assertions passed.
  Compiled directly with the SDK C# compiler against existing assemblies:
  no test project, new package or application startup was used.
  Source: obj/k1-harness/Program.cs; output: obj/k1-harness/results.log.
- Harness used EF InMemory plus the real repositories, UnitOfWork, apartment
  service, activity service, validators, controller methods, permission filter,
  bulk XLSX parsing/processing and template generation. Unrelated dependencies
  were inert stubs.
- Range checks passed: past closed add; date normalization; overlap message;
  adjacent dates; gaps; open replacement and field sync; duplicate open rejection;
  current edit without an extra row; invalid end; foreign-flat edit/delete 404;
  GET IDs/current flags; missing/wrong/right delete passwords; unchanged flat value
  after delete; invalid enum/amount/from; update validator.
- Automatic checks passed: no history; earlier-open split; today's open in-place
  edit; unchanged no-op; future open in-place edit; no-open start after a future
  closed range; split capped before a future range; editing old automatic rows.
- Additional sync checks passed for Water and Maintenance, including a closed
  range whose start/end are today. Rejected open add left existing row unchanged.
- Bulk XLSX job passed: several flats/ranges; repeated updates of the same flat;
  4 successful rows and 5 failed rows (overlap, bad enum, bad date, reversed dates,
  negative amount); errors preserved in processed workbook; sequential open
  closure correct. Template, ZIP refusal and permission mapping passed.
- Permission filter passed: apartment writer allowed; missing apartment permission
  denied; viewer mutation denied. Activity old/new descriptions verified.
- git diff --check: passed. Final branch roy. No migration/schema/entity/package
  changes; occupancy report, tenant history, income and expenses untouched.
- No browser, screenshot, production connection, database migration, commit,
  push or staging performed.

The harness used only a unique, process-local in-memory database and deleted it
at completion. No persistent/local SQL database was accessed or test data added.
Generated workbooks and harness artifacts are confined to ignored obj/.
HTTP hosting, SQL Server concurrency and developer/client screen checks were
not exercised; controller/service/filter behavior was verified in process.
