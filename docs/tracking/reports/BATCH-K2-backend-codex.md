Status: PASS - Batch K2 backend implemented and verified; changes left uncommitted on roy.

## Files changed

- `src/CleanArchitecture/Application/Services/OccupancyReportService.cs`
- `docs/occupancy-report.md`
- `docs/tracking/reports/BATCH-K2-backend-codex.md` (this report)

Ignored verification artifacts are in `obj/k2-harness/` and `obj/k2-*-build.log`.
No project/package, entity, schema, migration, frontend, export-contract or K1 range-management changes.

## Calculation (where)

In `OccupancyReportService.cs:157`, one repository query loads only Rent ranges for
all matching flats. Ranges are grouped by apartment and ordered by EffectiveFrom.
The local SQL interceptor confirmed exactly one apartment_charge_history query
and zero tenant_rent_history queries for one report build.

At lines 188-191, both trimmed occupied intervals and vacancy gaps call the same
private `ComputeFlatRent` helper (line 277). It walks the interval left to right,
clips inclusive dated ranges to that interval, values uncovered head/internal/tail
stretches at the flat's current ExpectedRent, and calls the existing calendar-month
ProrateRent helper for each stretch. Zero rates count as covered days. Open ranges
are clipped to the interval end. Tenant rents and the preceding-tenant rule no
longer participate. Both old rent helpers and this service's tenant history load
were removed; tenant records, tables and other modules remain untouched.

Rounding remains at lines 193-194 (two decimals, AwayFromZero). Potential remains
the sum of rounded expected and vacancy amounts, and variance remains rounded
expected minus rounded received (lines 215-217). Received rent is unchanged.
Documentation now defines the flat-rate rule, fallback and historical limitation.

## What stays identical (proof)

The ignored harness compiles an old service copy from the initially clean tree
alongside the new service. Only its class/constructor name was changed to
BaselineService; it retains IOccupancyReportService and the original calculation.
The harness was compiled directly with the installed SDK's csc and existing
assemblies: no test project or new packages were created.

- 126 InMemory and 240 local DB filter/window comparisons (366 total), covering
  every fixture/local flat, each building, mismatched building/flat, no results,
  Guid.Empty filters, full/partial periods, leap February, December and a future
  end clamped to today.
- For each comparison, old/new row count, order, identity, response field names,
  total/occupied/vacant days, both duration strings and received rent match.
  Page 2/size 2, page 1/size 1 and out-of-bounds page/size clamping also match.
- Summary non-rent fields (including apartment count and report/occupied/vacant
  day counts) match. All five summary money totals equal sums of the new rows.
  Each row satisfies occupied + vacant = report days, potential = expected +
  vacancy, and variance = expected - received.
- Old/new XLSX headers/order and row count match; building, flat, day, duration
  and received cells match. All 12 existing columns remain in their original order.
- The constant-rate equivalence fixture has two tenants, a vacancy between them,
  one Rent range covering the window and equal flat/tenant rates. Its entire old
  and new report rows, including all four affected amounts, are identical.
- ARDH lease start still clips days, both rents and payments; a future start
  omits the flat. Legacy overlapping leases still count occupied days once.

## What changes

Expected Occupied Rent, Vacancy Rent Value, Total Potential Rent and Variance
can change with existing data because both occupied and vacant days now use flat
Rent ranges, with current ExpectedRent in every gap. Changes are demonstrated by
InMemory fixtures without writing to SQL Server:

- No ranges, current ExpectedRent 31,000, tenant rate 9,999, March occupied days
  1-10 and 21-31: expected 6,773.52 -> 21,000.00; vacancy 3,225.48 -> 10,000.00;
  potential 9,999.00 -> 31,000.00. Received is unchanged; variance changes by
  the same amount as expected.
- Fully occupied March with flat Rent 30,000 through March 14 and 33,000 from
  March 15: expected 31,645.16 despite the tenant's 9,999 rate. An unrelated
  Maintenance/Water range of 999,999 has no effect.
- Additional fixtures cover a gap between ranges at current ExpectedRent, ranges
  beginning before the report, open ends beyond the report, zero Rent, uncovered
  prefixes, and overlapping legacy leases. An independent daily oracle verified
  occupied and vacant amounts for all 496 March subwindows across seven eligible
  flats (3,472 row/window checks), including ARDH clipping and missing ranges.

### Local DB sample: 2026-12-01 through 2026-12-14 (inclusive)

Source: only `localhost\SQLEXPRESS`, database `ArdhDb`, Windows authentication.
Values below are old -> new, currency amounts to two decimals. Every qualifying
flat is included. There are 18 active flats, one non-deleted tenant and 18 Rent
ranges in this local database. In this sample all flats are vacant; existing flat
ranges/fallback yield the same amounts as the former vacancy rule. The observed
movement is zero for every row; the fixtures above prove non-zero changes.



## Checks run and results

- Read AGENTS.md, DEPLOYMENT_SAFETY.md, tracking STATUS, task prompt and K1 docs
  before changes. Initial branch roy and clean working tree verified; final branch
  remains roy. No staging, commits or pushes.
- Baseline `dotnet build --no-restore`: PASS, 0 errors / 28 existing warnings.
- `dotnet build`: PASS, 0 errors / 23 warnings (incremental Shared project).
- Final `dotnet build --no-incremental`: PASS, 0 errors / 28 warnings. Compared
  warning messages against baseline: zero new warnings.
- Harness final run: PASS, 28,388 assertions, 366 filter/window comparisons,
  plus the independent 496-subwindow daily oracle described above.
- Local read-only run: PASS, 6,958 guarded SELECT commands. The harness used an
  explicit loopback connection, Application Intent=ReadOnly, a SELECT-only
  command interceptor and a context that throws on SaveChanges. Only InMemory
  fixtures were seeded. No application host/startup was run, no EnsureCreated or
  migrations were called, and no local SQL data was written.
- `git diff --check`: PASS. Only the service, occupancy documentation and this
  report changed; ignored harness/logs stay outside tracked changes.
- No production connection, browser/visual testing, migration or deployment.

Reproduction artifacts (ignored, available in this workspace):
`obj/k2-harness/Program.cs`, `BaselineService.cs`, `compile.rsp`,
`K2Harness.dll`, `results.log`; run `dotnet obj/k2-harness/K2Harness.dll`.
Build logs: `obj/k2-baseline-build.log`, `obj/k2-build.log`,
`obj/k2-final-build.log`.
