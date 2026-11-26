## Status

Done

## Commits

- `412003e Add flat filtering and received income to occupancy reports`
- `dd84ddd Document occupancy flat filter and received income`

## Files changed

- `src/CleanArchitecture/Web/Controller/OccupancyReportsController.cs` accepts and forwards `apartmentId` on list, summary, and export, and documents the filter and received figures in the XML summaries.
- `src/CleanArchitecture/Application/Common/Interfaces/IOccupancyReportService.cs` adds `apartmentId` after `buildingId` in each service method signature.
- `src/CleanArchitecture/Application/Services/OccupancyReportService.cs` applies both filters, calculates per-flat received amounts and summary totals, and appends the two Excel columns.
- `src/CleanArchitecture.Shared/Models/Occupancy/OccupancyReportItemViewModel.cs` adds `ReceivedRent` and `OtherReceived` after `TotalPotentialRent`.
- `src/CleanArchitecture.Shared/Models/Occupancy/OccupancyReportSummaryViewModel.cs` adds `TotalReceivedRent` and `TotalOtherReceived`.
- `docs/occupancy-report.md` documents the flat filter, income eligibility, summary totals, and export columns.
- `postman/Ardh_Postman_Collection.json` adds one disabled `apartmentId` query parameter to each occupancy request.
- `docs/tracking/reports/BATCH-2-backend-codex.md` records the implementation and verification and is uncommitted.

## Spec mapping

- A1 — The controller accepts `[FromQuery] Guid? apartmentId = null` immediately after `buildingId` in all three actions and forwards it to the service.
- A2 — The interface, service methods, and `BuildReportItems` take `apartmentId` after `buildingId`. The apartment query applies both supplied filters, with an empty result for a mismatch. For matching flats, one repository query fetches non-deleted `Paid` or `Partial` income within the inclusive clamped payment-date window and excludes security deposits. The service groups the records by flat, sums `Rent` and the three allowed other types, and rounds the two amounts to two decimal places away from zero. The occupancy and expected-rent calculations retain their existing logic.
- A3 — The occupancy view models expose the two new per-flat fields and their summary totals. The summary sums the rounded item values.
- A4 — `ExportOccupancyReportToXlsx` appends `ReceivedRent` and `OtherReceived` to the header and all data rows. The data cells use `F2` formatting.
- A5 — The report guide documents the filter and both figures. Each of the three Postman requests uses the flat UUID from the existing list example as the disabled parameter's sample value. The collection parsed successfully and all three parameters were verified.

A1–A5 were implemented as specified.

## Build

| `dotnet build` | Result | Warnings | Errors |
| --- | --- | ---: | ---: |
| Before changes | Succeeded | 34 | 0 |
| After changes | Succeeded | 34 | 0 |

The final build emitted zero warnings in the changed files. Backend acceptance checks 2–6 are for the local reviewer, per the spec.

## Not changed but noticed

- The baseline and final builds both reported `NU1903` warnings for AutoMapper 12.0.1.
- The Postman saved responses and request descriptions still show the previous fields. A5 limited the collection edit to the three query parameters.

## Open questions

None.
