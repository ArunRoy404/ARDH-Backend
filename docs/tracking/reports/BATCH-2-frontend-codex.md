## Status

Done

## Commits

`b54fe80 Add occupancy report flat filter and received income`

## Files changed

- `src/components/OccupancyReports/OccupancyReportFilter/OccupancyReportFilter.jsx` adds the building-scoped Flat selector and a four-column filter grid on large screens.
- `src/hooks/useResetFieldOnChange.js` adds an optional reset value with the existing empty-string default for other callers.
- `src/pages/dashboard/OccupancyReportsPage.jsx` persists the flat selection, applies it to all three report requests, and adds the received-income stats.
- `src/components/DataTableColumns/occupancyReportColumns.jsx` appends the two received-income columns after Total Potential Rent.
- `src/components/OccupancyReports/OccupancyReportsList/OccupancyReportCardsContainer.jsx` shows both received-income values in the mobile cards.

## Spec mapping

- **B1** uses `FormEntitySelect` with `useApartments`, the selected `buildingId`, and flat numbers as labels. The static All Flats option appears first, and Flat is disabled while All Buildings is selected. The selected apartment detail supplies its flat number when it falls outside the current options page. I extended `useResetFieldOnChange` to accept `"all"` as the reset value. Its initial value check preserves a flat restored on mount and resets it on later building changes.
- **B2** adds `apartment: "all"` to the filter defaults, restores it into the form, and includes it in the form-to-URL sync. The page records the initial URL filters in the existing per-route memory so sidebar navigation can restore them after a refresh. A building change writes the new building and flat reset together. The list, summary and XLSX export share the selected building, flat and date range. The page formats both received-income fields and both summary totals with the existing INR formatter. Received Rent uses emerald, and the eight stats use four columns on large screens.
- **B3** appends Received Rent and Other Received to the desktop table after Total Potential Rent and shows both in the mobile cards using the existing money-row styles.
- No deviations from B1–B3.

## Lint / build

- `npm run lint` reported 29 errors and 15 warnings before the changes and 29 errors and 15 warnings after them. Targeted lint reported zero errors and two existing warnings in the changed files, both in `OccupancyReportsPage.jsx`.
- `npm run build` passed. Vite warned about the existing unresolved `<path-to-image>` reference.
- Browser checks against mocked API responses passed for the disabled default, building-scoped search and pagination, selecting and resetting a flat, refresh and sidebar restoration, the desktop table, mobile cards, stats, and the XLSX download request. Verified the building, flat, and date range on list, summary, and export requests. Real backend data and workbook contents are part of the reviewer’s local acceptance checks.

## Not changed but noticed

- The loading skeleton is configured for eight table columns. The populated report now has ten.

## Open questions

None.
