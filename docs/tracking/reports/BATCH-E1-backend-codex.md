Status: PASS — implemented and verified; ready for review, uncommitted on `roy`.

Date: 2026-12-01

**Files changed**

- `src/CleanArchitecture/Application/Services/IncomeRecordService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IIncomeRecordService.cs`
- `src/CleanArchitecture/Web/Controller/IncomeController.cs`
- `docs/tracking/reports/BATCH-E1-backend-codex.md` (this report)

**Shared filter (where)**

`IncomeRecordService.GetFilteredRecords` (line 94) is the single private filtering helper, called by `GetPaginated` (line 47) and `ExportToXlsx` (line 660). It ANDs income type, status, building, apartment, owner, date bounds, and search. The existing trimmed, case-insensitive contains search across notes, transaction reference, building name, and flat number is preserved verbatim. Payment date descending ordering, pagination, view-model mapping, and all 11 XLSX columns remain unchanged.

**Owner filter**

When `ownerId` is supplied, one filtered apartment query resolves its current apartment IDs. Income must have a non-null apartment ID contained in that set. An owner with no apartments returns an empty list and a header-only XLSX. Existing repository soft-delete filters remain in effect. Verification included two owners, multiple buildings, conflicting owner/apartment filters, general income without an apartment, and reassignment of an apartment to a different current owner.

**Date bounds**

- Inclusive lower bound: `PaymentDate >= startDate.Value.Date`.
- Exclusive upper bound: `PaymentDate < endDate.Value.Date.AddDays(1)`.

Time components on query dates are discarded. Verification included start-day midnight, the tick before the start day, a midday payment and the final tick of the end day, and exclusion of next-day midnight. Both the income list/export and the existing Reports income list/export use these bounds through the shared service.

**API changes**

- `GET /api/income`: optional `[FromQuery] Guid? ownerId = null`.
- `GET /api/income/download-xlsx`: optional `[FromQuery] Guid? apartmentId = null` and `[FromQuery] Guid? ownerId = null`.
- Controller calls pass the new service arguments by name.
- Interface and implementation signatures append the new arguments with null defaults after the existing arguments. `ReportService` callers compile unchanged and default the new filters to null.
- Both endpoints' Swagger remarks document the flat's current owner, whole-day end dates, and AND semantics.

**Checks run and results**

- Initial `git branch --show-current`: `roy`; initial `git status --short`: clean. Final branch remains `roy`.
- Baseline and changed-code `dotnet build --no-restore -t:Rebuild -v:minimal`: both passed with **0 errors, 28 existing warnings**. Compared the complete unique warning lines: identical sets, **no new warnings**.
- Final `dotnet build -v:minimal`: passed with **0 errors, 0 warnings** (incremental; restore already up to date).
- `dotnet run --project obj/batch-e1-check/BatchE1Check.csproj`: passed. This is the task-authorized disposable harness in ignored `obj/`, referencing the existing backend and existing EF Core InMemory package. No tracked test project or package was added.
- **25 service list/XLSX scenarios**: owner alone; second owner; owner with no flats; apartment alone; exact apartment versus a similar flat number; owner plus dates; same-day dates with time components; individual date bounds; matching/conflicting owner and apartment; owner and building; all filters together; income type; status; building; notes/reference/building/flat search; whitespace search; search combined with owner; inverted date range; and no filters. Each compares independently expected records, order, list count, and unchanged XLSX headers. Each owner-filtered invocation resolves the owner's apartments exactly once.
- Additional service checks passed for pagination with total count, unchanged `ReportService` income list/export callers, whole-day report dates, and current-owner reassignment in both list and export.
- **50 HTTP checks**: the same 25 scenarios against both real controller routes in an isolated MVC host at an ephemeral `127.0.0.1` port. Verified query binding, returned records, XLSX content type, and filename. Only the disposable harness bypasses authorization; application auth code was unchanged.
- **105 SQL Server filter translations** passed using the actual captured repository predicates and `ToQueryString()`, including empty owner apartment sets. No SQL connection was opened. This verifies translation, not execution against a running SQL Server.
- Harness fixtures: 2 buildings, 4 apartments, and 11 income records, all held only in a uniquely named EF InMemory database. The in-memory store was deleted at successful completion. **No local SQL database data, production data, or client files were accessed or changed.** Harness source and logs remain ignored under `obj/` for review.
- `git diff --check`: passed. Code review confirmed only the three income implementation/API files and this report are changed; no schema, migration, packages, expense module, response shapes, or auth changes.
- No browser, visual, or screenshot testing. No staging, commit, push, deployment, or production operations.
