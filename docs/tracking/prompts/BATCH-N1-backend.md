# Codex task — Batch N1, BACKEND (Variance report: one row per flat for the whole date range)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client follow-up on R3-05 (see `docs/tracking/STATUS.md`, row R3-07). Read `docs/occupancy-report.md` ("Monthly variance") and `docs/list-sorting.md` ("Variance (monthly)") first.

## Client feedback (2026-12-14)
"The report should not show multiple entries of a flat … it should be one line per flat in the selected date range, and then its corresponding values, variances etc."

## Decisions (agreed with the developer, 2026-12-14)
- **Replace** the month-by-month rows. No monthly option is kept.
- **One row per flat** for the selected window: Building · Flat · Occupied days · Expected rent · Received in bank · Variance.
- **Same figures as the Occupancy tab, exactly.** Build the rows from the occupancy calculation (`BuildReportItems`), not by summing months:
  - `OccupiedDays` = occupancy `OccupiedDays`
  - `ExpectedRent` = occupancy `ExpectedOccupiedRent`
  - `ReceivedRent` = occupancy `ReceivedRent`
  - `Variance` = occupancy `Variance`
  This removes the per-month rounding difference.
- Same set of flats as the Occupancy tab for the same filters (including flats with 0 / 0 / 0).
- Summary: drop `MonthCount`; keep `FlatCount`, `TotalExpectedRent`, `TotalReceivedRent`, `TotalVariance` (sums of the rows).
- Routes, query parameters, permission (`occupancy_reports`) and file name `variance_report.xlsx` stay the same.

## Background (verified in code)
- `Application/Services/OccupancyReportService.cs`: `GetVarianceReport` (~102), `GetVarianceReportSummary` (~114), `ExportVarianceReportToXlsx` (~129) all call `BuildVarianceItems` (~165), which splits each flat's timeline with `OccupancyCalculationHelper.SplitByCalendarMonth`. `BuildReportItems` (~201) builds the occupancy rows from the same `BuildFlatTimelines`.
- `OccupancyReportService.Sorting.cs` `SortVariance`: keys include `monthLabel`; default order building → flat → month.
- `ListSorting.Apply` returns **400** for an unknown `sortBy`.
- `Shared/Models/Occupancy/VarianceReportItemViewModel.cs` has `Month`, `MonthLabel`; `VarianceReportSummaryViewModel.cs` has `MonthCount`.
- `Web/Controller/OccupancyReportsController.cs` variance actions (~92–152): XML docs mention "monthly" and `monthLabel`.
- `SplitByCalendarMonth` is **also used by `ProrateRent`** in `OccupancyCalculationHelper` — do not remove or change it.

## Changes
1. **`BuildVarianceItems`**: replace the month loop with a projection of `BuildReportItems(...)` results into `VarianceReportItemViewModel` (fields above). Keep the default order building name → flat number (same as today minus the month). Do not change `BuildReportItems`, `BuildFlatTimelines`, `ComputeFlatRent` or any occupancy output.
2. **View models**: remove `Month` and `MonthLabel` from `VarianceReportItemViewModel`; remove `MonthCount` from `VarianceReportSummaryViewModel`. Remove any `using` that becomes unused.
3. **Summary**: `FlatCount` = number of rows; money totals = sums of the rows.
4. **Sorting** (`SortVariance`): remove `monthLabel`; keep `buildingName`, `flatNumber` (natural), `occupiedDays`, `expectedRent`, `receivedRent`, `variance`. Default order and tie-breaks: building name, flat number (drop the month tie-break).
5. **Export**: columns `BuildingName`, `FlatNumber`, `OccupiedDays`, `ExpectedRent`, `ReceivedRent`, `Variance` (amounts `F2`); final `TOTAL` row with total expected / received / variance in the matching columns; empty result = header only. Sheet name stays `Variance`.
6. **Controller XML docs**: remove "monthly" / "month" wording and `monthLabel` from the sortBy lists; describe it as rent variance per flat for the selected dates.
7. **Docs**: rewrite the "Monthly variance" section of `docs/occupancy-report.md` as "Variance report" (one row per flat, same figures as the occupancy row, endpoints, export columns; remove the rounding note — it no longer applies). Update `docs/list-sorting.md` "Variance (monthly)" → "Variance" and remove the `monthLabel` row.
8. Delete code that is now unused (e.g. `CultureInfo` usage only needed for month formatting) but **nothing else**. Do not touch the occupancy endpoints, K ranges, income, tenants or any other module.

## Checks
- `dotnet build`: 0 errors, no new warnings. No migration files.
- Harness in ignored `obj/` (EF InMemory fixtures + read-only local DB run like L1; **never production**; no test projects/packages; no writes):
  - **Occupancy report identical** to the pre-N1 copy for all filters/windows (rows, summary, export).
  - For every flat and filter/window: variance row `OccupiedDays`, `ExpectedRent`, `ReceivedRent`, `Variance` **exactly equal** to the occupancy row's `OccupiedDays`, `ExpectedOccupiedRent`, `ReceivedRent`, `Variance`; same flat count.
  - Window starting/ending mid-month; lease start (J) mid-month; tenant moving in/out mid-month; rent change mid-month (K ranges); fully vacant flat (0 expected); payment while vacant (negative variance); future `toDate` clamped.
  - Paging, default order, each sort key asc/desc; `sortBy=monthLabel` → 400.
  - Summary = sums of rows; `FlatCount` = row count; no `monthCount` in JSON; no `month`/`monthLabel` in row JSON.
  - Export: columns, totals row, empty export.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production. No writes to the local DB.

## Report
Write `docs/tracking/reports/BATCH-N1-backend-codex.md` (not committed): Status · Files changed · Rows (how built) · Summary · Sorting · Export · Occupancy-unchanged proof · Variance = occupancy proof · Checks run and results.
Then reply in chat with just the Status line and the report path.
