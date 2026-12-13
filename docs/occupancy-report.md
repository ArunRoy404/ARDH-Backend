# Occupancy Report

A portfolio-wide report answering, for any date range: how many days was each apartment occupied or vacant, how much rent was expected, and how much income was received.

## What it computes, per apartment

For a selected `fromDate` → `toDate`:

1. **The window is clamped to today.** If `toDate` is in the future, the report uses today instead — it never calculates future occupancy. If `fromDate` itself is after today, the request is rejected (400).
2. **Every lease (`Tenant` record) for the apartment is checked for overlap** with the window — including leases that have since ended (moved-out tenants), not just the current one.
3. **Only the overlapping slice of each lease counts**: from whichever is later (lease start or `fromDate`), to whichever is earlier (lease end, `toDate`, or today).
4. **Multiple leases in the window are added together.** If an apartment changed tenants mid-window, both leases' occupied days contribute.
5. **Whatever's left over is vacant**: `Vacant Days = Total Report Days − Occupied Days`.
6. **Months are calendar-accurate**, not `totalDays / 30` — e.g. a full 365-day non-leap year shows as "12 months, 0 days," not "12.17 months."

## Rent figures

For each apartment, the report returns five amounts:

- **Expected Occupied Rent** — the flat's dated Rent prorated over occupied days; uncovered days use its current `ExpectedRent`.
- **Vacancy Rent Value** — the same flat dated Rent calculation over vacant days, with the same fallback.
- **Total Potential Rent** — the two added together.
- **Received in bank** (`receivedRent`) — sum of `IncomeRecord.Amount` for `Rent` payments.
- **Variance** — rounded Expected Occupied Rent minus rounded Received in bank; positive means a shortfall, negative means more received than expected.

Received in bank counts Rent records linked to the same apartment with a `PaymentDate` (date part) within the inclusive report window after clamping to today. Only records with status `Paid` or `Partial` and `IsDeleted == false` count. Security deposits and other income types are excluded.

### Using the rent that actually applied at the time

Both occupied and vacant days use the flat's **Rent** ranges in
`ApartmentChargeHistory`. Each range applies from `EffectiveFrom` through
`EffectiveTo`, inclusive; an empty end means open-ended. Maintenance and Water
ranges do not affect this report. Days outside all Rent ranges, including gaps
between ranges, use the flat's **current `Apartment.ExpectedRent`**.

The report splits each occupied or vacant interval at rate boundaries and prorates
each stretch by calendar month:

```
Period Rent = Monthly Rent × Applicable Days ÷ Days in that Calendar Month
```

Tenant `MonthlyRent`, `TenantRentHistory`, and the preceding tenant's rent are no
longer used by this report. Tenant records and their rent history remain unchanged.

**Worked example:** the flat has a Rent range of ₹10,000/month for January through
February and ₹12,000/month from March onward. January and March are occupied;
February is vacant. Expected Occupied Rent is **₹22,000**, Vacancy Rent Value is
**₹10,000**, and Total Potential Rent is **₹32,000**, regardless of tenant rents.
If February has no Rent range, its vacancy value instead uses the flat's current
`ExpectedRent`.

### Partial months

Rent is prorated by real calendar days in that specific month, not a flat 30-day assumption:

> A flat with an applicable Rent of ₹31,000/month occupied for just 1–15 January contributes `31,000 × 15 ÷ 31 = ₹15,000` for that stretch — not `31,000 × 15 ÷ 30`.

### Currency rounding

Per-apartment rent figures are rounded to 2 decimal places, and `Total Potential Rent` is always exactly `Expected Occupied Rent + Vacancy Rent Value` as displayed (rounded once, not independently, so the two line items always add up to the total shown).

## The clip example from the spec

> Apartment 201 has a lease from 2 May 2025 to 1 May 2026. The user runs the report for 2 May 2025 → 31 Dec 2025.

Only 2 May 2025 → 31 Dec 2025 counts as occupied — the report doesn't reach into 2026 just because the lease technically runs that long, because the requested window ends 31 Dec 2025.

## One occupancy record per apartment at a time

A data-integrity rule this feature depends on: **two active leases can no longer overlap in their dates for the same apartment.** Previously the system only checked "does this apartment already have *a* current tenant," which didn't actually look at dates — a backdated/historical lease could be blocked even when it didn't really conflict, and (in principle) two genuinely overlapping active leases were possible. Creating or updating a tenant now checks real date-range overlap against every other *active* lease on that apartment.

## API

All endpoints require the `occupancy_reports` permission-bearing role for non-GET use (in practice, reads are open to any authenticated user, matching every other report module — see Permissions below). Base route: `/api/occupancy-reports`.

### `GET /api/occupancy-reports`

Paginated, per-apartment breakdown.

| Query param | Required | Description |
|---|---|---|
| `fromDate` | Yes | Report window start (`YYYY-MM-DD`) |
| `toDate` | Yes | Report window end (`YYYY-MM-DD`) — clamped to today |
| `buildingId` | No | Filter to one building |
| `apartmentId` | No | Filter to one flat by UUID. When selecting a flat, choose a building first. A flat outside the specified building returns no results. |
| `page` / `pageSize` | No | Defaults `1` / `10` |

```json
{
  "items": [
    {
      "apartmentId": "a1f3b822-...",
      "flatNumber": "302",
      "buildingId": "b1f7b822-...",
      "buildingName": "Grand Plaza Towers",
      "totalReportDays": 365,
      "occupiedDays": 244,
      "vacantDays": 121,
      "occupiedDurationDisplay": "8 months, 1 day",
      "vacantDurationDisplay": "3 months, 30 days",
      "expectedOccupiedRent": 692000.00,
      "vacancyRentValue": 342833.33,
      "totalPotentialRent": 1034833.33,
      "receivedRent": 680000.00,
      "variance": 12000.00
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 10
}
```

### `GET /api/occupancy-reports/summary`

Same filters, no pagination — one object with totals across matching apartments (`apartmentCount`, `totalOccupiedDays`, `totalVacantDays`, `totalExpectedOccupiedRent`, `totalVacancyRentValue`, `totalPotentialRent`, `totalReceivedRent`, `totalVariance`). The received and variance totals sum the rounded per-apartment values.

### `GET /api/occupancy-reports/export`

Same filters, returns an `.xlsx` workbook with 12 columns in this order: `BuildingName`, `FlatNumber`, `TotalReportDays`, `OccupiedDays`, `VacantDays`, `OccupiedDuration`, `VacantDuration`, `TotalPotentialRent`, `VacancyRentValue`, `ExpectedOccupiedRent`, `ReceivedInBank`, `Variance`. All amounts are formatted to two decimal places; `ReceivedInBank` contains `receivedRent`.

### Errors

| Status | Cause |
|---|---|
| 400 | `fromDate`/`toDate` missing, `fromDate` after `toDate`, or `fromDate` after today |

## Permissions

New module: `occupancy_reports`, defaulted to `admin` and `property_manager` roles. Like every other reporting module (`income`, `expenses`, `reports`), reads are open to any authenticated user — the permission exists for consistency and any future write endpoint, not to lock down viewing today.

## Known limitations

- **Historical accuracy depends on lease data being clean going forward.** Two active leases can no longer be created overlapping, but pre-existing overlapping data (if any existed before this feature shipped) is handled defensively — the earlier-starting lease claims the contested days first — rather than double-counting, but it won't retroactively fix bad historical dates.
- **Historical rent accuracy depends on the flat's Rent ranges.** Older automatically seeded ranges are approximate history; staff can edit them. Missing ranges use current `ExpectedRent`, which can change historical report amounts when that field changes.
- **Report generation loads all matching apartments into memory** before paginating, the same pattern the existing Income/Expense reports already use — fine at the scale of a single portfolio, not built for huge multi-tenant deployments.

## ARDH lease start

An apartment's optional `LeaseStartDate` (ARDH Lease Start) is the date ARDH took it over from the owner, separate from a tenant's lease start. Its report window begins at the later of this date and `fromDate`; earlier days are neither occupied nor vacant. Days, durations, expected/vacancy rent and received rent all use that apartment window. A flat whose ARDH lease starts after the clamped end date is omitted. Summary `TotalReportDays` always describes the full selected range clamped to today, including when no flats qualify. Flats without this date keep their existing calculations.

Existing income is unchanged. New income (including bulk upload), and edits that change its date or flat, cannot be dated before the linked flat's ARDH lease start. Other edits and status-only updates remain allowed by this rule. Tenants are not blocked.

## Monthly variance

Rent-only monthly variance shares the occupancy report's per-flat timeline, ARDH
lease start, trimmed tenant intervals, dated Rent ranges and eligible payments.
Each included flat has one row per calendar month intersecting its own report
window, including vacant months. Partial first/last months count only days and
payments inside the window; future end dates are clamped to today.

`ExpectedRent` is dated flat rent prorated over occupied days only.
`ReceivedRent` counts non-deleted Paid/Partial Rent income by `PaymentDate.Date`,
including payments during vacancy. `Variance = ExpectedRent - ReceivedRent`:
positive is a shortfall; a vacant month with a payment has negative variance.
`Month` is the first day of the calendar month and `MonthLabel` is `MMM yyyy`.
Rows sort by building name, flat number, then month ascending.

- `GET /api/occupancy-reports/variance`: paginated monthly rows; same date and
  building/flat filters and validation as occupancy, page defaults to 1 and
  pageSize to 10 (clamped to 1-100).
- `GET /api/occupancy-reports/variance/summary`: same filters, no pagination;
  `FlatCount` and `MonthCount` count distinct flats and calendar months present
  in the rows (zero when empty). Money totals sum all rounded monthly rows.
- `GET /api/occupancy-reports/variance/export`: same filters, all rows in
  `variance_report.xlsx`; columns are `Month` (`yyyy-MM`), `BuildingName`,
  `FlatNumber`, `OccupiedDays`, `ExpectedRent`, `ReceivedRent`, `Variance`.
  Amounts use `F2`. A final `TOTAL` row sums expected, received and variance;
  an empty result contains only the header.

These routes inherit the existing `occupancy_reports` authorization rules,
including authenticated GET access described above. Existing occupancy routes,
responses and export remain unchanged.

Each month is rounded separately to two decimals (AwayFromZero), so a flat's
monthly expected values can add up to a few paise more or less than the same
flat's Expected Occupied Rent on the Occupancy tab. Received rent always matches
exactly (income amounts are stored at two-decimal precision). The screen shows
whole rupees.
