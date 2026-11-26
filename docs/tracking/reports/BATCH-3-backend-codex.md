# Batch 3 backend report

## Status

Done

## Commits

- `fc5034c Add bulk delete to five backend modules`
- `4695341 Document bulk delete in Postman`

Both commits are local on `roy`.

## Files changed

- `src/CleanArchitecture.Shared/Models/BulkDelete/BulkDeleteRequest.cs` defines record IDs and the optional body password.
- `src/CleanArchitecture.Shared/Models/BulkDelete/BulkDeleteResult.cs` defines the deleted count and initializes the failure list.
- `src/CleanArchitecture.Shared/Models/BulkDelete/BulkDeleteFailure.cs` defines a record ID and its failure reason.
- `src/CleanArchitecture/Application/Common/Utilities/AdminPasswordHelper.cs` verifies the supplied password against the settings row.
- `src/CleanArchitecture/Web/Controller/IncomeController.cs` adds and documents the Income bulk-delete action.
- `src/CleanArchitecture/Web/Controller/ExpensesController.cs` adds and documents the Expenses bulk-delete action.
- `src/CleanArchitecture/Web/Controller/MaintenanceController.cs` adds and documents the Maintenance bulk-delete action.
- `src/CleanArchitecture/Web/Controller/EquipmentController.cs` adds and documents the Equipment bulk-delete action.
- `src/CleanArchitecture/Web/Controller/AmcContractController.cs` adds and documents the AMC Contracts bulk-delete action.
- `src/CleanArchitecture/Application/Common/Interfaces/IIncomeRecordService.cs` adds the Income bulk-delete service contract.
- `src/CleanArchitecture/Application/Common/Interfaces/IExpenseRecordService.cs` adds the Expenses bulk-delete service contract.
- `src/CleanArchitecture/Application/Common/Interfaces/IMaintenanceRequestService.cs` adds the Maintenance bulk-delete service contract.
- `src/CleanArchitecture/Application/Common/Interfaces/IEquipmentService.cs` adds the Equipment bulk-delete service contract.
- `src/CleanArchitecture/Application/Common/Interfaces/IAmcContractService.cs` adds the AMC Contracts bulk-delete service contract.
- `src/CleanArchitecture/Application/Services/IncomeRecordService.cs` shares the Income delete logic and adds bulk processing.
- `src/CleanArchitecture/Application/Services/ExpenseRecordService.cs` shares the Expenses delete logic and adds bulk processing.
- `src/CleanArchitecture/Application/Services/MaintenanceRequestService.cs` shares the Maintenance delete logic and adds bulk processing that supports requests linked to the same equipment.
- `src/CleanArchitecture/Application/Services/EquipmentService.cs` shares the Equipment delete logic and adds bulk processing.
- `src/CleanArchitecture/Application/Services/AmcContractService.cs` shares the AMC Contracts delete logic and adds bulk processing.
- `postman/Ardh_Postman_Collection.json` adds five example requests beside the corresponding single-delete requests.
- `docs/tracking/reports/BATCH-3-backend-codex.md` records the implementation and verification and stays uncommitted.

## Spec mapping

- **A1** — The models are in `src/CleanArchitecture.Shared/Models/BulkDelete/`. The request normalizes an explicit JSON null or omitted `ids` to an empty list so the action returns “Select at least one record.” for both.
- **A2** — `AdminPasswordHelper.IsValidAsync` loads settings, returns false for missing settings or an empty password, and otherwise calls `StringHelper.Verify`. Each bulk action calls the helper once after validating IDs.
- **A3** — Each action validates the selection, checks for an empty GUID, enforces the 100-distinct-ID maximum, checks the body password, and returns `Ok(result)`. Each includes an XML summary and Swagger responses. The existing response filter exposes the success payload as `data.deleted` and `data.failed` on the wire.

| Module | A3 controller and POST route | A4 interface and service | A5 Postman folder |
| --- | --- | --- | --- |
| Income | `IncomeController.BulkDelete` at `/api/income/bulk-delete` | `IIncomeRecordService` and `IncomeRecordService.BulkDelete` | Income Management |
| Expenses | `ExpensesController.BulkDelete` at `/api/expenses/bulk-delete` | `IExpenseRecordService` and `ExpenseRecordService.BulkDelete` | Expenses Management |
| Maintenance | `MaintenanceController.BulkDelete` at `/api/maintenance/bulk-delete` | `IMaintenanceRequestService` and `MaintenanceRequestService.BulkDelete` | Maintenance Management |
| Equipment | `EquipmentController.BulkDelete` at `/api/equipment/bulk-delete` | `IEquipmentService` and `EquipmentService.BulkDelete` | Equipment Management |
| AMC Contracts | `AmcContractController.BulkDelete` at `/api/amc-contracts/bulk-delete` | `IAmcContractService` and `AmcContractService.BulkDelete` | AMC Contracts Management |

- **A4** — All five services de-duplicate IDs in first-seen order, record missing or deleted IDs as failures, and call their private `SoftDeleteAsync` per eligible record. If it throws, the service records its message, marks every remaining distinct ID as unprocessed, and clears the change tracker before any summary notification can save. Each module sends one summary in its existing notification category if at least one record was deleted.
- **A4 module details** — Income and Expenses save each bulk record, its history, and its activity together through the existing activity writer. The single-delete path retains both existing saves. Maintenance clears tracking after each successful bulk record so another request can update the same equipment.
- **A5** — Each example sends two UUID placeholders and one password placeholder in a JSON body. The descriptions cover the distinct-ID limit, partial success, and the response fields. The collection parsed successfully, each new request was verified beside its single-delete counterpart, and existing entries matched the original collection.

A1–A5 follow the specified behavior.

## Single-delete parity

Source comparison confirmed that all five single-delete controller actions and service lookups match the previous code. Each service retains its soft delete, updated timestamp, deleted-history row with the acting user's ID and deletion time, and existing notification.

| Module | Side effects and deleted history | Activity | Notification |
| --- | --- | --- | --- |
| Income | Soft-deletes the record and writes `IncomeRecord` history with the income type and amount with currency. | Writes the same `Delete` activity with the record and building IDs and the formatted amount. | `finance`, “Income Record Deleted”, `Income record of {record.Amount:N0} deleted.` |
| Expenses | Soft-deletes the record and writes `ExpenseRecord` history with the category and amount with currency. | Writes the same `Delete` activity with the record and building IDs and the formatted amount with currency. | `finance`, “Expense Record Deleted”, `Expense record of {record.Amount:N0} {ApplicationConstants.CurrencyCode} deleted.` |
| Maintenance | Soft-deletes the request and writes `MaintenanceRequest` history with the title and category. For an Open, InProgress, or Pending request, sets the linked equipment to `Operational` and updates its timestamp if the equipment exists. | None on delete. | `operations`, “Maintenance Request Deleted”, `Request '{maintenanceRequest.Title}' was deleted.` |
| Equipment | Soft-deletes the equipment and writes `Equipment` history with the name and brand. | None on delete. | `operations`, “Equipment Deleted”, `Equipment '{equipment.Name}' was deleted.` |
| AMC Contracts | Soft-deletes the contract and writes `AmcContract` history with the AMC code and title. | None on delete. | `operations`, “AMC Contract Deleted”, `AMC contract '{contract.ContractTitle}' was deleted.` |

## Build

| Command | Result | Warnings | Errors |
| --- | --- | ---: | ---: |
| `dotnet build` before changes | Succeeded | 34 | 0 |
| `dotnet build` after changes | Succeeded | 34 | 0 |

The final build reported zero warnings in changed files. Runtime acceptance, including restoration through Deleted History, is for the local reviewer as specified. No app or database was used for verification.

## Not changed but noticed

- Both builds reported existing `NU1903` warnings for AutoMapper 12.0.1.
- Single-delete actions still accept the admin password in the query string, as noted in P-02.
- The repository's single-record lookup includes soft-deleted rows. The single-delete path retains its existing lookup behavior.

## Open questions

None.
