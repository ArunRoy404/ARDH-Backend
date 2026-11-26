## Status

Done

## Commits

- `2382ade Fix current tenant selection for apartment occupancy`
- `889f4f7 Audit permanent deletions in activity and notifications`

## Files changed

- `src/CleanArchitecture/Application/Common/Utilities/ApartmentOccupancyHelper.cs` defines eligibility and selects the current tenant from stored leases and an optional in-memory tenant.
- `src/CleanArchitecture/Application/Services/TenantService.cs` applies the selection rule on create, update, and soft delete.
- `src/CleanArchitecture/Application/Services/TenantMoveOutService.cs` selects the next eligible tenant when the current tenant moves out.
- `src/CleanArchitecture/Application/Services/DeletedHistoryService.cs` recalculates occupancy on tenant restore and records the actor, activity, and notification for permanent deletes.

## Spec mapping

- B1 — `ApartmentOccupancyHelper.cs`, `HoldsOrAwaitsFlat`, `SelectCurrentTenant`, and `ResolveCurrentTenantIdAsync`. Uses UTC dates, prefers the latest started lease, and falls back to the earliest upcoming lease. The apartment query excludes both specified IDs before adding the in-memory tenant. No deviation.
- B2 — `TenantService.cs`, `Create`. Recalculates the slot for an eligible tenant, preserves its value for historical and inactive leases, and updates the apartment timestamp only when the slot changes. No deviation.
- B3 — `TenantService.cs`, `Update`. Recalculates the old apartment if it pointed to the departing tenant, resolves the requested apartment under the eligibility and same-apartment rules, and writes only apartments whose slot changes. No deviation.
- B4 — `TenantService.cs`, `Delete`. Resolves a replacement when the apartment points to the tenant being deleted. No deviation.
- B5 — `TenantMoveOutService.cs`, `CreateMoveOut`. Resolves a replacement when the apartment points to the tenant moving out. No deviation.
- B6 — `DeletedHistoryService.cs`, `Restore` (`tenant` case). After restoring an eligible tenant, resolves the slot for its existing, non-deleted apartment and writes the apartment only when the slot changes. No deviation.
- C1 — `DeletedHistoryService.cs`, constructor and `DeletePermanently`. Captures the entity details and actor before deleting. After the deletion save succeeds, creates the `PermanentDelete` activity and the matching `Record Permanently Deleted` notification in the `admin` category. No deviation.

## Build

`dotnet build` succeeded after `dotnet clean` with 34 warnings and 0 errors. The baseline also had 34 warnings, and the final build emitted zero warnings in the changed files.

Part B acceptance steps 1–7 and Part C acceptance steps 1–2 remain unverified against the local API and SQL Server. The app was never started during verification.

## Not changed but noticed

- `TenantMoveOutService.DeleteMoveOut` already removes the move-out record and adds a `TenantMoveOutRecord` history entry. `DeletedHistoryService.DeletePermanently` has no case for that entity type, so the permanent-delete path for those entries removes the history row itself.
- The deletion, activity, and notification are saved in sequence as specified. If a later save fails, the deletion can already be committed.

## Open questions

- P-05 background describes leases covering today. B1 and the acceptance scenarios explicitly cover upcoming leases, so the implementation follows the spec's future-lease rule.
- The spec leaves identical lease start timestamps unspecified. Selection uses the first eligible candidate in input order for a tie.
- The `Unknown user` fallback covers an empty user ID, a missing user, and a blank display name.
