Status: COMPLETE

Implemented Batch M1 backend sorting on branch `roy`, starting from clean HEAD `b87acff`. All changes remain uncommitted and unstaged. No production connections, frontend edits, browser tests, database migrations, schema changes, new packages, or writes to the local SQL database.

## Files changed

- `src/CleanArchitecture/Application/Common/Interfaces/IApartmentService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IExpenseRecordService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IIncomeRecordService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IOccupancyReportService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/ITenantService.cs`
- `src/CleanArchitecture/Application/Common/Interfaces/IWaterTankerReportService.cs`
- `src/CleanArchitecture/Application/Services/ApartmentService.cs`
- `src/CleanArchitecture/Application/Services/ExpenseRecordService.cs`
- `src/CleanArchitecture/Application/Services/IncomeRecordService.cs`
- `src/CleanArchitecture/Application/Services/OccupancyReportService.cs`
- `src/CleanArchitecture/Application/Services/TenantService.cs`
- `src/CleanArchitecture/Application/Services/WaterTankerReportService.cs`
- `src/CleanArchitecture/Web/Controller/ApartmentController.cs`
- `src/CleanArchitecture/Web/Controller/ExpensesController.cs`
- `src/CleanArchitecture/Web/Controller/IncomeController.cs`
- `src/CleanArchitecture/Web/Controller/OccupancyReportsController.cs`
- `src/CleanArchitecture/Web/Controller/TenantController.cs`
- `src/CleanArchitecture/Web/Controller/WaterTankerReportsController.cs`
- `docs/list-sorting.md`
- `src/CleanArchitecture/Application/Common/Utilities/ListSorting.cs`
- `src/CleanArchitecture/Application/Services/ApartmentService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/ExpenseRecordService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/IncomeRecordService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/OccupancyReportService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/TenantService.Sorting.cs`
- `src/CleanArchitecture/Application/Services/WaterTankerReportService.Sorting.cs`
- `docs/tracking/reports/BATCH-M1-backend-codex.md` (this report)

## Shared helper and integration

`Application/Common/Utilities/ListSorting.cs` validates per-list whitelists and applies explicit sorting to the full filtered set before `Skip`/`Take`. All six services use the helper through matching list/export sorting methods; occupancy and monthly variance share one service.

- Optional `sortBy` and `sortDir` are appended to service/interface signatures, preserving existing callers. All fourteen list/export controller actions expose nullable `[FromQuery]` parameters and Swagger remarks listing their keys. Other endpoints are unchanged.
- Absent `sortBy` preserves each original ordering and its existing ties; a valid direction alone does not reorder. Explicit empty/unknown helper keys and invalid directions raise the existing BadRequest exception mapped to HTTP 400, including the allowed columns. Direction errors additionally list `asc, desc`.
- Inputs and string values compare case-insensitively. Missing/null and empty strings sort last in both directions. Numeric/date/bool-derived values use underlying values, not formatted currency/date labels.
- Flat/tanker strings compare numeric segments naturally, without integer overflow, including mixed identifiers and leading-zero ties.
- Explicit-sort ties retain existing default key comparisons, then ID. Occupancy/variance use ApartmentId; variance retains Month in its tie order. Apartments/tenants have no pre-existing `OrderBy`, so explicit-sort ties use ID. No ID ordering is added to the no-sort path.
- Related-name selectors load only IDs from all filtered rows for the requested name column: income building/flat; expense building/vendor; apartment current tenant; tenant building/flat; water building/flat/vendor. Existing page-only display lookups stay in place for other columns. The occupancy timelines already supply their names.
- Expense summary uses description with specific-item fallback, strips tags/comments (including tags with quoted `>` attributes), decodes entities and collapses whitespace. Vendor sorting follows company-name fallback, matching the table display.

## Allowed columns and mappings

The keys are the frontend column IDs; explicit IDs override accessor names in tenant columns. Actions, selection and attachment links are excluded. All 57 columns support both directions.

### Income

List: `GET /api/income`. Export: `GET /api/income/download-xlsx`.

| sortBy | Backend value |
|---|---|
| `type` | IncomeType (enum name) |
| `amount` | Amount |
| `flat` | Apartment.FlatNumber (natural order) |
| `building` | Building.BuildingName |
| `date` | PaymentDate |
| `method` | PaymentMethod (enum name) |
| `status` | Status (enum name) |

### Expenses

List: `GET /api/expenses`. Export: `GET /api/expenses/download-xlsx`.

| sortBy | Backend value |
|---|---|
| `category` | Category (enum name) |
| `summary` | Description, falling back to SpecificItem; HTML tags/comments removed, entities decoded, whitespace collapsed (table preview) |
| `amount` | Amount |
| `building` | Building.BuildingName |
| `vendor` | Vendor.CompanyName, falling back to Vendor.Name (table display) |
| `date` | ExpenseDate |
| `status` | Status (enum name) |

### Apartments

List: `GET /api/apartments`. Export: `GET /api/apartments/download-xlsx`.

| sortBy | Backend value |
|---|---|
| `flatNumber` | FlatNumber (natural order) |
| `nestawayId` | NestawayId |
| `apartmentType` | ApartmentType |
| `floor` | Floor |
| `currentTenantName` | Current Tenant.FullName |
| `expectedRent` | ExpectedRent |
| `status` | Occupied / Vacant from presence of CurrentTenantId |

### Tenants

List: `GET /api/tenants`. Export: `GET /api/tenants/download-xlsx`.

| sortBy | Backend value |
|---|---|
| `name` | FullName |
| `phone` | Phone |
| `building` | Building.BuildingName (same Unknown Building fallback as list) |
| `flat` | Apartment.FlatNumber (natural order; same Unknown Flat fallback as list) |
| `moveIn` | MoveInDate |
| `rent` | MonthlyRent |
| `status` | Status (enum name) |

### Occupancy

List: `GET /api/occupancy-reports`. Export: `GET /api/occupancy-reports/export`.

| sortBy | Backend value |
|---|---|
| `building` | BuildingName |
| `flat` | FlatNumber |
| `occupiedDuration` | OccupiedDays (numeric duration, rather than formatted months/days) |
| `vacantDuration` | VacantDays (numeric duration, rather than formatted months/days) |
| `occupancyRate` | OccupiedDays / TotalReportDays (zero for a zero-day report) |
| `totalPotentialRent` | TotalPotentialRent |
| `vacancyRentValue` | VacancyRentValue |
| `expectedOccupiedRent` | ExpectedOccupiedRent |
| `receivedRent` | ReceivedRent |
| `variance` | Variance |

### Variance (monthly)

List: `GET /api/occupancy-reports/variance`. Export: `GET /api/occupancy-reports/variance/export`.

| sortBy | Backend value |
|---|---|
| `monthLabel` | Month (chronological date, rather than formatted label) |
| `buildingName` | BuildingName |
| `flatNumber` | FlatNumber (natural order) |
| `occupiedDays` | OccupiedDays |
| `expectedRent` | ExpectedRent |
| `receivedRent` | ReceivedRent |
| `variance` | Variance |

### Water tankers

List: `GET /api/expenses/water-tankers`. Export: `GET /api/expenses/water-tankers/export`.

| sortBy | Backend value |
|---|---|
| `expenseDate` | ExpenseDate |
| `buildingName` | Building.BuildingName |
| `flatNumber` | Apartment.FlatNumber (natural order) (natural order) |
| `tankerNumber` | TankerNumber (natural order) |
| `timeOfDelivery` | TimeOfDelivery |
| `deliveryDriverName` | DeliveryDriverName |
| `managerInAttendance` | ManagerInAttendance |
| `litersFilled` | LitersFilled |
| `amount` | Amount |
| `vendorName` | Vendor.Name |
| `status` | Status (enum name) |
| `reference` | Reference |

## Exports and preserved filter contracts

All seven XLSX exports accept and forward the same sorting parameters and share the list's sorting definitions. They retain headers, data formatting, columns and totals rows; sorting a non-exported display column (such as apartment tenant/status or occupancy rate) still orders exported rows by that value. Export/list row order was verified for every key and direction on matching filtered sets.

**Existing expense difference, preserved:** the list accepts apartmentId and searches head/item/reference/description. Its pre-M1 export has no apartmentId parameter and also searches building/vendor/flat names. The task prohibits changing filters or other parameters, so M1 keeps these contracts. Identical sorting is applied to each existing selection; list/export row sets can still differ when those legacy filter differences apply. This behavior and its scope are documented in `docs/list-sorting.md`.

## Default-order proof

Before source edits, pre-M1 copies of all six services, ApartmentService.ChargeHistory and ReportService were saved in ignored `obj/m1-harness/`. Baseline class names were renamed for compilation; interface declarations were removed to permit old signatures. Baseline ReportService receives baseline income/expense services. Their filtering, paging, mapping and export bodies were unchanged.

The harness compares complete serialized page responses (items, all fields, counts, page and page size) and every decoded XLSX row/cell against these copies. XLSX comparison checks workbook content rather than binary ZIP timestamps. Both fixture and read-only local SQL runs cover unfiltered, matching/nonmatching search, building/flat/owner/vendor filters where supported, date bounds, enum filters and occupied/vacant filters, plus empty selections and out-of-range pages. Unsupported filter arguments are ignored by the harness for endpoints that do not accept them.

| Target | Identical default page/export comparisons, both data sources |
|---|---:|
| Income | 110 |
| Expenses | 100 |
| Apartments | 110 |
| Tenants | 100 |
| Occupancy | 90 |
| Monthly variance | 90 |
| Water tankers | 90 |
| ReportService income/expense reports and income/expense/combined exports | 60 |
| **Total** | **750** |

Original orders remain PaymentDate descending, ExpenseDate descending, repository enumeration for apartments/tenants, building/flat for occupancy, building/flat/month for variance, and date/time/tanker for water. No-sort output matches the baseline under all comparisons above.

## Checks run and results

| Check | Result |
|---|---|
| `dotnet build --no-restore -t:Rebuild -v minimal` | PASS: 0 errors, 28 existing warnings, exactly the same warning file/code/message identities as the baseline (source line shifts normalized); no new warnings |
| EF InMemory + guarded local SQL harness | PASS: **2,773 assertions**, including 750 default comparisons, **228 column/direction scenarios**, and **228 sorted-export comparisons** |
| Full paging and independent sort oracle | PASS: every allowed key asc/desc, all consecutive pages equal fully sorted rows, unchanged counts, null/empty last, numeric/date values, natural flat/tanker segments, leading zeros/very long identifiers, case-insensitive strings/inputs, default asc, stable ties |
| Related-name lookup scope | PASS: late-page names sort correctly across all name columns; repository tracing confirms only the selected expense name map expands before paging and is scoped to referenced IDs |
| Invalid sort values | PASS: list and export, nonempty and empty selections, unknown/action/empty keys, invalid direction with and without a key; mapped HTTP 400 with the correct per-list whitelist |
| Loopback MVC harness | PASS: **91 assertions** across the actual fourteen controller actions: optional FromQuery metadata, case-insensitive binding, direction forwarding, successful XLSX, and real HTTP 400 responses |
| Description preview edge cases | PASS: quoted `>` attributes, literal comparison text, HTML entities/whitespace, comments and specific-item fallback |
| SQL safety | PASS: **8,000 SELECT commands** against hard-coded `localhost\SQLEXPRESS/ArdhDb`; interceptors reject other targets, non-SELECT commands, scalar/nonquery operations, and overridden SQL SaveChanges; zero SQL writes |
| `git diff --check` | PASS |
| Scope audit | PASS: branch roy; frontend working tree clean; no migration/entity/config/package changes; no commit, push or staging |

Harness code, baseline copies, compiler response files and results remain under ignored `obj/m1-harness/`, with no test project or package added. The HTTP harness uses an isolated loopback-only MVC host with InMemory fixtures and an authorization bypass for routing/query checks; it does not start the application, background jobs or migration code. InMemory SaveChanges seeds disposable fixtures only. Builds and service/HTTP checks provide code/API validation; no browser/visual testing was performed.

Evidence: `obj/m1-baseline-build.log`, `obj/m1-final-build.log`, `obj/m1-harness/results.log`, `obj/m1-harness/http-results.log`, `obj/m1-harness/warnings.log`.
