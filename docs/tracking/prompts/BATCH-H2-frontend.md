# Codex task — Batch H2, FRONTEND (Occupancy report: Variance replaces Other Received, column order)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. **No new packages.** Client request R3-01 (see `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\STATUS.md`). The backend part (H1) is done.

## What the API returns now (H1, verified)
- `GET /api/occupancy-reports` rows: `otherReceived` is **gone**; new **`variance`** (number) = `expectedOccupiedRent − receivedRent`. Positive = shortfall, negative = more received than expected. `receivedRent` is unchanged (same name, same value).
- `GET /api/occupancy-reports/summary`: `totalOtherReceived` is **gone**; new **`totalVariance`**. `totalReceivedRent` unchanged.
- Export: backend already writes the new columns; nothing to change on the frontend for the download.

## Files (verified)
- `src/components/DataTableColumns/occupancyReportColumns.jsx` — 10 column definitions.
- `src/pages/dashboard/OccupancyReportsPage.jsx` — `normalizedRecords` mapping (~line 121) and the 8 summary `stats` tiles (~line 139). Has its own `formatCurrency` (~line 16) that already prints negatives as `- ₹…`.
- `src/components/OccupancyReports/OccupancyReportsList/OccupancyReportCardsContainer.jsx` — mobile cards with hard-coded labels (~lines 48–64).
- The loading skeleton uses the column count (still 10) — no change needed.

## Changes
1. **Table columns** — new order (10 columns):
   Building · Flat · Occupied · Vacant · Occupancy % · **Total Potential Rent** · Vacancy Rent Value · **Expected Occupied Rent** · **Received in bank** · **Variance**
   - Keep each existing column's cell styling as today (only order/labels change). `receivedRent` header text becomes "Received in bank".
   - Remove the `otherReceived` column. Add `variance` (header "Variance") styled `font-semibold`, colour by the raw value: **> 0 → `text-red-600`** (shortfall), **< 0 → `text-emerald-600`**, **0 → `text-dark-gray`**.
2. **Row mapping** (`normalizedRecords`): remove `otherReceived`; add `variance: formatCurrency(rec.variance)` and a raw number (e.g. `varianceValue: rec.variance ?? 0`) so the column and the card can pick the colour.
3. **Summary tiles** — keep 8 tiles, same order except:
   - "Received Rent" → **"Received in bank"** (same value, same colour).
   - "Other Received" → **"Variance"** = `formatCurrency(summaryData?.totalVariance)`, same colour rule as the column.
4. **Mobile cards:** label "Received Rent" → "Received in bank"; replace the "Other Received" line with "Variance" (same colour rule). Order of detail lines: Occupied, Vacant, Vacancy Rent Value, Expected Occupied Rent, Received in bank, Variance (the big amount at the top stays Total Potential Rent).
5. Search the whole `src/` for any other use of `otherReceived` / `totalOtherReceived` / the "Other Received" label and update it; report what you found.
6. Do not change filters, paging, export button, API hooks or any other screen.

## Checks
- `npm run build` passes; `npm run lint` — no new problems in the touched files (repo baseline is 22).
- No remaining `otherReceived` / `totalOtherReceived` in `src/`.
- **No browser testing** (the developer checks the screen).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main` (a push to frontend `main` redeploys production). Never connect to production.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-H2-frontend-codex.md` (not committed): Status · Files changed · Column order · Tiles · Cards · Search results for old names · Build/lint results.
Then reply in chat with just the Status line and the report path.
