# Codex task — Batch J2, FRONTEND (ARDH lease start date on apartments)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. **No new packages.** Client request R3-03 (see `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\STATUS.md`). Backend part (J1) is done.

## API (J1, verified)
- Apartments now have optional **`leaseStartDate`** (date, `"yyyy-MM-ddT00:00:00"` or `null`) in `GET /apartments`, `GET /apartments/{id}`, and accepted on `POST /apartments` and `PUT /apartments/{id}`. Future dates are rejected.
- **`PUT /apartments/{id}` replaces all fields: a request without `leaseStartDate` clears it.** So the edit form must **always** send it.
- Income create/update now return 400 `"Income for flat {X} cannot be dated before its ARDH lease start (dd/MM/yyyy)."` when dated before it (create; update only if date or flat changes). The existing error display shows this already.
- The apartment bulk-upload template (from the backend) has a new optional last column `LeaseStartDate` — nothing to change on the frontend for bulk upload.

## Files (verified)
- Form: `src/components/Apartments/AddApartment/AddApartmentForm.jsx` — `initialValues` (~line 38–53), `onSubmit` payload (~line 70–86); schema `src/zodSchema/apartmentZodSchema.js`.
- Edit entry points (all pass the API apartment object as `defaultValues`): `src/components/Apartments/EditApartment/EditApartment.jsx`, opened from `AppartmentAction` (apartments table `apartmentColumns.jsx` ~63, cards `ApartmentCardsContainer.jsx` ~65, owner page `ownerPropertiesColumns.jsx` ~43 / `OwnerPropertiesCardsContainer.jsx` ~70 — owner page loads flats via `useApartments({ ownerId })`) and from `src/pages/ApartmentDetails/ApartmentDetails.jsx` (~49, `useApartmentDetail`).
- Details: `src/components/ApartmentDetails/ApartmentDetailsInfo.jsx` (`CommonDetailLabel` rows).
- Income form: `src/components/Income/RecordNewIncome/RecordNewIncomeForm.jsx` — `selectedApartment` from `useApartmentDetail` (~line 84), payment date picker (~line 279), `isEdit`.
- Date helpers: `formatDateForInput`, `formatDateOnly`, `getLocalTodayString` in `src/utils/dateInputHelpers.js`; picker `CommonDatePicker` (see `AddTenantsForm.jsx` ~257 for usage).

## Changes
1. **Schema:** `leaseStartDate: z.string().optional()` (empty allowed); default `""`.
2. **Form field** "ARDH Lease Start" (`CommonDatePicker`, optional, `max` = today) placed after the charges fields. Small help text under it: "The day ARDH took over this flat from the owner. Income before this date is blocked. Leave empty if not known."
3. **Edit defaults:** `leaseStartDate: formatDateForInput(defaultValues.leaseStartDate)` (empty string when null).
4. **Payload — always send it**, on add and edit: `leaseStartDate: data.leaseStartDate || null`. Never omit the key (this is what keeps an existing date from being wiped).
5. **Verify every edit entry point** listed above passes an object that contains `leaseStartDate` from the API (no mapping step that drops it). Report each one. If any path builds its own object without it, fix that path so the form receives the real value.
6. **Details page:** add `CommonDetailLabel label="ARDH Lease Start"` showing `formatDateOnly(details.leaseStartDate)` or "-" when empty, in a sensible spot next to the other flat facts.
7. **Income form (add mode only):** when an apartment is selected and it has `leaseStartDate`, set the payment date picker `min` to that date (yyyy-MM-dd) so staff cannot pick an earlier date. Do **not** set `min` in edit mode (old records dated before the lease start must still open and save unchanged). The backend message still covers anything else.
8. Do not add a list column, and do not change any other screen, hook or the bulk upload UI.

## Checks
- `npm run build` passes; `npm run lint` — no new problems (baseline 22). Use `npm.cmd` if PowerShell blocks `npm.ps1`.
- Code check: add without date sends `leaseStartDate: null`; add with date sends `yyyy-MM-dd`; edit of a flat that has a date and is saved without touching the field sends the **same** date; clearing the field sends `null`.
- **No browser testing** (the developer checks the screen).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main` (a push to frontend `main` redeploys production). Never connect to production.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-J2-frontend-codex.md` (not committed): Status · Files changed · Form field & payload · Edit entry points (each, with result) · Details page · Income form min date · Build/lint results.
Then reply in chat with just the Status line and the report path.
