# Codex task — Batch R3-B1, BACKEND (Tenant name on income records, from lease dates)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages, no data changes.** Existing bug R3-B1 (see `docs/tracking/STATUS.md`).

## The bug (verified)
`ardh-frontend/src/pages/dashboard/ReportsPage.jsx:122` shows `rec.tenantName`, but `IncomeRecordViewModel` (`CleanArchitecture.Shared/Models/Income/IncomeRecordViewModel.cs`) has no tenant field, so the Reports → Income "Tenant" column is always blank. `IncomeRecord` links only to a flat (`ApartmentId`), not to a tenant.

## Decision (agreed with the developer, 2026-12-14) — option D
Work out the tenant **when the list is built**, from the lease dates already stored:
- For an income record with a flat, the tenant is the one on that flat (`Tenant.ApartmentId`) whose lease covers the payment date: `LeaseStartDate.Date <= PaymentDate.Date` and (`LeaseEndDate` is null or `LeaseEndDate.Date >= PaymentDate.Date`).
- Several matches (overlapping legacy leases) → the one with the **latest `LeaseStartDate`**, then lowest `Id`.
- No match, or no flat → `null` (screen shows "-").
- Moved-out tenants are kept (move-out sets status + `LeaseEndDate`), so old payments resolve to the right person. Soft-deleted tenants are hidden by the global query filter — same as the occupancy report; that is fine.
- Example: flat 101, Ravi 01/01/2026–30/06/2026, Priya from 01/07/2026 → payment 05/03/2026 shows **Ravi**, payment 05/08/2026 shows **Priya**.

## Changes
1. `IncomeRecordViewModel`: add `public string? TenantName { get; set; }` (additive; existing fields unchanged).
2. `IncomeRecordService.GetPaginated` (page mapping ~line 55–90): load the leases for the **page's** flats in one query and fill `TenantName` with the rule above. Also fill it in `GetById` if that maps the same view model (keep it cheap: one query for that flat).
3. **Reports `tenant` sort** (`IncomeRecordService.Sorting.cs` ~lines 21–45, M2): currently sorts by the flat's **current** tenant. Change it to the **same lease-date rule**, so sorting matches what is displayed (load leases for all filtered flats only when `tenant` is the sort key, as M2 does for names). Update `docs/list-sorting.md` accordingly.
4. One shared private helper for the rule, used by both (2) and (3).
5. Exports unchanged (no new column). Income screen columns unchanged (the field is simply available).
6. Do not change income create/edit, tenants, occupancy, or any other module.

## Checks
- `dotnet build`: 0 errors, no new warnings. No migration files.
- Harness in ignored `obj/` (EF InMemory fixtures + read-only local DB; **never production**; no test projects/packages; no writes):
  - The example above (Ravi / Priya), a payment on the lease start day and end day, a payment in a vacancy gap → null, income without a flat → null, a moved-out tenant resolved for an old payment, overlapping legacy leases → latest start.
  - Reports `tenant` sort asc/desc follows the displayed names across page boundaries; nulls last.
  - All other fields, counts, order and exports **identical** to the pre-change copy (income list, reports income/expense, exports), with and without sort.

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. Do not edit the frontend repo. **No browser testing.** Never connect to production. No writes to the local DB.

## Report
Write `docs/tracking/reports/BATCH-R3B1-backend-codex.md` (not committed): Status · Files changed · Rule (where) · Sort change · Unchanged proof · Checks run and results.
Then reply in chat with just the Status line and the report path.
