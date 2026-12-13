Status: Complete — ready for review; changes uncommitted on `roy`.

## Scope and safety

Read `AGENTS.md`, `DEPLOYMENT_SAFETY.md`, `docs/tracking/STATUS.md`, the M2 prompt, M1 sorting documentation/helper, and the referenced frontend column/display mappings before implementation. Initial branch was `roy` and the working tree was clean. No commits, pushes, staging, frontend edits, production connections, browser tests, database migrations, schema/entity changes, or new packages. SQL access was restricted to `localhost\SQLEXPRESS` / `ArdhDb`, with a SELECT-only interceptor and SaveChanges overrides that reject writes. Fixtures were saved only to EF InMemory.

## Files changed

- `docs/list-sorting.md`
- `docs/tracking/reports/BATCH-M2-backend-codex.md`
- `src/CleanArchitecture/Application/Common/Interfaces/IAmcContractService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IEquipmentService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IExpenseRecordService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IIncomeRecordService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IMaintenanceRequestService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IOwnerService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IReportService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IUserService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IVendorService.cs`
- `src/CleanArchitecture/Application/Services/AmcContractService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/AmcContractService.cs`
- `src/CleanArchitecture/Application/Services/EquipmentService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/EquipmentService.cs`
- `src/CleanArchitecture/Application/Services/ExpenseRecordService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/ExpenseRecordService.cs`
- `src/CleanArchitecture/Application/Services/IncomeRecordService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/IncomeRecordService.cs`
- `src/CleanArchitecture/Application/Services/MaintenanceRequestService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/MaintenanceRequestService.cs`
- `src/CleanArchitecture/Application/Services/OwnerService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/OwnerService.cs`
- `src/CleanArchitecture/Application/Services/ReportService.cs`
- `src/CleanArchitecture/Application/Services/UserService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/UserService.cs`
- `src/CleanArchitecture/Application/Services/VendorService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/VendorService.cs`
- `src/CleanArchitecture/Web/Controller/AmcContractController.cs`
- `src/CleanArchitecture/Web/Controller/EquipmentController.cs`
- `src/CleanArchitecture/Web/Controller/MaintenanceController.cs`
- `src/CleanArchitecture/Web/Controller/OwnerController.cs`
- `src/CleanArchitecture/Web/Controller/ReportsController.cs`
- `src/CleanArchitecture/Web/Controller/UserController.cs`
- `src/CleanArchitecture/Web/Controller/VendorController.cs`

The six new `*.Sorting.cs` partials share each list/export selector through the existing `ListSorting` helper. Interfaces/controllers add optional trailing query arguments; existing callers compile unchanged. Income/expense service methods accept a trailing `reportSort = false` caller option to choose the Reports column contract. M1 controllers never bind that option; their whitelists and behavior remain unchanged. No changes to `ListSorting` itself.

## Per-list whitelist and mapping

Explicit frontend IDs override accessor names. Actions, selection, attachments and image-only columns are excluded.

| List | Allowed sortBy → value |
|---|---|
| Owners | `fullName` → FullName; `phone` → Phone; `email` → Email; `city` → City; `status` → Status enum name |
| Vendors | `name` → Name; `company` → CompanyName; `phone` → Phone; `service` → VendorType; `status` → Status enum name |
| Equipment | `name` → Name; `type` → Type; `building` → BuildingName (Unknown Building fallback); `brand` → Brand; `status` → Status |
| Maintenance | `title` → Title; `category` → Category; `building` → BuildingName (Unknown Building fallback); `flat` → FlatNumber, natural order; `priority` → Priority enum name; `vendor` → CompanyName falling back to Name; `status` → Status enum name |
| AMC contracts | `amcCode` → AmcCode; `title` → ContractTitle; `type` → ContractType enum name; `equipment` → Equipment.Name (Unknown Equipment fallback); `vendor` → CompanyName falling back to Name (Unknown Vendor fallback); `frequency` → ServiceFrequency enum name; `amount` → ContractAmount; `status` → Status enum name |
| Users | `name` → Name; `phone` → Phone; `email` → Email; `city` → Address (frontend fallback); `role` → Role enum name; `receiveEmailNotifications` → boolean; `status` → Active/Inactive from IsActive |
| Reports income | `type` → IncomeType enum name; `amount` → Amount; `tenant` → Apartment.CurrentTenantId → Tenant.FullName; `building` → BuildingName; `flat` → FlatNumber, natural order; `date` → PaymentDate; `method` → PaymentMethod enum name; `status` → Status enum name |
| Reports expenses | `category` → Category enum name; `description` → Description/SpecificItem as decoded, stripped plain text using the M1 preview selector; `amount` → Amount; `building` → BuildingName; `vendor` → CompanyName falling back to Name; `date` → ExpenseDate; `status` → Status enum name |

All whitelists and export routes are documented in `docs/list-sorting.md` and controller Swagger remarks. Unknown keys/directions use the existing HTTP 400 exception mapping and include the allowed column list. Omitted direction is ascending; keys/directions are case-insensitive. Null/empty values remain last in both directions. Sorting runs before paging and ties use the existing default order, then Id.

Existing six-list lookup maps, already loaded for search/response mapping, are reused. Income/expense Reports reuse M1 selectors and scoped name lookups. Tenant sorting adds lookups for all filtered apartments and their referenced tenants only for that selected column; tracing proves the lookup includes rows beyond page 1.

### Existing tenant-display limitation

`ReportsPage.jsx` reads `tenantName`, but `IncomeRecordViewModel` does not provide it; the existing frontend Tenant cell is blank. M2 preserves the requested response shape and does not change frontend code. Tenant sorting resolves the flat's **current** tenant, following the association already used by income detail lookup. Income records contain no historical tenant reference. Missing current tenants sort last. Adding a displayed/historical tenant association requires separate scope.

## Exports

- Owners: `GET /api/owners/download-xlsx`.
- Equipment: `GET /api/equipment/download-xlsx`.
- Maintenance: `GET /api/maintenance/download-xlsx`.
- Reports income: `GET /api/reports/export?type=income`.
- Reports expenses: `GET /api/reports/export?type=expenses` (existing `expense` alias preserved).

Each accepts the corresponding list's sort parameters and exports all matching rows in that order. Existing columns, filters and workbook construction remain unchanged. Vendors, AMC contracts and users have no export in this batch.

`type=combined` deliberately ignores both sorting parameters, including invalid values, and preserves the existing date-descending merged ledger order. Verified against the baseline with no building filter, a matching building and an empty selection.

## Default-order proof

Before edits, copied all affected services and partials into ignored `obj/m2-harness/Baseline*.cs`, renamed classes, removed interface implementation from those isolated copies, and pointed the baseline ReportService at baseline income/expense services. Their original bodies/filters/paging/export code remain the comparison source.

Across EF InMemory fixtures and read-only local SQL, **624 default response/export comparisons passed**: complete paginated response JSON (including rows, counts and paging metadata) and parsed XLSX headers/cells/row order. Comparisons cover all eight lists and five export variants, applicable search/filter values, empty results and pages 1/2/4, plus combined exports. XLSX comparisons use logical worksheet contents because ZIP/workbook metadata is generated at export time.

Preserved defaults:

- Owners/users: repository enumeration; no added Id ordering without sortBy.
- Vendors/equipment/maintenance/AMC: CreatedAt descending, preserving existing ties.
- Reports income/expenses: PaymentDate/ExpenseDate descending, preserving existing ties.
- Combined export: existing ledger date descending.

A valid sortDir alone produces the baseline output. Explicit sorting alone appends Id after existing tie keys.

## Checks run and results

1. `dotnet build --no-restore -t:Rebuild`: **0 errors, 28 existing warnings, no new warnings**. Normalized file/code/message warning identities match the pre-M2 M1 full-build log (ignoring shifted line numbers). Both projects rebuilt.
2. M2 service harness: **4,261 assertions passed**, **624 default comparisons**, **208 column/direction scenarios**, **128 sorted-export comparisons**, **4,207 guarded local SELECTs**, zero SQL writes. Independent comparator checks every allowed key asc/desc against the full set and concatenated pages, including page 1/2 boundaries, null/empty values, natural flat ordering, stable ties and related names beyond the first page. Also checks case-insensitive inputs, omitted direction, direction-only defaults, filtered sorting, invalid keys/directions on empty/nonempty selections and exception-to-400 mapping.
3. Lookup trace: tenant prelookup occurs only for tenant sorting; the fixture resolves all 14 filtered apartments and their 10 referenced tenants before paging, while response maps remain page-scoped. Other M2 lists reuse their existing maps without extra queries.
4. Isolated loopback MVC harness: **77 assertions passed**, actual routing/query binding for all eight lists and five export variants; uppercase direction forwarding, valid XLSX responses and invalid-input HTTP 400. It uses EF InMemory and a synthetic admin identity. It does not start the application entry point, background jobs, migrations or a SQL connection.
5. Existing full M1 harness recompiled against the new assembly: **2,773 assertions passed**, **750 default comparisons**, **228 column/direction scenarios**, **228 sorted-export comparisons**, **8,000 guarded local SELECTs**, zero SQL writes. Covers all seven M1 lists, beyond the requested spot checks. Report-only tenant/description IDs remain rejected by M1 income/expense endpoints.
6. `git diff --check`: passed. Branch remains `roy`; no migration/package/frontend files changed; nothing staged or committed.

Harnesses, pre-change copies and logs remain ignored in `obj/`:

- `obj/m2-harness/Program.cs`, `compile.rsp`, `results.log`.
- `obj/m2-harness/Http.cs`, `http.rsp`, `http-results.log`.
- `obj/m2-harness/warnings.log`, `obj/m2-rebuild.log`.
- `obj/m1-harness/m2-regression-results.log`.

No visual checks were performed. Developer/client screen checks remain outside this backend task.
