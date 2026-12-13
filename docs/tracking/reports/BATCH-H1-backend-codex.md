Status: PASSED

Date: 2026-12-14

## Files changed

- `src/CleanArchitecture.Shared/Models/Occupancy/OccupancyReportItemViewModel.cs`: replaced `OtherReceived` with `Variance`.
- `src/CleanArchitecture.Shared/Models/Occupancy/OccupancyReportSummaryViewModel.cs`: replaced `TotalOtherReceived` with `TotalVariance`.
- `src/CleanArchitecture/Application/Services/OccupancyReportService.cs`: narrowed the income query to Rent, removed other-income grouping, calculated row and summary variance, and updated export headers and values.
- `src/CleanArchitecture/Web/Controller/OccupancyReportsController.cs`: updated XML descriptions for all three endpoints; executable controller code unchanged.
- `docs/occupancy-report.md`: updated the amount definitions, sample JSON, summary fields, and export column description.
- `docs/tracking/reports/BATCH-H1-backend-codex.md`: this report.

## Variance calculation (where)

In `OccupancyReportService.BuildReportItems`, `roundedReceivedRent` uses the existing two-decimal `MidpointRounding.AwayFromZero` calculation. Each row sets:

```csharp
ReceivedRent = roundedReceivedRent,
Variance = roundedExpectedOccupiedRent - roundedReceivedRent
```

`GetOccupancyReportSummary` sets `TotalVariance = items.Sum(x => x.Variance)`. Positive variance means a shortfall; negative variance means more received than expected. The JSON field `receivedRent` remains unchanged; the export label is `ReceivedInBank`.

## Export columns

Exactly 12 columns:

```text
BuildingName, FlatNumber, TotalReportDays, OccupiedDays, VacantDays, OccupiedDuration, VacantDuration, TotalPotentialRent, VacancyRentValue, ExpectedOccupiedRent, ReceivedInBank, Variance
```

The five amount columns retain `F2` formatting. `ReceivedInBank` contains `ReceivedRent`. XLSX bytes were generated and read back with the existing `XlsxHelper`; headers, row count, and every cell were checked against the report list for every scenario.

## Before/after comparison

Used the prompt's permitted throwaway harness in ignored `obj/h1-harness/`, with no added test project or packages. Before editing, copied the original service and both models there. The harness compiled those snapshots with renamed classes alongside the updated service, ran both against identical in-memory repository fixtures, and compared serialized results using camel-case JSON. Only the old/new variance-related fields were excluded from equality comparisons; all other row and summary properties were compared individually, including days, durations, identifiers, rent figures, totals, and row order. Pagination metadata also matched.

The principal date range was **2025-01-01 through 2025-03-31**, with five apartments across two buildings and actual Rent fixture records in that range. These existing figures were identical before and after:

| Flat | Report / occupied / vacant days | Expected occupied rent | Received rent | Vacancy rent value | Total potential rent | New variance |
|---|---|---|---|---|---|---|
| 101 | 90 / 90 / 0 | 34352.55 | 3000.01 | 0.00 | 34352.55 | 31352.54 |
| 102 | 90 / 46 / 44 | 30500.00 | 100000.00 | 47000.00 | 77500.00 | -69500.00 |
| 103 | 90 / 0 / 90 | 0.00 | 0.00 | 37037.01 | 37037.01 | 0.00 |
| 104 | 90 / 90 / 0 | 27900.00 | 0.00 | 0.00 | 27900.00 | 27900.00 |
| 105 | 90 / 81 / 9 | 2709.68 | 0.00 | 3584.23 | 6293.91 | 2709.68 |

Summary variance was **-7537.78**, equal to both the sum of row variances and `95462.23 - 103000.01` (total expected occupied rent minus total received rent).

## Checks run and results

- Confirmed branch `roy` and a clean working tree before changes.
- Baseline `dotnet build`: **0 errors, 28 existing warnings**.
- Updated `dotnet build --no-incremental`: **0 errors, 28 warnings; no new warnings**.
- `dotnet run --project obj/h1-harness/Harness.csproj`: **709 assertions passed across 10 scenarios**: all apartments, building filter, flat filter, building/flat mismatch, partial month, rent-history changes, second page, page/page-size clamping with empty GUID filters, no matching apartments, and future end-date clamping.
- Each serialized row contains `variance`, omits `otherReceived`, and satisfies `variance == expectedOccupiedRent - receivedRent`.
- Each serialized summary contains `totalVariance`, omits `totalOtherReceived`, and equals both the sum across all matching rows and the difference of the existing rent totals, including when the displayed list is paginated.
- Verified positive, negative, and zero variance; absent income defaults to zero. Included fractional-cent fixtures to check rounding before subtraction and sum-before-round behavior.
- Verified unchanged received-rent results with Paid/Partial payments, inclusive first/last-day payments (including a time component on the last day), and exclusion of Pending/Overdue, deleted, out-of-range, unlinked, and unrelated-apartment records. Fixtures also included Maintenance, WaterCharge, Others, and SecurityDeposit income.
- Export: exact 12-column order, all row values, and two-decimal amount strings passed in every scenario, including header-only exports for empty results.
- `git diff --check`: passed. Source/documentation search found no remaining `OtherReceived`, `otherReceived`, `TotalOtherReceived`, or `totalOtherReceived` references in `src/` or `docs/occupancy-report.md`.
- Code review confirmed no changes to occupancy/rent algorithms, date rules, paging, sorting, routes, parameters, authorization, other modules, schema, migrations, or package references.

Validation used in-memory fixtures rather than HTTP or a SQL database, as explicitly permitted by the prompt. The application was not started. No production connection, browser testing, database writes, or persistent test data were used. Harness sources and logs remain ignored under `obj/h1-harness/`. All requested changes are uncommitted and unstaged on `roy`; no commit or push was performed.
