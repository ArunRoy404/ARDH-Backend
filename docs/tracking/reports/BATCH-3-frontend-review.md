# Batch 3 — Frontend review (Claude)

_Date: 2026-11-27 · Repo `ardh-frontend`, branch `roy` · Commit reviewed: `ce47b10` (Part B) · Codex report: [BATCH-3-frontend-codex.md](BATCH-3-frontend-codex.md)_

## Verdict: **PASSED** — no changes requested for the batch itself (see "Security finding" below)

## Code review against the spec
| Item | Result |
|---|---|
| B1 `DataTable` | Selection strictly opt-in (`selectable=false` → original columns untouched). Controlled `selectedIds`; header selects/clears visible rows with indeterminate state; checkbox cell clicks stop propagation; column has `enableHiding: false`. |
| B2 `BulkDeleteBar` | Count, Clear, Delete selected → existing `CommonDeleteDialog`; also blocks >100 client-side. |
| B3 hooks (×5) | `POST /<module>/bulk-delete` with `{ ids, password }` in the body; envelope handled correctly (axios interceptor returns `response.data`, so `({ data })` is the result); success + partial-failure toasts; same invalidations as the single-delete hooks. |
| B4 lists (×5) | Selection only on the module's own route (`useMatch`) and not when embedded; reset on page/filter/search change (filter-key pattern) and after success; wrong password keeps the selection. |
| Other tables | 9 other `DataTable` users listed by Codex; browser-verified Tenants/Apartments/Owners/Vendors show no selection column. |
| Lint / build | Lint totals unchanged (29 / 15, pre-existing); build passes. |

## Acceptance tests — real app in headless Chrome (local frontend → local API → local DB)
Test income rows 1,111 / 2,222 / 3,333 / 4,444 (tagged `B3F`); admin password temporarily replaced; all removed/restored afterwards. **23/23 passed:**
- Income page shows header + row checkboxes; selecting 2 rows → "2 selected"; checkbox clicks don't open details.
- Wrong password → nothing deleted, selection kept.
- Correct password → both rows soft-deleted in the DB, bar gone, rows gone from the table.
- Header checkbox selects every row on the page, clears on second click, indeterminate when partial.
- Typing in search clears the selection; clicking a row elsewhere still opens the details page.
- Expenses, Maintenance, Equipment, AMC Contracts pages have the selection column; Tenants, Apartments, Owners, Vendors do not.
- No page errors.

## Security finding (pre-existing, found by Codex) — **recommend fixing before release**
`src/components/shared/CommonDeleteDialog/CommonDeleteDialog.jsx` line 44:
`console.log(\`Deleting ${itemType} "${itemName}":\`, data);` — `data` contains **`adminPassword`**, so every delete (single or bulk, in every module) prints the admin password in plain text to the browser console. This is **live in production today**.

## Other noticed items (pre-existing)
- Same dialog says "permanently delete … cannot be undone", but these deletes are soft deletes restorable from Deleted History.
- The Maintenance delete hooks (single + bulk) don't invalidate equipment queries, although deleting an open linked request changes the equipment status → equipment list can show a stale status until refresh.

---

## Fix-up review — commit `f621621` (2026-11-27) · Codex report: [BATCH-3-frontend-fixup-codex.md](BATCH-3-frontend-fixup-codex.md)
**Verdict: PASSED.** Diff is exactly the 3 approved changes (2 files, +3 / −2):
- **F1** `console.log` of the form data (admin password) removed from `CommonDeleteDialog`. Repo-wide sweep: the only remaining `console.log` is an error log in `CommonImageUpload` (no sensitive data).
- **F2** Dialog text now: "You are about to delete **X**. It will be moved to Deleted History (Settings → Deleted History), where it can be restored if needed." All 16 callers are soft deletes recorded in Deleted History (verified on the backend); `HistoryDelete.jsx` (real permanent delete) untouched.
- **F3** `QUERY_KEYS.equipment.all()` invalidated after single and bulk maintenance deletes.

Real-app check (headless Chrome, temporary password, test row removed afterwards): bulk delete of one income record → new wording shown, old wording gone, record deleted in the DB, **11 console messages captured, none containing the password**. Lint totals unchanged (29 / 15); build passes.
