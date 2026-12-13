# Codex task — Batch H1, BACKEND (Occupancy report: Variance replaces Other Received, column order)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client request R3-01 (see `docs/tracking/STATUS.md`, `docs/tracking/ISSUES.md` → Round 3).

## Decisions (agreed with the developer)
- **Variance = Expected Occupied Rent − Received Rent** for each apartment. Positive = shortfall, negative = more received than expected.
- "Received Rent" keeps the **same calculation** (all income of type Rent, status Paid/Partial, payment date in range). Only its display name changes to "Received in bank" — the JSON property stays `receivedRent`.
- **"Other Received" is removed** everywhere (row, summary, export).
- Column order on screen and in the export: Total Potential Rent and Expected Occupied Rent **swap positions** (both kept).

## Background (verified in code)
- `Application/Services/OccupancyReportService.cs`:
  - `BuildReportItems` (~line 103) computes per apartment `ExpectedOccupiedRent`, `VacancyRentValue`, `TotalPotentialRent`, `ReceivedRent` and `OtherReceived`. The income query (~line 136) loads all non-deposit types; the grouping (~line 142) splits Rent vs Maintenance/WaterCharge/Others.
  - `GetOccupancyReportSummary` (~line 44) sums the row values into the summary.
  - `ExportOccupancyReportToXlsx` (~line 67) has **its own header list (~line 78) and row builder (~line 83)** — it must be changed separately.
- View models: `CleanArchitecture.Shared/Models/Occupancy/OccupancyReportItemViewModel.cs` and `OccupancyReportSummaryViewModel.cs`.
- `Web/Controller/OccupancyReportsController.cs`: XML doc comments at ~lines 21, 45, 65 mention "other received income".
- `docs/occupancy-report.md`: documents `otherReceived` (~line 110), `totalOtherReceived` (~line 121) and the export columns (~line 125).
- Nothing else in the backend reads these fields (checked: dashboard occupancy overview is separate).

## Changes
1. **Item view model:** remove `OtherReceived`; add `public decimal Variance { get; set; }`.
2. **Summary view model:** remove `TotalOtherReceived`; add `public decimal TotalVariance { get; set; }`.
3. **`BuildReportItems`:**
   - Income query: keep the same filters but only `IncomeType.Rent` is needed now (Paid/Partial, not deleted, payment date in range, apartment in set). Drop the `OtherReceived` grouping; keep `ReceivedRent` exactly as calculated today.
   - `Variance = roundedExpectedOccupiedRent − roundedReceivedRent` (use the already-rounded values so row figures add up on screen).
   - Do **not** change occupied/vacant days, expected occupied rent, vacancy rent or total potential rent calculations.
4. **Summary:** `TotalVariance = items.Sum(x => x.Variance)`; remove `TotalOtherReceived`. Everything else unchanged.
5. **Export** — headers and row values in this exact order:
   `BuildingName, FlatNumber, TotalReportDays, OccupiedDays, VacantDays, OccupiedDuration, VacantDuration, TotalPotentialRent, VacancyRentValue, ExpectedOccupiedRent, ReceivedInBank, Variance`
   (amounts formatted `"F2"` as today; `ReceivedInBank` = `ReceivedRent`).
6. **Controller XML docs:** replace "other received income" wording with "received rent (shown as Received in bank) and variance (expected occupied rent minus received rent)". No route, parameter or auth changes.
7. **`docs/occupancy-report.md`:** update the sample row (`otherReceived` → `variance`), the summary field list (`totalOtherReceived` → `totalVariance`), the export column description, and add one line defining Variance.
8. Do not change any other module, the filters, paging, sort order or the date rules.

## Checks
- `dotnet build`: 0 errors, no new warnings.
- Local check against `http://localhost:5240` with the **local DB only — never production** (or a throw-away harness in ignored `obj/`; no test projects/packages added), using a date range that has rent income:
  - Each row: `variance == expectedOccupiedRent − receivedRent`; no `otherReceived` in the JSON.
  - Summary: `totalVariance` equals the sum of row variances and equals `totalExpectedOccupiedRent − totalReceivedRent`; no `totalOtherReceived`.
  - `receivedRent`, `expectedOccupiedRent`, `vacancyRentValue`, `totalPotentialRent`, days: **identical to before the change** for the same filters (compare before/after).
  - Export: 12 columns in the order above; values match the list.
  - Do not leave test data in the local DB (or report exactly what was added).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production.

## Report
Write `docs/tracking/reports/BATCH-H1-backend-codex.md` (not committed): Status · Files changed · Variance calculation (where) · Export columns · Before/after comparison · Checks run and results.
Then reply in chat with just the Status line and the report path.
