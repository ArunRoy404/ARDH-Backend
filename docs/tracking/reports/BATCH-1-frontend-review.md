# Batch 1 — Frontend review (Claude)

_Date: 2026-11-27 · Repo `ardh-frontend`, branch `roy` · Commit reviewed: `2c7c605` (Part A) · Codex report: [BATCH-1-frontend-codex.md](BATCH-1-frontend-codex.md)_

## Verdict: **PASSED** — no changes requested

Codex marked its status "Partially done" only because repo-wide `npm run lint` fails. Verified: lint totals are **identical before and after** the change (29 errors, 15 warnings — all pre-existing, in other files); the two changed files have **0 errors** (1 pre-existing React Hook Form `watch()` warning). `npm run build` passes. So Part A is effectively complete; the spec's "lint must pass" rule was not achievable without touching out-of-scope files.

## Code review against the spec
| Item | Result |
|---|---|
| A1 `useUrlFilters.setValues` | Normalized compare (`String(v ?? "")`); page resets only on a real filter change without explicit `page`; full no-op returns early (no URL write, no memory write) in persist mode and returns the same state in local mode. |
| A2 `CommonSearch` | No emit on mount; emits only when the debounced value is settled (equals the field) and differs from the last emitted/received value; `value` resync updates the ref silently. |
| Scope | Only the 2 allowed files changed. |
| Note | Codex shortened the long explanatory comment above `valuesRef` in `useUrlFilters` to two lines. Harmless; accepted. |

## Acceptance tests — real app in headless Chrome (local frontend → local API)
Apartments list (18 rows = 2 pages). Each step waits 1.5 s, longer than the 450 ms search debounce that triggered the old reset.

| Check | Result |
|---|---|
| Go to page 2 → stays on page 2 | ✅ |
| View Details → browser **Back** → page 2, same rows | ✅ |
| View Details → **sidebar** link → page 2, same rows | ✅ |
| Reload on `?page=2` → page 2 | ✅ |
| Typing in search → page 1, term in URL | ✅ |
| Clearing search → removed from URL | ✅ |
| Paging after search-clear → page 2 sticks | ✅ |
| Detail page (embedded `persist:false` tabs) loads | ✅ |

16/17 checks passed; the 1 "failure" was the extra console-error check catching a **pre-existing** React dev warning (nested `<button>` in `src/components/DashboardLayout/Logout.jsx`, last changed 2026-09-17, shows on every page) — unrelated to Batch 1.

Not separately browser-tested per module (local DB has < 10 rows for the other lists), but every list uses the same `useUrlFilters` + `CommonSearch` pair, so the behaviour is identical.

## Noticed — for the cleanup phase (not this batch)
- Repo-wide lint debt: 29 errors / 15 warnings (e.g. `rules-of-hooks` in `DashboardStat.jsx`, unused vars, `no-undef` in `vite.config.js`).
- Nested-button warning in `Logout.jsx` (tooltip trigger wrapping a dialog trigger button).
- `OwnerPropertiesList` renders a search box that is not wired to anything.
- Vite build warning about an unresolved literal `<path-to-image>` reference.
