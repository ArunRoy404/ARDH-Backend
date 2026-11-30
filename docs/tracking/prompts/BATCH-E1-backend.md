# Codex task — Batch E1, BACKEND (Income: owner filter, whole-day date range, export = list filters)

Repo: `C:\Users\ROY\Desktop\works\ARDH-Backend`, branch **`roy`**. Backend only. **No database schema change, no migration, no new packages.** Client issue R2-01/02 (see `docs/tracking/STATUS.md`).

## Background (verified in code)
- `IncomeRecordService.GetPaginated` (~line 31) already filters by `incomeType`, `status`, `buildingId`, `apartmentId`, `startDate`, `endDate` (all ANDed), plus a free-text `search` (contains over notes / reference / building name / flat number).
- There is **no owner filter**. Link: `IncomeRecord.ApartmentId` → `Apartment.OwnerId` (Guid, not null) → `Owner`.
- Date bounds are `PaymentDate >= startDate` and `PaymentDate <= endDate`; if a `PaymentDate` carries a time, entries later on the end day are dropped.
- `ExportToXlsx` (~line 622) duplicates the filter logic separately and has **no `apartmentId`** (and would get no owner filter) — so the exported file can differ from the list.
- Callers: `IncomeController.Get` (~line 31) and `DownloadXlsx` (~line 199); `ReportService.GetIncomeReport` (~line 27) and the income branch of its export (~line 109).

## Changes
1. **One shared filter.** Extract the filtering of income records into one private helper in `IncomeRecordService` used by **both** `GetPaginated` and `ExportToXlsx`, so list and export always match. It applies, all ANDed: `incomeType`, `status`, `buildingId`, `apartmentId`, **`ownerId`** (new), `startDate`, `endDate`, and the existing `search` (keep the search behaviour exactly as today). Keep the existing ordering (`PaymentDate` descending) and the existing view-model / XLSX columns unchanged.
2. **Owner filter** `Guid? ownerId`: keep only records whose `ApartmentId` belongs to an apartment with `OwnerId == ownerId` (the flat's **current** owner). Records with no apartment never match an owner filter. Resolve the owner's apartment ids with one query (e.g. `ApartmentRepository.GetAllAsync(a => a.OwnerId == ownerId)`) and filter by that id set; an owner with no apartments → empty result (not an error).
3. **Whole-day dates:** `startDate` → `PaymentDate >= startDate.Value.Date`; `endDate` → `PaymentDate < endDate.Value.Date.AddDays(1)` (the whole "To" day included). Applies to list and export (and therefore to the Reports income list/export that call them — intended).
4. **API:**
   - `GET /api/income`: add `[FromQuery] Guid? ownerId = null`.
   - `GET /api/income/download-xlsx`: add `[FromQuery] Guid? apartmentId = null` and `[FromQuery] Guid? ownerId = null`.
   - Update `IIncomeRecordService` signatures; add the new parameters as **optional with defaults at the end** or pass them by name, so `ReportService` keeps compiling and behaving the same (it passes `null` for them).
   - Update the Swagger summary/remarks of both endpoints to mention `ownerId` (flat's current owner) and that `endDate` includes the whole day.
5. Do not change any other module (expenses etc.), response shapes, auth, or the search behaviour.

## Checks
- `dotnet build`: 0 errors, no new warnings.
- Local check against `http://localhost:5240` with the **local DB only — never production** (or a throw-away harness in ignored `obj/`, no test projects/packages added): list and export return the same records for the same filters; `ownerId` alone, `apartmentId` alone, `ownerId + startDate + endDate`, owner with no flats → empty, and an entry on the end day is included. Do not leave test data behind in the local DB (or report exactly what was added).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main`. **No browser testing.**

## Report
Write `docs/tracking/reports/BATCH-E1-backend-codex.md` (not committed): Status · Files changed · Shared filter (where) · Owner filter · Date bounds · API changes · Checks run and results.
Then reply in chat with just the Status line and the report path.
