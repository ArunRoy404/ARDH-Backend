# Batch R3-B1 backend — Codex report

Status: PASS — implemented and verified; uncommitted on `roy`.

## Files changed

- `src/CleanArchitecture.Shared/Models/Income/IncomeRecordViewModel.cs` — additive nullable `TenantName`.
- `src/CleanArchitecture/Application/Services/IncomeRecordService.cs` — page-scoped lease query, detail lease query, shared resolver and name mapping.
- `src/CleanArchitecture/Application/Services/IncomeRecordService.Sorting.cs` — Reports tenant sorting uses the shared resolver.
- `docs/list-sorting.md` — documents lease-date tenant mapping and corrected sort.
- `docs/tracking/reports/BATCH-R3B1-backend-codex.md` — this report.

## Rule (where)

`IncomeRecordService.ResolveTenantName` is the single private rule used by list mapping, detail mapping and Reports sorting. It matches Tenant.ApartmentId against the income flat and compares whole payment/lease days inclusively. Open-ended leases qualify. Overlaps choose the latest LeaseStartDate, then lowest tenant Id. No flat or matching lease returns null. Moved-out tenants remain eligible; repository global filters continue to hide soft-deleted tenants.

List mapping loads leases for the page's distinct flat IDs in one query and groups by flat. Detail mapping adds one query scoped to that income record's flat (none without a flat). The existing nested Apartment.CurrentTenantName mapping remains intact.

## Sort change

Reports `tenant` now sorts the resolved historical name for each payment. Only that sort loads leases for all filtered flats, before pagination; it no longer looks up current-tenant IDs through apartments. Existing case-insensitive comparison, null/empty-last behavior in both directions, PaymentDate-descending ties and record-ID ties remain intact. The main Income endpoint's whitelist remains unchanged.

## Unchanged proof

The ignored harness contains copies of the pre-change IncomeRecordService, ExpenseRecordService and ReportService sources, renamed for side-by-side execution against the same context. Comparisons remove only the additive TenantName property from JSON; every existing field, nested detail field, count and row order is compared.

- Income list, Reports income and Reports expense: defaults and every existing non-tenant sort key in both directions; five pages per scenario, filters and empty results matched the baseline.
- Income details: all existing fields matched the baseline; the new name matched an independent lease oracle.
- XLSX: compared parsed workbook cells, headers and order, avoiding ZIP metadata differences. Default and all non-tenant sorts matched baseline exports. Combined and `expense` alias exports also matched.
- Reports tenant sorting intentionally changes the old current-tenant ordering. Both directions were independently checked across two-row page boundaries, with nulls last. Existing row fields and export cells/headers were preserved; export order matched the corrected list.

## Checks run and results

- Initial branch `roy`; initial working tree clean. Read AGENTS.md, DEPLOYMENT_SAFETY.md, tracking status and task prompt before implementation.
- Baseline `dotnet build`: 0 errors, 28 existing warnings.
- Changed-code `dotnet build --no-restore`: 0 errors, the same 28 existing warnings; no new warnings.
- Final incremental `dotnet build`: 0 errors, 0 warnings (log: `obj/r3b1-final-build.log`).
- Harness compiled directly with the installed C# compiler and existing application references. No test project, package additions or application startup. All harness sources, baseline copies, binaries and logs are under ignored `obj/r3b1-harness/`.
- EF InMemory fixtures passed: Ravi/Priya historical example, inclusive start/end days with differing times, vacancy gap, no flat, moved-out Ravi, overlapping leases, equal-start lowest-ID tie, pre-lease payment and soft-deleted overlapping tenant exclusion.
- Independent oracle verified names on lists, detail and sorted reports. Tracing confirmed one page lease query for ordinary sorting, an additional filtered-set lease query only for Reports tenant sorting, and no extra apartment query for tenant sorting.
- Local SQL Express checks used a hard-coded `localhost\SQLEXPRESS` / `ArdhDb` connection with read-only intent. The context rejects SaveChanges; a command interceptor permits only SELECT readers on that local datasource and rejects scalar/nonquery commands. No migrations, EnsureCreated or host startup.
- Harness result: **5,395 assertions; 3,657 comparisons; 600 export cases; 17,390 guarded local SELECTs; zero SQL writes.** Logs: `obj/r3b1-harness/compile.log`, `obj/r3b1-harness/results.log`; build log: `obj/r3b1-build.log`.
- `git diff --check`: passed. No migration/schema/entity/package changes. Income create/edit, tenants, occupancy and other modules unchanged.
- No production connection, frontend changes, browser/visual testing, local database writes, commits, pushes or staging.

Ready for code review; developer/client screen checks remain outside this task.

