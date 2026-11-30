# Batch B backend report

Status: COMPLETE — B1 and B2 implemented and verified; ready for review.

## Scope

- Confirmed `git branch --show-current` returned `roy` before reading or changing task files. `git status --short` was empty before implementation.
- Backend repository only. All changes remain uncommitted and unstaged; no commit or push performed.
- No browser testing, production access, database access, schema changes, migrations, or new packages.
- Final status also showed an unrelated untracked `docs/tracking/reports/BATCH-B-frontend-codex.md` that appeared during the task. It was not created, edited, or removed by this task.

## Files changed

Paths below are relative to the repository root.

Controllers (12 files, 13 endpoints):

- `src/CleanArchitecture/Web/Controller/AmcContractController.cs`
- `src/CleanArchitecture/Web/Controller/ApartmentController.cs`
- `src/CleanArchitecture/Web/Controller/BuildingController.cs`
- `src/CleanArchitecture/Web/Controller/DeletedHistoryController.cs`
- `src/CleanArchitecture/Web/Controller/EquipmentController.cs`
- `src/CleanArchitecture/Web/Controller/ExpensesController.cs`
- `src/CleanArchitecture/Web/Controller/IncomeController.cs`
- `src/CleanArchitecture/Web/Controller/MaintenanceController.cs`
- `src/CleanArchitecture/Web/Controller/OwnerController.cs`
- `src/CleanArchitecture/Web/Controller/TenantController.cs`
- `src/CleanArchitecture/Web/Controller/UserController.cs`
- `src/CleanArchitecture/Web/Controller/VendorController.cs`

Services (11 files):

- `src/CleanArchitecture/Application/Services/AmcContractService.cs`
- `src/CleanArchitecture/Application/Services/ApartmentService.cs`
- `src/CleanArchitecture/Application/Services/BuildingService.cs`
- `src/CleanArchitecture/Application/Services/EquipmentService.cs`
- `src/CleanArchitecture/Application/Services/ExpenseRecordService.cs`
- `src/CleanArchitecture/Application/Services/IncomeRecordService.cs`
- `src/CleanArchitecture/Application/Services/MaintenanceRequestService.cs`
- `src/CleanArchitecture/Application/Services/OwnerService.cs`
- `src/CleanArchitecture/Application/Services/TenantService.cs`
- `src/CleanArchitecture/Application/Services/UserService.cs`
- `src/CleanArchitecture/Application/Services/VendorService.cs`

Report: `docs/tracking/reports/BATCH-B-backend-codex.md`.

## B1 — Header-only admin password

Reused the existing shared `AdminPasswordHelper.IsValidAsync(IUnitOfWork, string?)` in `src/CleanArchitecture/Application/Common/Utilities/AdminPasswordHelper.cs`. It already contains exactly the required settings lookup, missing-settings/empty-password rejection, and `StringHelper.Verify(password, settings.AdminPassword)` check. No duplicate helper or helper change was needed. Controllers retain `IUnitOfWork` because they pass it to this helper.

Each endpoint below binds `[FromHeader(Name = "X-Admin-Password")] string? adminPassword` and calls that helper before deletion. Removed the query password parameter, header fallback, and repeated inline validation. Invalid/missing passwords return the existing `400 { message = "Invalid Admin password." }`. Move-out deletion now performs the same check and keeps its existing `400` Swagger description, including its original casing.

| Controller action | Endpoint |
| --- | --- |
| `AmcContractController.Delete` | `DELETE /api/amc-contracts/{id}` |
| `ApartmentController.Delete` | `DELETE /api/apartments/{id}` |
| `BuildingController.Delete` | `DELETE /api/buildings/{id}` |
| `DeletedHistoryController.Delete` | `DELETE /api/deleted-history/{id}` |
| `EquipmentController.Delete` | `DELETE /api/equipment/{id}` |
| `ExpensesController.Delete` | `DELETE /api/expenses/{id}` |
| `IncomeController.Delete` | `DELETE /api/income/{id}` |
| `MaintenanceController.Delete` | `DELETE /api/maintenance/{id}` |
| `OwnerController.Delete` | `DELETE /api/owners/{id}` |
| `TenantController.Delete` | `DELETE /api/tenants/{id}` |
| `UserController.Delete` | `DELETE /api/users/{id}` |
| `VendorController.Delete` | `DELETE /api/vendors/{id}` |
| `TenantController.DeleteMoveOut` | `DELETE /api/tenants/{id}/move-out` |

Existing GUID route constraints, authorization/roles, response bodies, and bulk-delete endpoints are preserved. A correct password supplied only through `?password=` returns 400; query values do not override the header.

## B2 — Reject repeated deletion

Added `&& !x.IsDeleted` to the repository lookup predicate in the single `Delete` method of all 11 services: `AmcContractService`, `ApartmentService`, `BuildingService`, `EquipmentService`, `ExpenseRecordService`, `IncomeRecordService`, `MaintenanceRequestService`, `OwnerService`, `TenantService`, `UserService`, and `VendorService`.

Already-deleted records now reach the existing null-coalescing exception before any deletion work. Each original exception message remains unchanged. User deletion keeps its `BadRequestException` factory and existing self-delete guard; the other ten services keep their not-found exceptions. Rejected deletions produce no history, notification, save, or related-record changes.

`GenericRepository.FirstOrDefaultAsync`, `DeletedHistoryService.DeletePermanently`, `TenantMoveOutService.DeleteMoveOut`, and all bulk-delete logic remain unchanged.

## Build/tests

- Baseline `dotnet build --no-restore`: passed, 0 errors, 31 existing warnings.
- Final `dotnet build -flp:logfile=src/CleanArchitecture/obj/batch-b-build.log -v:minimal`: passed, 0 errors, 29 warning emissions. All 26 distinct final warnings also existed in the baseline; no new warnings, including in touched files. Existing nullable warnings and AutoMapper NU1903 advisories remain. Incremental compilation omitted the five shared-project warnings; restore repeated three advisory warnings.
- No existing automated test project or test suite was found in the solution/repository.
- Ran a temporary package-free .NET verification harness using the compiled application controllers/services. Its isolated MVC host listened only on an ephemeral loopback port, used stub services/repositories, and bypassed authentication only in the harness to exercise password binding. It did not start the application entry point or connect to any database.
- **104/104 HTTP checks passed:** eight cases for each of the 13 endpoints: missing header, empty header, wrong header, correct query password only, correct header, correct header with wrong query, wrong header with correct query, and missing settings. Checked status codes, exact invalid-password message, deletion ID, and that rejected requests never called deletion services.
- **22/22 service checks passed:** missing and already-deleted rows for each of the 11 services. Verified original error codes/messages and that no history, save, notification, or related-record action occurred.
- Source/diff assertions passed: all 13 header bindings present; query/fallback code removed; every existing controller attribute preserved; bulk-delete actions unchanged; each service diff limited to its single-delete predicate; protected helper/repository/permanent-delete/move-out implementations unchanged.
- `git diff --check`: passed.
- Verification harness and build logs remain in ignored build output. The harness can be rerun with `dotnet run --project obj/batch-b-verification/BatchBVerification.csproj --no-launch-profile --no-restore -v:quiet`; it adds no package references or tracked project files.
