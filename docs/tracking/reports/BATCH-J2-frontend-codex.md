Status: COMPLETE — implemented on roy; build passed; lint unchanged at 22 problems; changes uncommitted.

## Files changed

- `src/zodSchema/apartmentZodSchema.js`
- `src/components/Apartments/AddApartment/AddApartmentForm.jsx`
- `src/components/ApartmentDetails/ApartmentDetailsInfo.jsx`
- `src/components/Income/RecordNewIncome/RecordNewIncomeForm.jsx`
- This report in the backend repository.

## Form field & payload

- Added `leaseStartDate: z.string().optional()` and default `""`.
- Added optional `CommonDatePicker` labelled "ARDH Lease Start" immediately after the charges fields, with `max={getLocalTodayString()}`.
- Help text: "The day ARDH took over this flat from the owner. Income before this date is blocked. Leave empty if not known."
- Edit defaults use `formatDateForInput(defaultValues.leaseStartDate)`, preserving the calendar date without timezone conversion and returning an empty string for null.
- The shared add/edit payload always includes `leaseStartDate: data.leaseStartDate || null`. The existing create/update hooks forward this payload unchanged (update removes only the routing `id`).

Code review of required cases (no API requests):

| Case | Form value | Submitted leaseStartDate |
| --- | --- | --- |
| Add without date | `""` | `null` |
| Add with date | `"2026-12-01"` | `"2026-12-01"` |
| Edit without touching an existing `"2026-12-01T00:00:00"` date | `"2026-12-01"` | `"2026-12-01"` (same calendar date) |
| Clear an existing date | `""` | `null` |
| Edit a flat whose date is null | `""` | `null` |

## Edit entry points

All paths preserve `leaseStartDate` from the API; no entry-point fixes were needed.

| Entry point | Result |
| --- | --- |
| Apartments table: `apartmentColumns.jsx` | PASS — `ApartmentsList` uses `apiData.items` directly; `ApartmentsTable` passes records to `DataTable`; the action receives `row.original`. |
| Apartments cards: `ApartmentCardsContainer.jsx` | PASS — receives the same records and passes each complete `row` to `ApartmentAction`. |
| Owner properties table: `ownerPropertiesColumns.jsx` | PASS — `OwnerDetailsPage` loads `useApartments({ ownerId: ownerid, pageSize: 100 })` and uses `propertiesData.items` directly. `OwnerPropertiesList` filters objects without projecting fields; `OwnerPropertiesTable` slices the array without changing objects; the action receives `row.original`. |
| Owner properties cards: `OwnerPropertiesCardsContainer.jsx` | PASS — receives the same owner API records through `OwnerPropertiesList`, slices the array for pagination, and passes the complete `row` to `ApartmentAction`. |
| Apartment details: `ApartmentDetails.jsx` | PASS — passes the complete `apartmentDetails` returned by `useApartmentDetail(apartmentid)` directly to `EditApartment`. |

Shared chain: `ApartmentAction` (file `AppartmentAction.jsx`) passes `apartment` directly to `EditApartment`, which passes it directly as `AddApartmentForm.defaultValues`. Both apartment query hooks return `response.data` without field mapping.

## Details page

Added `CommonDetailLabel label="ARDH Lease Start"` beside the other flat facts, following Nestaway ID. It uses the existing `formatDateOnly(details.leaseStartDate)`, which returns `"-"` for missing/null/empty dates.

## Income form min date

The payment date picker receives `formatDateForInput(selectedApartment.leaseStartDate)` as `min` only when adding income and the selected apartment has a lease start date. It receives `undefined` in edit mode and when no lease start date is available. Existing income records retain their original date and can be submitted unchanged; no date reset or clamping was introduced. The existing shared picker applies min/max bounds to calendar selection and complete typed date entries. Existing backend error display remains intact.

## Build/lint results

- `npm.cmd run build`: PASS, exit 0; Vite completed successfully. A plugin timing advisory was emitted.
- `npm.cmd run lint` before changes: exit 1, baseline **22 problems (7 errors, 15 warnings)**.
- `npm.cmd run lint` after changes: exit 1, **22 problems (7 errors, 15 warnings)**; no new problems. Existing React Hooks findings were left as instructed.
- `git diff --check`: PASS.
- Frontend branch confirmed `roy` and working tree confirmed clean before edits. Backend branch also confirmed `roy` before writing this report.
- No new packages, list columns, hook changes, bulk upload changes, or unrelated screen changes.
- No production connection, browser/visual/screenshot testing, deployment, staging, commit, or push. Screen verification remains with the developer/client.
