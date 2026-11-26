# Batch 2 — Frontend review (Claude)

_Date: 2026-11-27 · Repo `ardh-frontend`, branch `roy` · Commit reviewed: `b54fe80` (Part B) · Codex report: [BATCH-2-frontend-codex.md](BATCH-2-frontend-codex.md)_

## Verdict: **PASSED** — no changes requested

## Code review against the spec
| Item | Result |
|---|---|
| B1 Flat filter | `FormEntitySelect` with `useApartments` scoped to the building, "All Flats" static option, disabled + not fetching while "All Buildings"; selected flat label kept via `useApartmentDetail` fallback when it is off the current options page. `useResetFieldOnChange` extended with an optional `resetValue` (default `""` keeps other callers unchanged). Grid → `lg:grid-cols-4`. |
| B2 Page | `apartment: "all"` in defaults/form/URL sync; `apartmentId` sent only when a building is selected; building change writes building + flat reset in one URL update (avoids a request with a stale flat); 2 new stats; stats grid `lg:grid-cols-4`. Query params now read from the URL-backed filters (single source of truth). |
| B3 Table + cards | Two columns after "Total Potential Rent"; same two values on mobile cards in the existing style. |
| Scope | 5 files, all allowed by the prompt. |
| Extra (accepted) | On mount the page also saves the current URL filters to the in-memory route store, so the sidebar link restores them even after a refresh. Small, harmless improvement — beyond the spec but in the spirit of P-01. |
| Lint / build | Lint totals unchanged (29 errors / 15 warnings, all pre-existing); build passes. |

## Acceptance tests — real app in headless Chrome (local frontend → local API → local DB)
Test income on flat 101 (Paid Rent 1500, Paid WaterCharge 200, tagged `B2T`, removed afterwards). **25/25 passed:**
- Default: Flat shows "All Flats" and is disabled; new columns and both new stat cards present.
- Choose building ARDH → Flat enabled → search "101" → select: URL has `apartment`, list + summary requests send `apartmentId`, table shows 1 row, ₹1,500 received rent and ₹200 other received shown.
- Export request sends `apartmentId`.
- Reload keeps the flat (URL, select label, 1 row).
- Building back to "All Buildings" → `apartment` removed from URL, Flat back to "All Flats" and disabled, all rows again.
- No page errors.

(First run failed only because Vite was still compiling the changed modules on first load and the table headers render upper-case — test-script timing/matching issues, fixed and re-run.)

## Noticed — for cleanup
- Loading skeleton is sized for 8 columns; the table now has 10 (cosmetic, only while loading).
