# Codex task — Batch B, BACKEND (admin password out of the URL; no re-delete)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend code only. No database schema change, no migration, no new packages.

## Background (verified in code)
- 12 single-delete endpoints take the admin password as `[FromQuery] string? password` (it ends up in the URL — server/proxy logs and browser history), with an `X-Admin-Password` header fallback. Each controller repeats the same ~10-line check.
- `DELETE /api/tenants/{id}/move-out` (`TenantController.DeleteMoveOut`) has **no** admin-password check at all, although its Swagger says "400 Invalid admin password" and the frontend sends one.
- Single `Delete` in the services looks the record up with `FirstOrDefaultAsync`, which ignores the soft-delete filter, so deleting an already soft-deleted record "succeeds" again (adds a second Deleted History entry). Bulk delete already handles this (`contract == null || contract.IsDeleted` → "not found or already deleted").

## B1 — Password only in the `X-Admin-Password` header
Endpoints: `DELETE` `{id}` in **AmcContract, Apartment, Building, DeletedHistory, Equipment, Expenses, Income, Maintenance, Owner, Tenant, User, Vendor** controllers, plus **`DELETE tenants/{id}/move-out`**.
1. Add one shared helper (e.g. a `protected async Task<bool> IsAdminPasswordValidAsync(string? password)` on `BaseController`, or a small injectable service — your choice, keep it simple) holding the existing check: load settings, `StringHelper.Verify(password, settings.AdminPassword)`, false when settings missing or password empty. Same behaviour as today.
2. In each endpoint, replace `[FromQuery] string? password` + the header-fallback block + the inline check with a parameter `[FromHeader(Name = "X-Admin-Password")] string? adminPassword` and the helper. Invalid/missing → the **same** `400 { message = "Invalid Admin password." }` as now (keep each controller's existing message text/casing).
3. The query-string password is **no longer accepted** (a password sent only as `?password=` → 400).
4. **Move-out delete:** add the same header + check before calling `DeleteMoveOut`. Keep its 400 Swagger line.
5. Controllers that no longer need `IUnitOfWork` after this may drop it only if nothing else in the controller uses it.
- Do not change bulk-delete endpoints (they already take the password in the body), auth/roles, routes, or response bodies.

## B2 — An already-deleted record cannot be deleted again
In the single `Delete` of **AmcContract, Apartment, Building, Equipment, ExpenseRecord, IncomeRecord, MaintenanceRequest, Owner, Tenant, User, Vendor** services: when the record is not found **or `IsDeleted` is true**, throw that service's existing not-found exception (same message as today; for User keep the existing `BadRequestException` type and message). No history entry, no notification, no save.
- **Do not** change `GenericRepository.FirstOrDefaultAsync` (other callers rely on it seeing soft-deleted rows, e.g. uniqueness checks).
- **Do not** change `DeletedHistoryService.DeletePermanently` (it must keep working on soft-deleted rows) or `TenantMoveOutService.DeleteMoveOut` logic (move-out records have no `IsDeleted`).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`.
- No browser testing. `dotnet build` passes with 0 errors; no new warnings in touched files.
- If the repo has tests, run them. Otherwise a quick local API check with curl against `http://localhost:5240` is welcome but optional (local DB only — never production).

## Report
Write `docs/tracking/reports/BATCH-B-backend-codex.md` (not committed): Status · Files changed · B1 (helper + list of the 13 endpoints) · B2 (list of 11 services) · Build/tests.
Then reply in chat with just the Status line and the report path.
