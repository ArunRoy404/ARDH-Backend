Status: PASS - Batch N1 backend implemented and verified; changes left uncommitted on roy.

## Files changed

- `src/CleanArchitecture/Application/Services/OccupancyReportService.cs`
- `src/CleanArchitecture/Application/Services/OccupancyReportService.Sorting.cs`
- `src/CleanArchitecture.Shared/Models/Occupancy/VarianceReportItemViewModel.cs`
- `src/CleanArchitecture.Shared/Models/Occupancy/VarianceReportSummaryViewModel.cs`
- `src/CleanArchitecture/Web/Controller/OccupancyReportsController.cs`
- `docs/occupancy-report.md`
- `docs/list-sorting.md`
- `docs/tracking/reports/BATCH-N1-backend-codex.md` (this report)

No packages, project files, entities, schema, migrations, frontend or other modules changed.

## Rows (how built)

`BuildVarianceItems` projects `BuildReportItems` directly into one variance row
per included flat for the whole selected window. IDs and building/flat labels
are copied; OccupiedDays, ExpectedRent, ReceivedRent and Variance copy occupancy
OccupiedDays, ExpectedOccupiedRent, ReceivedRent and Variance respectively.
No monthly splitting or additional rounding remains in variance. Flats with
zero expected rent, receipts and variance remain included exactly as in Occupancy.
Month and MonthLabel are removed from the row model. The now-unused CultureInfo
import is removed from the service. Calendar helpers remain unchanged.

## Summary

FlatCount is the number of rows. TotalExpectedRent, TotalReceivedRent and
TotalVariance sum all corresponding row values before pagination. Empty results
return zero counts/totals. MonthCount is removed from the model and JSON.

## Sorting

Allowed keys: buildingName, flatNumber (natural), occupiedDays, expectedRent,
receivedRent and variance, in either direction. Default order is building name,
then flat number. Explicit ties use those two values, then apartment ID through
the existing ListSorting implementation. The month key and tie-break are removed.
List and export reject sortBy=monthLabel with the existing HTTP 400 mapping,
including when the filtered result is empty. Sorting still occurs before paging.

## Export

The existing route, file name `variance_report.xlsx` and sheet `Variance` remain.
Columns: BuildingName, FlatNumber, OccupiedDays, ExpectedRent, ReceivedRent,
Variance. Amounts use F2; a non-empty export ends with TOTAL in column A and
expected/received/variance sums in columns D/E/F. Empty exports contain only the
header. Controller documentation and report/sorting docs describe the new contract.
Routes, query parameters and occupancy_reports permissions remain unchanged.

## Occupancy-unchanged proof

Before edits, the exact clean pre-N1 service and its sorting partial were copied
to ignored `obj/n1-harness/`. The harness compiles that occupancy implementation
as BaselineService alongside the changed application assembly. Only its class
name/interface declaration and removal of unused variance methods differ from
the original; the original occupancy methods and supporting calculations remain.

Source comparison against HEAD confirmed the occupancy public methods and all
code from BuildReportItems onward are identical, including BuildFlatTimelines,
BuildTimeline and ComputeFlatRent. OccupancyCalculationHelper is unchanged.

609 filter/window comparisons passed: 203 EF InMemory and 406 local SQL.
Entire occupancy page JSON and summary JSON matched the baseline exactly;
XLSX comparisons matched every header/cell and row order, without relying on
timestamp-sensitive workbook ZIP bytes. Additional pages checked page 2/size 2,
page 0/size 1000, size 0, and a page beyond the results. A separate fixture checked
all ten occupancy sort keys in both directions for identical pages and exports.

## Variance = occupancy proof

For each comparison, variance contains precisely the same flat set with no
duplicates, and every row's four figures equal occupancy exactly. Identity fields,
default ordering, summary counts/sums, JSON field removal, export cells, totals
and empty exports were checked. All six variance sort keys were checked asc/desc
against independently ordered rows, including page 2 and matching export order:
7,308 sorted comparisons across all filters/windows.

Windows include full March, January-April, a two-day rent-boundary window,
mid-January through mid-April, leap February, December, and a future end date.
Filters include unfiltered, each building, individual flats with/without their
building, mismatched building/flat, nonexistent building and Guid.Empty.

InMemory fixtures cover mid-month ARDH start, future ARDH start omission,
mid-month tenant move-in/out, legacy lease overlap, mid-month Rent changes,
Rent gaps/current-rent fallback, zero rent, irrelevant Maintenance/Water rates,
Paid/Partial/Pending/deleted/non-Rent income, late-day payments, pre-ARDH income,
fully vacant flats with payments (negative variance), and zero/zero/zero flats.
An independent daily rent/day oracle passed all 496 March subwindows.
Missing/reversed/future-only dates retain the baseline validation on all three
variance methods. A separate check proves future toDate equals today's output.

Explicit rounding regression: a flat with monthly rent 2 occupied on January 31
and February 1, 2025 has whole-window expected rent 0.14. The old separately
rounded monthly values sum to 0.13 (0.06 + 0.07). New variance returns exactly
occupancy's 0.14, with two occupied days.

## Checks run and results

- Initial branch roy and clean working tree confirmed. Read task, tracking status,
  AGENTS.md, safety rules, occupancy and sorting documentation.
- Baseline `dotnet build --no-restore`: PASS, 0 errors / 28 existing warnings.
- `dotnet build`: PASS, 0 errors / 28 warnings. Warning-message sets compared:
  11 unique messages before/after, zero added warnings.
- Main harness: PASS, 43,621 assertions, 609 filter/window comparisons,
  7,308 sorted comparisons and the 496-subwindow daily oracle.
- Route/permission harness: PASS, 34 assertions; existing authenticated GET
  behavior, permission denials/allowances, routes, filters and defaults unchanged.
- Edge harness: PASS, 42 assertions for cross-month rounding, all occupancy
  sort keys in both directions (pages/export), and future-date clamping.
- Total: 43,697 assertions passed.
- Local SQL: 88,390 guarded SELECT commands, explicitly localhost\SQLEXPRESS,
  ArdhDb, Windows authentication and ReadOnly intent. The interceptor rejects
  non-local/non-SELECT reader commands and nonqueries; the SQL context rejects
  SaveChanges. No host startup, EnsureCreated, migrations or SQL writes ran.
  Only EF InMemory fixtures were seeded. Local coverage: 18 flats, one non-deleted
  tenant, 18 Rent ranges; synthetic cases came from InMemory.
- `git diff --check`: PASS. No migration changes, staging, commits or pushes.
- No production connections, deployment, browser/visual testing or local DB writes.

Ignored verification sources, pre-N1 occupancy copies, compiler response files and
runtime dependencies are in `obj/n1-harness/`; main results are in `results.log`.
Build logs: `obj/n1-baseline-build.log`, `obj/n1-build.log`.
Reproduce using `dotnet obj/n1-harness/N1Harness.dll`,
`dotnet obj/n1-harness/RoutesHarness.dll`, and
`dotnet obj/n1-harness/EdgeCases.dll`. Harnesses use the installed SDK compiler
and existing assemblies; no test projects or packages were added.
