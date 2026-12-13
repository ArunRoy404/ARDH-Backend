Status: PASS - Batch L1 backend implemented and verified; changes left uncommitted on roy.

## Files changed

- `src/CleanArchitecture/Application/Services/OccupancyReportService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IOccupancyReportService.cs`
- `src/CleanArchitecture/Web/Controller/OccupancyReportsController.cs`
- `src/CleanArchitecture.Shared/Models/Occupancy/VarianceReportItemViewModel.cs`
- `src/CleanArchitecture.Shared/Models/Occupancy/VarianceReportSummaryViewModel.cs`
- `docs/occupancy-report.md`
- `docs/tracking/reports/BATCH-L1-backend-codex.md` (this report)

No packages, project files, entities, schema, migration files, frontend, K1 range
management, income or tenant code changed. Verification artifacts remain ignored
under `obj/l1-harness/`; build logs are `obj/l1-baseline-build.log` and
`obj/l1-build.log`.

## Shared calculation (where)

`OccupancyReportService.BuildFlatTimelines` owns the unchanged date validation,
today clamp, building/flat filtering and repository loads. It returns one private
`FlatTimeline` per included flat containing the apartment, building name, ARDH-
clipped start/end, non-overlapping occupied intervals, vacancy gaps, dated Rent
ranges and eligible rent payments clipped to that flat's window.

Both `BuildReportItems` (occupancy) and `BuildVarianceItems` (monthly variance)
consume this object. Existing `BuildTimeline`, `ComputeFlatRent` and calendar
helpers are reused. Rent ranges are still loaded once for all matching flats;
TenantRentHistory is never loaded. Existing occupancy calculations, rounding,
response models, controller actions and export formatting remain unchanged.

## Monthly rows

Every calendar month intersecting a flat's effective window gets a row. Occupied
intervals are clipped to each month chunk; expected rent uses `ComputeFlatRent`
over only those intervals. Payments use inclusive `PaymentDate.Date` boundaries,
non-deleted Paid/Partial Rent income, including receipts during vacancy.
Expected and received are independently rounded to two decimals AwayFromZero;
variance subtracts those rounded amounts. Results sort by building, flat, month.

`Month` is the first calendar day (DateTime at midnight), with invariant English
`MMM yyyy` labels. Summary counts distinct flats and months represented in the
rows; empty results have zero counts. Amount totals sum all monthly rows before
pagination. Documentation explains these counts, calculation, access and monthly
rounding differences. Exact received reconciliation follows the existing SQL
`IncomeRecord.Amount` precision of `decimal(14,2)`; fixtures use that precision.

## Endpoints

All three are authenticated actions in `OccupancyReportsController`:

- `GET /api/occupancy-reports/variance`
- `GET /api/occupancy-reports/variance/summary`
- `GET /api/occupancy-reports/variance/export`

They accept the existing date and building/apartment filters and share occupancy
validation. List defaults are page 1 / size 10, page minimum 1, size clamped 1-100.
Summary and export use all matching rows. Routes inherit the existing
`occupancy_reports` filter unchanged, including authenticated GET access.

## Export

`variance_report.xlsx`, worksheet `Variance`, has these seven columns:
`Month`, `BuildingName`, `FlatNumber`, `OccupiedDays`, `ExpectedRent`,
`ReceivedRent`, `Variance`. Month uses yyyy-MM and amounts use F2. Non-empty
exports end with a TOTAL row summing expected, received and variance. Empty
exports contain the header only. Existing occupancy export stays unchanged.

## Occupancy-unchanged proof

The ignored harness compiles the exact pre-L1 service from the initially clean
HEAD alongside the new service. Only the class/constructor name and interface
implementation declaration differ in that baseline; this was checked against
`git show HEAD:.../OccupancyReportService.cs`.

609 filter/window comparisons passed: 203 EF InMemory and 406 guarded local SQL.
For each comparison:

- Entire serialized occupancy page, every response property and all amounts
  match exactly; entire summary matches exactly.
- Occupancy XLSX header, row order and every cell in every column match exactly
  (workbook contents compared, rather than ZIP timestamp-dependent bytes).
- Additional occupancy pages match exactly for page 2/size 2, page 0/size 1000,
  size 0 and a page beyond the results.
- Per flat, monthly received sums exactly to occupancy received, monthly occupied
  days sum exactly to occupancy occupied days, and expected rent is within
  0.01 times the month's row count of occupancy expected occupied rent.
- All monthly rows, month ordering/labels, paging/clamps, distinct summary counts,
  summary sums, export headers/cells/totals and empty exports are verified.

Filters include unfiltered, each building, each flat with/without building,
mismatched building/flat, nonexistent building and Guid.Empty. Windows include
full March, January-April, a two-day rent-boundary window, mid-January through
mid-April, leap February, December, and a future end clamped to today.

Fixtures cover mid-month ARDH start, future ARDH start omission, tenant move-in/
move-out, legacy overlapping leases, mid-month Rent changes, Rent gaps/fallback,
zero rent and unrelated Maintenance/Water rates. They include Paid, Partial,
Pending, deleted and non-Rent income, payments late in the day, pre-ARDH income,
vacant months with zero receipts and vacant months with negative variance.
An independent daily oracle also verified occupied days and monthly expected
rent for every one of the 496 March subwindows across eligible fixture flats.
All three new service methods reject missing/reversed/future-only dates with
the same error as the baseline occupancy service.

## Checks run and results

- Read AGENTS.md, DEPLOYMENT_SAFETY.md, tracking STATUS, task and occupancy docs
  before implementation. Initial clean tree and branch roy confirmed.
- Baseline `dotnet build --no-restore`: PASS, 0 errors / 28 existing warnings.
- `dotnet build`: PASS, 0 errors / 28 warnings; warning messages compared against
  baseline with zero new warnings.
- Calculation harness: PASS, 32,197 assertions, 609 filter/window comparisons,
  plus the independent 496-subwindow daily oracle.
- Local SQL run: PASS, 31,511 guarded SELECT commands, exclusively explicit
  `localhost\SQLEXPRESS`, `ArdhDb`, Windows authentication, ReadOnly intent.
  The context throws on SaveChanges and the interceptor rejects non-SELECT and
  non-local commands. Only EF InMemory fixtures were seeded. No application host,
  migrations, EnsureCreated or SQL writes were run. Local data contained 18 flats,
  one non-deleted tenant and 18 Rent ranges; synthetic cases came from InMemory.
- Route/filter harness: PASS, 34 assertions. Reflection verified authentication,
  base route, GET route suffixes, query parameters and pagination defaults. For
  each new route, direct execution of the existing permission filter verified
  authenticated GET access, POST denial without occupancy_reports (including
  expenses-only permission), and allowance with occupancy_reports. No server ran.
- `git diff --check`: PASS. Final branch roy; no staging, commit or push.
- No production connections, browser/visual tests, migrations, deployments or
  local database writes.

Reproduction: `dotnet obj/l1-harness/L1Harness.dll` and
`dotnet obj/l1-harness/RoutesHarness.dll`. Sources, pre-change service,
`compile.rsp`, `routes.rsp`, `results.log` and `routes-results.log` are in the
ignored harness directory. Both executables were compiled directly with the
installed SDK csc and existing project assemblies: no test project or package
was added.
