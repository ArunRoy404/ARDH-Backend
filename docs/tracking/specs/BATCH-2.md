# Batch 2 — Spec (for Codex)

Issue: **P-04** — Occupancy report: filter by flat + received income per flat
Background: [../ISSUES.md](../ISSUES.md) (P-04) · Plan: [../PLAN.md](../PLAN.md)

## Rules for the implementer

- Work on branch **`roy`**. Do not touch `main`. Do not push.
- Change **only** the files/behaviour listed for your part. Anything else you think should change → write it in your report, do not change it.
- **No database migrations, no entity/DbContext/configuration changes, no data scripts.**
- Match the surrounding code style.
- Stage only the files you changed (`git add <paths>`), never `git add -A` / `git add .`.

## Agreed business rules (do not change)

- **Flat filter:** an optional apartment filter, applied to the report list, the summary and the Excel export. Chosen after a building is selected.
- **Two new money figures per flat**, for the selected date range:
  - **Received Rent** = sum of `IncomeRecord.Amount` where `IncomeType == Rent`.
  - **Other Received** = sum of `IncomeRecord.Amount` where `IncomeType` is `Maintenance`, `WaterCharge` or `Others`.
  - **Security deposits are excluded** (`IncomeType == SecurityDeposit` never counted).
  - A record counts only if: `ApartmentId` = that flat, `PaymentDate` (date part) is within the report window **after the window is clamped to today** (same `rangeStart` → `clampedTo` the report already uses), `Status` is `Paid` or `Partial`, and `IsDeleted == false`.
- Existing figures (occupied/vacant days, expected occupied rent, vacancy rent value, total potential rent) **must not change**.

---

## Part A — Backend (`C:\Users\ROY\Desktop\works\ARDH-Backend`)

### A1. API — `Web/Controller/OccupancyReportsController.cs`
Add `[FromQuery] Guid? apartmentId = null` to all three actions (`GET /api/occupancy-reports`, `GET /api/occupancy-reports/summary`, `GET /api/occupancy-reports/export`), placed right after `buildingId`, and pass it through. Update the XML summaries to mention the optional flat filter and the received figures.

### A2. Interface + service — `Application/Common/Interfaces/IOccupancyReportService.cs`, `Application/Services/OccupancyReportService.cs`
- Add `Guid? apartmentId` (right after `buildingId`) to `GetOccupancyReport`, `GetOccupancyReportSummary`, `ExportOccupancyReportToXlsx` and the private `BuildReportItems`.
- In `BuildReportItems`, filter apartments by `apartmentId` when it has a non-empty value, **in addition to** the building filter (both conditions apply; a flat not in the chosen building → empty result, no error).
- After the apartments are loaded, load income once:
  `IncomeRecordRepository.GetAllAsync(x => !x.IsDeleted && x.ApartmentId != null && apartmentIds.Contains(x.ApartmentId.Value) && (x.Status == IncomeStatus.Paid || x.Status == IncomeStatus.Partial) && x.PaymentDate >= rangeStart && x.PaymentDate <= clampedTo && x.IncomeType != IncomeType.SecurityDeposit)`
  (compare on dates, consistent with how the window is built), then group by apartment and by Rent vs. other types.
- Set the two new fields on each item, rounded with `Math.Round(value, 2, MidpointRounding.AwayFromZero)` like the existing figures.

### A3. View models — `CleanArchitecture.Shared/Models/Occupancy/`
- `OccupancyReportItemViewModel`: add `public decimal ReceivedRent { get; set; }` and `public decimal OtherReceived { get; set; }` (after `TotalPotentialRent`).
- `OccupancyReportSummaryViewModel`: add `TotalReceivedRent` and `TotalOtherReceived` (sums of the item values).

### A4. Excel export
Append two columns at the end of the header row and each data row: `ReceivedRent`, `OtherReceived` (formatted `F2` like the other money columns).

### A5. Docs + Postman
- `docs/occupancy-report.md`: document the `apartmentId` filter and the two new figures (rules above), in the existing style.
- `postman/Ardh_Postman_Collection.json`: on the existing occupancy-report requests (list, summary, export), add an optional, **disabled** `apartmentId` query param with a short description. Keep the JSON valid; change nothing else.

### Backend acceptance (reviewer runs locally; Codex: build only)
1. `dotnet build` succeeds, no new warnings in touched files.
2. With income records for one flat in the range: Paid Rent 1000 + Partial Rent 500 + Paid WaterCharge 200 + Paid SecurityDeposit 5000 + Pending Rent 700 + deleted Paid Rent 300 + Paid Rent dated outside the range 400 → `ReceivedRent = 1500`, `OtherReceived = 200`.
3. Same figures in summary totals and in the export's last two columns.
4. `apartmentId` filter → list `totalCount = 1`, summary `ApartmentCount = 1`, export has 1 data row.
5. `apartmentId` of a flat in another building than `buildingId` → empty list, zero summary, header-only export.
6. Without `apartmentId`, all existing figures are identical to before the change.

---

## Part B — Frontend (`C:\Users\ROY\Desktop\works\ardh-frontend`)

### B1. Flat filter — `src/components/OccupancyReports/OccupancyReportFilter/OccupancyReportFilter.jsx`
- Add a **Flat** select after the Building select, using `FormEntitySelect` with `useListHook={useApartments}`, `filters={{ buildingId: <selected building> }}`, `name="apartment"`, a static first option `{ value: "all", label: "All Flats" }` (same pattern as `ALL_BUILDINGS_OPTIONS`), option label = flat number.
- **Disabled while Building is "all"** (show "All Flats"), `enabled` only when a building is selected — the same flat number can exist in several buildings.
- When the Building value changes, set `apartment` back to `"all"` (not `""`) — skip the first render so a value restored from the URL is kept. (`useResetFieldOnChange` sets `""`, so either extend it with an optional reset value, or do the equivalent locally — your choice, explain in the report.)
- Keep the grid tidy with 4 filters (e.g. `lg:grid-cols-4`).

### B2. Page — `src/pages/dashboard/OccupancyReportsPage.jsx`
- Add `apartment: "all"` to `FILTER_DEFAULTS`, the form `defaultValues`, and the watch → `setUrlFilters` sync.
- Send `apartmentId` in `filterParams` when `apartment !== "all"` (so the list, summary and export all get it).
- `normalizedRecords`: add `receivedRent` and `otherReceived` using `formatCurrency`.
- `stats`: add **"Received Rent"** (`summaryData.totalReceivedRent`, emerald) and **"Other Received"** (`summaryData.totalOtherReceived`). Pass a `className` to `OccupancyReportsStats` so 8 stat cards lay out as 4 per row on large screens (`lg:grid-cols-4`).

### B3. Table + cards
- `src/components/DataTableColumns/occupancyReportColumns.jsx`: add columns **"Received Rent"** and **"Other Received"** after "Total Potential Rent", same styling pattern.
- `src/components/OccupancyReports/OccupancyReportsList/OccupancyReportCardsContainer.jsx` (mobile cards): show the same two values in the same style as the existing money rows.

### Frontend acceptance (reviewer runs in the local app)
1. Flat select is disabled while Building = "All Buildings"; after picking a building it lists that building's flats (searchable, paginated) with "All Flats" first.
2. Picking a flat → table shows 1 row, stats reflect only that flat, Export downloads a 1-row file.
3. Changing the building resets Flat to "All Flats".
4. Filters (incl. flat) survive refresh and navigating away/back (URL-backed).
5. "Received Rent" / "Other Received" columns, mobile cards and the 2 new stats show correct INR values matching the API.
6. `npm run build` passes; `npm run lint` shows no new errors in touched files (repo has pre-existing lint debt — report totals before/after).

## Report
Each part writes its own report (path given in the prompt) with: Status · Commits · Files changed · Spec mapping (per item) · Build/lint · Not changed but noticed · Open questions.
