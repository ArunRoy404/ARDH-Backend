# Batch 3 — Backend review (Claude)

_Date: 2026-11-27 · Branch `roy` · Commits reviewed: `fc5034c` (code), `4695341` (Postman) · Codex report: [BATCH-3-backend-codex.md](BATCH-3-backend-codex.md)_

## Verdict: **PASSED** — no changes requested

## Code review against the spec
| Item | Result |
|---|---|
| A1 models | `BulkDeleteRequest` (null/omitted `ids` normalised to empty → "Select at least one record."), `BulkDeleteResult`, `BulkDeleteFailure`. |
| A2 `AdminPasswordHelper` | Same logic as the single-delete controllers. Existing controllers untouched. |
| A3 endpoints | 5 × `POST /api/<module>/bulk-delete`; checks in the agreed order (empty → `Guid.Empty` → >100 distinct → password); password from body only. |
| A4 services | Single `Delete` refactored into load → private `SoftDeleteAsync` → unchanged notification. `BulkDelete`: de-dup, "not found or already deleted" failures, stop-and-report on unexpected error with change-tracker cleared, one summary notification. |
| Codex design choices (accepted) | **Income/Expenses:** in bulk, the record + history + activity are committed in **one** save (via the activity writer) — more atomic than the single path's two saves; single path unchanged. **Maintenance:** change tracker cleared after each record so two requests linked to the same equipment don't collide when re-attaching it — real issue, correctly handled. `ClearChangeTracker()` already existed on `IUnitOfWork` (added with bulk upload). |
| A5 Postman | 5 requests next to the single deletes; JSON valid. |
| Scope / build | 19 files, all within Part A; no migrations. Build: 0 errors, warnings unchanged (34). |

## Acceptance tests (local API + local DB; all test rows created and removed by the script; admin password temporarily replaced and restored)
**62/62 passed** — for each of Income, Expenses, Maintenance, Equipment, AMC Contracts:
1. 3 valid ids → `deleted 3`, all soft-deleted, 3 deleted-history rows, **exactly 1** summary notification, no per-record notifications; Income/Expenses 3 activities.
2. Mixed (2 valid + random + already-deleted + duplicate) → `deleted 2`, 2 × "Record not found or already deleted.", duplicate ignored.
3. Wrong password → 400 and nothing deleted; 101 ids → 400; empty list → 400.
4. Maintenance: two open requests linked to the same equipment bulk-deleted → equipment reset to "Operational", no error.
5. Single `DELETE` still works with its own notification.
6. A bulk-deleted record restores from Deleted History.

No runtime errors in the backend log.

## Codex's "noticed" items
- AutoMapper `NU1903` advisory — already on the maintenance list.
- Single deletes still accept the password in the query string — known (P-02 side note); out of scope, candidate for a later hardening pass.
- Repository single-record lookup includes soft-deleted rows (so single delete can "re-delete") — pre-existing; bulk path guards against it. Candidate for later hardening.
