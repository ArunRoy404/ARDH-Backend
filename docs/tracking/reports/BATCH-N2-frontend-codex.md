# Batch N2 frontend report

Status: Complete — build passed; lint matches the existing 22-problem baseline; ready for developer screen checks. Changes left uncommitted.

Date: 2026-12-14

## Files changed

- `ardh-frontend/src/components/DataTableColumns/varianceReportColumns.jsx`
- `ardh-frontend/src/components/OccupancyReports/VarianceReportList.jsx`
- `ardh-frontend/src/pages/dashboard/OccupancyReportsPage.jsx`
- `ARDH-Backend/docs/tracking/reports/BATCH-N2-frontend-codex.md` (this report)

## What changed

- Removed Month from the desktop table and shared mobile sorting choices. Remaining order: Building, Flat, Occupied Days, Expected Rent, Received in bank, Variance; existing cells retained.
- Mobile cards now use `row.apartmentId` as their key and show Building / Flat without a month.
- Renamed the tab and heading to Variance. Help text explains one line per flat for the selected dates, matching Occupancy figures, while retaining the occupied-days rent calculation and variance/color meaning.
- Summary tiles remain Flats, Expected Rent, Received in bank, Variance. Occupancy content, filters, hook routes, query keys and shared sorting code are unchanged.
- Code review confirmed `getSorting` rejects a removed column and `getSortParams` then emits no sort parameters, so an old month sort falls back to the backend default without additional handling.

## Checks run and results

- Confirmed frontend branch `roy` and clean working tree before edits; backend branch `roy` and clean working tree before adding this report.
- `npm.cmd run build`: PASS (exit 0). Vite emitted a plugin timing advisory.
- `npm.cmd run lint`: exit 1, with 22 existing React Hooks problems (7 errors, 15 warnings), matching the specified baseline. No new diagnostics; the page's two diagnostics concern unchanged hook code.
- Used `npm.cmd` because PowerShell execution policy blocks the `npm.ps1` launcher; no policy settings changed.
- `git diff --check`: PASS; Git emitted only an LF/CRLF normalization notice.
- `rg -n 'monthLabel|monthCount|Variance \(monthly\)' src`: no matches.
- Reviewed repository variance references and searched report components, page and hooks for month/monthly usage: no remaining monthly variance dependencies. Unrelated date and monthly-rent code remains untouched.
- No browser, visual or screenshot testing performed. No production connection, deployment, commit, push or staging performed.

## Screens to check

- Variance desktop table over a range spanning multiple months: one row per flat, no Month column, correct count and figures matching Occupancy for identical filters.
- Sort each column (Building, Flat, Occupied Days, Expected Rent, Received in bank, Variance) in both directions and clear sorting. Open an old URL with `sortBy=monthLabel` and verify default ordering without an API error.
- Mobile cards and sort control: building/flat title, no month, one card per flat, correct occupied days, currency and variance colors.
- Summary tiles: Flats, Expected Rent, Received in bank, Variance; verify totals for the selected range.
- Export XLSX: Building, Flat, Occupied days, Expected, Received, Variance and TOTAL row; compare figures with the table for the same filters.
- Switch between Occupancy and Variance: verify shared filters persist, page/sorting reset as before, and Occupancy still displays correctly.
