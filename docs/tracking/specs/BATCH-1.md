# Batch 1 — Spec (for Codex)

Issues: **P-01** (page reset) · **P-05** (preventive occupancy fix + permanent-delete audit trail)
Background: [../ISSUES.md](../ISSUES.md) · Plan: [../PLAN.md](../PLAN.md)

## Rules for the implementer

- Work on branch **`roy`** in both repos. Do not touch `main`.
- Change **only** the files/behaviour listed here. If you think something else should change, write it in your final summary — do not change it.
- **No database migrations. No data scripts.** No changes to entities, DbContext or EF configurations.
- Match the surrounding code style (naming, comment density, async patterns, primary-constructor DI).
- Backend must build: `dotnet build` in `ARDH-Backend`. Frontend must pass `npm run lint` and `npm run build` in `ardh-frontend`.
- Commit per part (A, B, C) with clear messages; do not push.

Repos:
- Frontend: `C:\Users\ROY\Desktop\works\ardh-frontend` (Vite + React 19, React Router 7, TanStack Query, zustand)
- Backend: `C:\Users\ROY\Desktop\works\ARDH-Backend` (.NET 8, EF Core, SQL Server)

---

## Part A — P-01: list resets to page 1 after returning from "View Details" (frontend)

### Root cause
- `src/components/shared/CommonSearch/CommonSearch.jsx` calls `onSearch(debouncedSearch)` in an effect that also runs **on mount**, emitting the unchanged (usually empty) search value.
- List pages wire it as `onSearch={(val) => setFilters({ search: val })}`.
- `src/hooks/useUrlFilters.js` → `setValues` treats any key other than `page`/`pageSize` as a filter change and resets `page` to the default **without checking whether the value actually changed**. So every list mount resets the page to 1 and overwrites the remembered page in `useFilterMemoryStore`.

### A1. `src/hooks/useUrlFilters.js` — `setValues`
- Compare each incoming key against the **current** value (`valuesRef.current` for persist mode, the updater's `current` for local mode) using a normalized comparison: treat `undefined`, `null` and `""` as equal; compare other values as `String(a) === String(b)` (URL values are strings, defaults may be numbers).
- `filtersChanged` = at least one key **other than** `page`/`pageSize` whose normalized value differs.
- Reset `page` to `defaults.page ?? 1` **only** when `filtersChanged` is true and `"page"` is not in `partial`.
- If, after merging, **no key in `defaults` differs** from the current values: return early — do not call `rememberFilters`, do not call `setSearchParams` (persist mode); return `current` unchanged from the updater (local mode).
- Keep everything else (memory fallback, mount sync, `resetValues`, `{ replace: true }`) exactly as is. Update the hook's doc comment to say the page resets only when a filter value actually changes.

### A2. `src/components/shared/CommonSearch/CommonSearch.jsx`
- Do **not** call `onSearch` on mount.
- After mount, call `onSearch(debouncedSearch)` only when the debounced value differs from the last value that was emitted **or** received through the `value` prop (track it in a ref; update the ref when the `value`-resync effect runs).
- Keep the existing `value` resync behaviour.

### Acceptance (reviewer checks manually, local app)
1. Tenants list → go to page 3 → open "View Details" on a row → browser **Back** → still on **page 3**, same rows.
2. Same, but return via the **sidebar** link instead of Back → page 3.
3. Repeat 1 on Income, Expenses, Maintenance, Equipment, AMC, Apartments, Owners, Vendors, Users lists.
4. Typing in search resets to page 1; changing the building/status filter resets to page 1; "clear filters" still clears and goes to page 1.
5. Embedded lists using `{ persist: false }` (e.g. Income/Expenses/Maintenance tabs on an apartment's details page) still page and filter correctly, and their filters don't bleed into each other.
6. Refreshing the browser on `?page=3` keeps page 3.

---

## Part B — P-05: flat "current tenant" slot (backend, preventive)

### Root cause (reproduced locally)
- A flat is "vacant" iff `apartments.CurrentTenantId == null` (`ApartmentService` status filter).
- `TenantService.Create` gives the slot to **every** tenant created as `Active` — including a back-dated **past** lease (allowed by the overlap check).
- Move-out / status change / delete only clear the slot **if it points at that tenant**. So a past lease recorded after the current tenant steals the slot, and moving out the real tenant leaves the flat stuck as occupied.

### B1. New helper — `src/CleanArchitecture/Application/Common/Utilities/ApartmentOccupancyHelper.cs`
Static class (same style/namespace as `OccupancyCalculationHelper`):

- `public static bool HoldsOrAwaitsFlat(Tenant tenant, DateTime today)`
  `=> !tenant.IsDeleted && tenant.Status == TenantStatus.Active && (tenant.LeaseEndDate == null || tenant.LeaseEndDate.Value.Date >= today);`
- `public static Tenant? SelectCurrentTenant(IEnumerable<Tenant> candidates, DateTime today)`
  Filter with `HoldsOrAwaitsFlat`. Prefer leases already started (`LeaseStartDate.Date <= today`) → pick the **latest** `LeaseStartDate`. If none started, pick the **earliest** upcoming `LeaseStartDate`. Else `null`.
- `public static async Task<Guid?> ResolveCurrentTenantIdAsync(IUnitOfWork unitOfWork, Guid apartmentId, Guid? excludeTenantId, Tenant? includeTenant)`
  Load tenants of the apartment from the repository (exclude `excludeTenantId` **and** `includeTenant?.Id`), add `includeTenant` (the in-memory, possibly modified entity) if provided, return `SelectCurrentTenant(...)?.Id`.
- "Today" = `DateTime.UtcNow.Date` (same as `OccupancyCalculationHelper.ClampToToday`).

### B2. `TenantService.Create`
Replace the unconditional `if (newTenantStatus == TenantStatus.Active) { apartment.CurrentTenantId = tenant.Id; ... }` with:
- If `HoldsOrAwaitsFlat(tenant, today)` → `apartment.CurrentTenantId = await ResolveCurrentTenantIdAsync(uow, apartment.Id, null, tenant)`; update `UpdatedAt` only if the value changed.
- Otherwise (a past/historical lease, or not Active) → **leave `CurrentTenantId` unchanged**.
- Keep the existing overlap validation and everything else unchanged. Applies to bulk-uploaded tenants automatically (they go through `Create`).

### B3. `TenantService.Update`
Replace the `CurrentTenantId` block (old-apartment / requested-apartment / status-transition branches) with:
- **Apartment changed:** old apartment — if `oldApartment.CurrentTenantId == tenant.Id` → set to `ResolveCurrentTenantIdAsync(uow, oldApartment.Id, tenant.Id, null)`. New apartment — if `HoldsOrAwaitsFlat(tenant, today)` → set to `ResolveCurrentTenantIdAsync(uow, requestedApartment.Id, null, tenant)`.
- **Same apartment:** if `HoldsOrAwaitsFlat(tenant, today)` → `ResolveCurrentTenantIdAsync(uow, apartment.Id, null, tenant)`; else if `apartment.CurrentTenantId == tenant.Id` → `ResolveCurrentTenantIdAsync(uow, apartment.Id, tenant.Id, null)`.
- Call `ApartmentRepository.Update` + set `UpdatedAt` only for apartments whose `CurrentTenantId` actually changed.
- Leave rent-history logic, validation, activity/notification calls unchanged.

### B4. `TenantService.Delete`
Replace `apartment.CurrentTenantId = null` (inside the `== tenant.Id` check) with `ResolveCurrentTenantIdAsync(uow, apartment.Id, tenant.Id, null)`.

### B5. `TenantMoveOutService.CreateMoveOut`
Same as B4: when `apartment.CurrentTenantId == tenant.Id`, set it to `ResolveCurrentTenantIdAsync(uow, apartment.Id, tenant.Id, null)` instead of `null`. (The tenant is set to `MovedOut` in the same method, so it is excluded either way.)

### B6. `DeletedHistoryService.Restore` — case `"tenant"`
After `tenant.IsDeleted = false`: load the tenant's apartment; if it exists, is not deleted, and `HoldsOrAwaitsFlat(tenant, today)` → set `CurrentTenantId = ResolveCurrentTenantIdAsync(uow, apartment.Id, null, tenant)` (update only if changed).

### Acceptance (reviewer runs against the local API + local DB, then deletes the test data)
Use a vacant flat `F`.
1. **Original repro:** add current tenant A (lease 2026-01-01, open) → add back-dated past tenant B (2024-01-01 → 2024-12-31, Active) → `F.CurrentTenantId` must still be **A**. Move A out → `F` becomes **vacant** and appears in `GET /api/apartments?status=vacant&buildingId=…`.
2. **Future lease:** `F` vacant → add tenant C starting next month → `F` points to C (same as today's behaviour).
3. **Current + future:** A current, add C (starts after A's lease end) → `F` stays A; move A out → `F` points to C.
4. **Delete:** A current → delete A → `F` vacant (or the next valid tenant if one exists).
5. **Restore:** restore A from deleted history while `F` is vacant → `F` points to A again.
6. **Status edit:** edit A's status to Moved Out → `F` vacant; edit back to Active → `F` points to A.
7. **Apartment change:** move A from `F` to vacant flat `G` via edit → `F` vacant, `G` → A.

---

## Part C — Permanent delete leaves an audit trail (backend)

### Problem
`DeletedHistoryService.DeletePermanently` hard-deletes the entity (and children), then removes the deleted-history row, logging nothing — so nobody can see who permanently deleted what. (The flat 502 investigation could not attribute the permanent deletion.) The client reply promises this is added.

### C1. `DeletedHistoryService`
- Inject `IActivityService` (primary-constructor DI, like other services).
- Before deleting, capture `history.EntityType`, `history.EntityId`, `history.EntityTitle`, and the current user's display name (`ICurrentUser.GetCurrentUserId()` → `UserRepository`; fall back to "Unknown user").
- **After** `SaveChangesAsync` succeeds:
  - `CreateActivity("PermanentDelete", history.EntityType, history.EntityId, null, $"{EntityType} '{EntityTitle}' was permanently deleted by {userName}.", ct)`
  - `CreateNotificationInternal(<same category Restore uses>, "Record Permanently Deleted", <same text>, ct)`
- No other behaviour changes.

### Acceptance
1. Soft-delete a test income record → Settings → Deleted History → **Delete permanently** → dashboard "Recent Activities" shows "IncomeRecord '…' was permanently deleted by <admin name>." and a matching notification exists.
2. Restore flow unchanged.

---

## Deliverables
- Commits on `roy`: Part A (frontend repo); Parts B and C (backend repo).
- Final summary: files changed, anything you noticed but did not change, and any acceptance step you could not verify.
