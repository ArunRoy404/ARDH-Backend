# Codex task — Batch L1, BACKEND (Monthly variance report, sharing the occupancy calculation)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client request R3-05 (see `docs/tracking/STATUS.md`). Read `docs/occupancy-report.md` first (H, J, K changes).

## Decisions (agreed with the developer, 2026-12-14)
- **Rent only.**
- **Month-by-month:** for the chosen dates, one row per **flat per calendar month**: Month · Building · Flat · Occupied days · Expected rent · Received · Variance.
- **Expected = same definition as the occupancy report's variance:** the flat's dated rent (K2) for the **occupied days only** in that month, from the flat's lease start (J). Vacant month → expected 0.
- **Received** = Rent income, status Paid/Partial, not deleted, `PaymentDate` in that month (and within the flat's window), exactly as the occupancy report counts it.
- **Variance = Expected − Received** (positive = shortfall), same sign as the occupancy report.
- Shown as a **tab inside Occupancy Reports** (frontend L2), so access = the **occupancy_reports** permission: put the routes **under `/api/occupancy-reports/variance`** so `PermissionAuthorizationFilter` applies the existing rules unchanged.

## Background (verified in code)
- `Application/Services/OccupancyReportService.cs` `BuildReportItems` (~103): validates dates, `rangeStart`, `clampedTo` (today clamp), filters flats by building/apartment, loads rent income (~136), buildings, leases, Rent ranges (K2); per flat `aptStart` (J), clipped leases → `BuildTimeline` → `trimmedOccupied` + `gaps`; `ComputeFlatRent` (~277); rounding; `Variance`. Summary (~44) and export (~67) call it.
- `OccupancyCalculationHelper`: `ClampToToday`, `InclusiveDayCount`, `ClipToRange`, `SplitByCalendarMonth`, `ProrateRent`.
- Controller `Web/Controller/OccupancyReportsController.cs` (`[Route("api/occupancy-reports")]`).

## Changes
1. **Share, don't copy.** Refactor `BuildReportItems` so the per-flat work (validation, loads, `aptStart`, clipped leases, `trimmedOccupied`, gaps, Rent ranges, rent payments) lives in one private helper that returns a per-flat timeline object. The occupancy rows are built from it **exactly as today**; the variance rows are built from the same object. **The occupancy report's output must stay identical** (prove it with an old-copy comparison like K2).
2. **Monthly rows** from the shared timeline: for each flat, split `aptStart..clampedTo` with `SplitByCalendarMonth`; for each month chunk:
   - `OccupiedDays` = occupied days inside the chunk (from `trimmedOccupied` clipped to the chunk).
   - `ExpectedRent` = `ComputeFlatRent` over those clipped occupied intervals, rounded to 2 decimals (AwayFromZero).
   - `ReceivedRent` = sum of that flat's rent payments with `PaymentDate.Date` inside the chunk, rounded to 2 decimals.
   - `Variance` = rounded expected − rounded received.
   - Include every month in the window for every included flat (vacant months show 0 / 0 / 0 unless rent was received).
   - Order: building name, flat number, month ascending.
3. **View models** (Shared, e.g. `Models/Occupancy/`): `VarianceReportItemViewModel` (`ApartmentId`, `BuildingId`, `BuildingName`, `FlatNumber`, `Month` as the first day of the month (date), `MonthLabel` "MMM yyyy", `OccupiedDays`, `ExpectedRent`, `ReceivedRent`, `Variance`) and `VarianceReportSummaryViewModel` (`FlatCount`, `MonthCount`, `TotalExpectedRent`, `TotalReceivedRent`, `TotalVariance`; totals = sums of rows).
4. **Endpoints** (same query parameters and validation as the occupancy endpoints: `fromDate`, `toDate`, `buildingId`, `apartmentId`, `page`, `pageSize`):
   - `GET /api/occupancy-reports/variance` → `PaginatedList<VarianceReportItemViewModel>` (pageSize clamped 1–100).
   - `GET /api/occupancy-reports/variance/summary`
   - `GET /api/occupancy-reports/variance/export` → `variance_report.xlsx`, columns in this order: `Month` (yyyy-MM), `BuildingName`, `FlatNumber`, `OccupiedDays`, `ExpectedRent`, `ReceivedRent`, `Variance` (amounts `F2`), then one totals row `TOTAL` with total expected / received / variance (header only when empty).
5. **Docs:** add a "Monthly variance" section to `docs/occupancy-report.md` (definition, endpoints, export, the rounding note below).
6. Do not change the occupancy endpoints' behaviour, response shapes or export, K1 ranges, income, tenants, or any other module.

## Rounding note (document it)
Each month is rounded separately, so a flat's monthly expected values can add up to a few paise more or less than the same flat's Expected Occupied Rent on the Occupancy tab. Received rent always matches exactly. The screen shows whole rupees.

## Checks
- `dotnet build`: 0 errors, no new warnings. No migration files.
- Harness in ignored `obj/` (EF InMemory fixtures + read-only local DB run like K2; **never production**; no test projects/packages; no writes):
  - **Occupancy report identical** to the pre-L1 copy for all filters/windows (rows, summary, export).
  - For every flat: Σ monthly `ReceivedRent` = occupancy `ReceivedRent` exactly; Σ monthly `OccupiedDays` = occupancy `OccupiedDays`; Σ monthly `ExpectedRent` within ±0.01 × months of occupancy `ExpectedOccupiedRent`.
  - Window starting/ending mid-month; lease start (J) mid-month; tenant moving in/out mid-month; rent change mid-month (K ranges); vacant month (0 expected); payment in a vacant month (negative variance); future `toDate` clamped.
  - Paging/order; summary = sums; export columns, totals row, empty export.
  - Route check: `/api/occupancy-reports/variance*` covered by the occupancy_reports permission rule.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production. No writes to the local DB.

## Report
Write `docs/tracking/reports/BATCH-L1-backend-codex.md` (not committed): Status · Files changed · Shared calculation (where) · Monthly rows · Endpoints · Export · Occupancy-unchanged proof · Checks run and results.
Then reply in chat with just the Status line and the report path.
