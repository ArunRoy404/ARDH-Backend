# Codex task — Batch K2, BACKEND (Occupancy report uses the flat's dated rent)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client request R3-04, part 2 of 3 (K1 = dated charge ranges, done; K3 = frontend). Read `docs/apartment-charge-history.md` (K1) first.

## Decision (agreed with the developer, 2026-12-14)
The occupancy report's **expected rent for every day — occupied and vacant — is the flat's own Rent for that date**, taken from its `ApartmentChargeHistory` Rent ranges. **Days not covered by any Rent range use the flat's current `ExpectedRent`** (gaps allowed by K1). The tenant's rent / `TenantRentHistory` and the "preceding tenant's rent" rule are **no longer used by this report** (leave the tables, the tenant screens and their data untouched).

This intentionally **changes** Expected Occupied Rent, Vacancy Rent Value, Total Potential Rent and Variance for existing data. It does **not** change days, durations, received rent, the lease-start rule (J), filters, paging, sorting, response shape or export columns.

## Background (verified in code)
- `Application/Services/OccupancyReportService.cs` `BuildReportItems` (~103): per flat `aptStart..clampedTo` window (J1), leases → `occupiedIntervals` → `BuildTimeline` → `trimmedOccupied` + `gaps`; `ComputeOccupiedRent` (~276, tenant rent history) and `ComputeVacancyRent` (~328, preceding tenant / `apartment.ExpectedRent`); rounding to 2 decimals; `Variance = expected − received` (H1).
- `Application/Common/Utilities/OccupancyCalculationHelper.cs`: `ProrateRent(monthlyRent, start, end)` = monthly × days-in-chunk / days-in-month, per calendar month.
- `ApartmentChargeHistory` (`ApartmentChargeHistoryRepository`): `ApartmentId`, `ChargeType` (`Rent`/`Maintenance`/`Water`), `Amount` (monthly), `EffectiveFrom`, `EffectiveTo` (null = open), dates whole days, no overlaps per flat + type (K1).

## Changes
1. Load the **Rent** ranges for all flats in the report with **one** query (like the existing leases/rent-history loads), grouped by flat, ordered by `EffectiveFrom`.
2. One private helper, e.g. `ComputeFlatRent(apartment, rentRanges, start, end)`: walk `start..end` left to right; for each stretch covered by a Rent range use that range's amount, for each uncovered stretch use `apartment.ExpectedRent`; prorate each stretch with `ProrateRent`; return the sum.
3. `expectedOccupiedRent = Σ ComputeFlatRent(...)` over `trimmedOccupied`; `vacancyRentValue = Σ ComputeFlatRent(...)` over `gaps`. Keep the existing rounding, `TotalPotentialRent = rounded expected + rounded vacancy`, received rent and variance logic unchanged.
4. Remove `ComputeOccupiedRent`, `ComputeVacancyRent` and the `TenantRentHistory` load from this service if no longer used here (do not touch `TenantRentHistory` anywhere else). Leases are still needed for occupied/vacant days.
5. Update the comments and `docs/occupancy-report.md` ("Using the rent that actually applied at the time" section and the amount definitions): expected and vacancy rent now come from the flat's dated Rent ranges; uncovered days use the flat's current Expected Rent; tenant rent no longer used.
6. Do not change any other module, the K1 range logic, the frontend contract or the export column order.

## Checks
- `dotnet build`: 0 errors, no new warnings. No migration files.
- Harness in ignored `obj/` (EF InMemory fixtures; **never production**; no test projects/packages), plus a read-only before/after run on the **local DB**:
  - **Unchanged for every flat and range** (compare old service copy vs new): days, occupied/vacant days, durations, received rent, row set/order, paging, summary day/flat counts.
  - **Equivalence case:** flat with one Rent range covering the whole window and every tenant's rent equal to it → expected, vacancy, potential and variance identical to the old service.
  - Flat with **no** Rent ranges → potential = `ProrateRent(ExpectedRent, window)`, split correctly between occupied and vacant.
  - Two ranges with a change mid-month (e.g. 30,000 to 14 Mar, 33,000 from 15 Mar), a gap between ranges (gap days at current `ExpectedRent`), a range starting before the window and an open range running past it.
  - Tenant rent different from the flat rent → expected occupied uses the **flat** rent.
  - Lease start (J) still respected: no rent before `aptStart`.
  - Summary totals = sum of rows; variance = expected − received.
  - On the local DB, report per flat: old vs new expected/vacancy/potential/variance for one sample range (read-only; no data written), so the developer can see how much the figures move.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.** Never connect to production. No writes to the local DB.

## Report
Write `docs/tracking/reports/BATCH-K2-backend-codex.md` (not committed): Status · Files changed · Calculation (where) · What stays identical (proof) · What changes (local DB sample table old vs new) · Checks run and results.
Then reply in chat with just the Status line and the report path.
