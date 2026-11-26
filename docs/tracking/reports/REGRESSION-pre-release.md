# Pre-release regression — all batches (Claude)

_Date: 2026-11-27 · Backend `roy` @ `db69182` · Frontend `roy` @ `cc46078` · Local API + local frontend + local DB only (no production access)_

## Result: **PASSED**
| Suite | Covers | Result |
|---|---|---|
| Batch 1 backend | P-05 flat occupancy (past/future leases, move-out, delete, restore, status edit, flat change) + permanent-delete audit | 15/15 |
| Batch 1 frontend | P-01 list page no longer resets to page 1 | 16/17 — the 1 is the **pre-existing** nested-button warning from `Logout.jsx` (not ours; in cleanup list) |
| Batch 2 backend | P-04 occupancy report flat filter, received rent / other received, summary, export | 14/14 |
| Batch 2 frontend | P-04 Flat select, columns, stats | 25/25 |
| Batch 3 backend | P-02 bulk delete API (5 modules, validation, password, partial success) | 62/62 |
| Batch 3 frontend | P-02 selection + bulk delete UI, no password in console | 23/23 |
| Batch 4 backend | P-03 zip endpoint, limits, attachment resolution, settings | 29/29 |
| Batch 4 frontend | P-03 Settings limits + info hints, zip picker, full import | 38/38 browser + 7/7 wrapper/DB |

First full run had 2 failures caused by the **test scripts**, not the app (status sent as `"Moved Out"` instead of the API's `MovedOut`; Excel row tags `<x:row>` not matched). Scripts corrected; both suites re-run and passed.

## Clean state afterwards
DB counts (tenants / income / expenses / maintenance / equipment / AMC / occupied flats / bulk uploads / deleted history) before = after = `1/5/5/0/2/2/1/14/28`; upload folders back to 0 new files; admin password restored; limits 100/10/1000.
