# Batch 1 — Backend review (Claude)

_Date: 2026-11-26 · Branch `roy` · Commits reviewed: `2382ade` (Part B), `889f4f7` (Part C) · Codex report: [BATCH-1-backend-codex.md](BATCH-1-backend-codex.md)_

## Verdict: **PASSED** — no changes requested

## Code review against the spec
| Item | Result |
|---|---|
| B1 `ApartmentOccupancyHelper` | Matches spec (eligibility, started-latest / upcoming-earliest selection, exclude + include handling, UTC today). |
| B2 `TenantService.Create` | Past/inactive leases leave the slot untouched; eligible leases resolve the slot. Overlap validation unchanged. |
| B3 `TenantService.Update` | Old apartment recalculated only if it pointed at the tenant; requested apartment resolved per spec; apartments written only when changed. |
| B4 `TenantService.Delete`, B5 `TenantMoveOutService.CreateMoveOut` | `= null` replaced by recalculation. |
| B6 `DeletedHistoryService.Restore` (tenant) | Re-takes a free slot for an eligible tenant on a non-deleted apartment. |
| C1 permanent-delete audit | `IActivityService` injected; activity `PermanentDelete` + notification (category `admin`, same as Restore) written after the delete is saved; user name resolved with "Unknown user" fallback. |
| Scope | Only the 4 listed files changed. No migrations, no entity/config changes. Build: 0 errors, no new warnings. |

## Acceptance tests (local API + local DB, test data removed afterwards)
All **15 checks passed**:
1. Current A + back-dated past B → slot stays A; A moves out → flat vacant and listed in `status=vacant` ✅ (the original P-05 repro now fixed)
2. Future lease on vacant flat takes the slot ✅
3. Current + future: current keeps slot; after move-out the future tenant gets it ✅
4. Delete current tenant → flat vacant (past lease ignored) ✅
5. Restore deleted tenant → slot re-taken ✅
6. Edit status to `MovedOut` → vacant; back to `Active` → slot re-taken ✅
   _(first attempt failed only because the test sent `"Moved Out"`; the API's JSON value is `MovedOut` — test-input issue, not a code issue)_
7. Move tenant to another flat via edit → old flat vacant, new flat points to tenant ✅
- C: permanent delete → activity "Tenant 'B1T B ()' was permanently deleted by System Admin." + matching notification; tenant and history row gone ✅

No errors in the backend log during the run.

## Codex's "noticed" items — decisions
- `TenantMoveOutRecord` history entries have no `DeletePermanently` case (the record is already hard-deleted when the move-out is deleted, so permanent delete only removes the history row). Harmless; **no action** in this batch.
- Activity/notification are saved after the delete (not one transaction) — same pattern as the rest of the codebase; **accepted**.
- Tie on identical lease start dates → first candidate wins; overlapping Active leases are already rejected by validation, so ties are practically impossible. **Accepted.**
- Cosmetic: tenant history titles render as `Name (email)`, so a tenant without email shows `Name ()`. Pre-existing format; **not in scope**.
