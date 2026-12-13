# Codex task — Batch K3, FRONTEND (Editable charge ranges + Charge History bulk upload)

Repo: `C:\Users\ROY\Desktop\works\ardh-frontend`, branch **`roy`**. Frontend only. **No new packages.** Client request R3-04, part 3 of 3. Backend K1 + K2 are done — API reference: `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\apartment-charge-history.md`.

## API (K1, verified)
- `GET /apartments/{id}/charge-history` → `[{ id, chargeType: "Rent"|"Maintenance"|"Water", amount, effectiveFrom, effectiveTo|null, isCurrent }]` (`isCurrent` = covers today).
- `POST /apartments/{id}/charge-history` body `{ chargeType, amount, effectiveFrom: "yyyy-MM-dd", effectiveTo: "yyyy-MM-dd"|null }`. An open-ended add (no To) **automatically closes** the previous open range of that type the day before.
- `PUT /apartments/{id}/charge-history/{rangeId}` same body.
- `DELETE /apartments/{id}/charge-history/{rangeId}` with header `X-Admin-Password`.
- Errors are 400 with a readable `message` (overlaps name the conflicting range) — show them with the existing `ShowApiErrors`.
- Changing the range that covers today also updates the flat's Expected Rent / Maintenance / Water → refresh the apartment detail and list queries after any change.
- Bulk upload: new module **`ChargeHistory`** (template `GET /bulk-upload/template?module=chargehistory`), columns `BuildingName, FlatNumber, ChargeType, Amount, EffectiveFrom, EffectiveTo` (EffectiveTo optional). No attachments zip. Permission = apartments.

## Files (verified)
- Tab: `src/components/ApartmentDetails/ApartmentDetailsTab.jsx` (~63, "chargeHistory" tab) → `src/components/ApartmentDetails/ApartmentChargeHistory.jsx` (read-only `DataTable`) and `src/components/DataTableColumns/apartmentChargeHistoryColumns.jsx` (has its own `formatDate` using `new Date(...)`).
- Hooks: `src/hooks/apartment.hook.js` (`useApartmentChargeHistory` ~38, query key `QUERY_KEYS.apartments.chargeHistory(id)`; `useUpdateApartment` / `useDeleteApartment` show the mutation + toast + invalidate pattern; delete sends `X-Admin-Password`).
- Delete dialog: `src/components/shared/CommonDeleteDialog/CommonDeleteDialog.jsx` (admin password prompt).
- Dialog/form building blocks: `CommonDialog`, `FormSelect`, `CommonInput`, `CommonDatePicker`, zod in `src/zodSchema/`.
- Bulk upload: `src/components/shared/BulkUpload/BulkUploadDialog.jsx`, `src/hooks/bulkUpload.hook.js` (`capitalizeModule` ~11, `ATTACHMENTS_ZIP_MODULES` ~13, `MODULE_QUERY_KEYS` ~35, template download ~151). Pages use `<BulkUploadDialog module="apartments" title="Bulk Upload Apartments" />` (`src/pages/dashboard/ApartmentsPage.jsx` ~15).
- Dates: `formatDateOnly`, `formatDateForInput` in `src/utils/dateInputHelpers.js`.

## Changes
1. **Charge History tab becomes editable:**
   - Filter chips or a small select: All / Rent / Maintenance / Water (default All). Rows sorted by type, then From.
   - Columns: Charge Type · Amount · From · To ("Current" / open when null) · Status badge ("Current" when `isCurrent`) · Actions (Edit, Delete).
   - "Add Range" button above the table.
   - Use `formatDateOnly` for dates (replace the `new Date(...)` formatting in the columns file).
   - Short help line above the table: "Ranges of the same type cannot overlap. Gaps use the flat's current amount. Adding a range without an end date closes the current one the day before."
2. **Add / Edit dialog** (one form component): Charge Type (select), Monthly Amount (number, ≥ 0), From (required), To (optional, `min` = From). Edit pre-fills the row. Submit → POST / PUT; on success toast, close, invalidate the charge-history query **and** the apartment detail + apartments list queries. On error keep the dialog open and show `ShowApiErrors`.
3. **Delete** via `CommonDeleteDialog` (admin password, `X-Admin-Password`), same invalidations.
4. **Who sees the buttons:** users who can edit apartments — follow how the apartment details page already decides whether to show the Edit flat / Delete buttons, and use the same rule. Read-only users see the table only.
5. **Bulk upload:** add `<BulkUploadDialog module="chargehistory" title="Bulk Upload Charge History" />` on the Apartments page next to the existing Apartments bulk upload (same permission). In `bulkUpload.hook.js` make sure the job request sends the module as **`ChargeHistory`** (exact enum name — `capitalizeModule("chargehistory")` gives "Chargehistory"; add an explicit mapping rather than relying on case-insensitive parsing), the template call uses `chargehistory`, it is **not** in `ATTACHMENTS_ZIP_MODULES`, and `MODULE_QUERY_KEYS` invalidates the apartments queries (list, detail, charge history). Check any place that lists/labels bulk-upload modules (e.g. upload history, module label maps) and add "Charge History".
6. Do not change the occupancy report page, tenant screens, income/expense screens or other modules.

## Checks
- `npm run build` passes; `npm run lint` — no new problems (baseline 22). Use `npm.cmd` if PowerShell blocks `npm.ps1`.
- Code check: add with/without To date sends `null` correctly; edit sends the row id; delete sends the header; module name `ChargeHistory` in the job request; template module `chargehistory`.
- **No browser testing** (the developer checks the screen).

## Hard rules
- Confirm branch `roy` and a clean tree before starting. **Do not commit and do not push — leave all changes uncommitted.** Do not touch `main` (a push to frontend `main` redeploys production). Never connect to production.

## Report
Write `C:\Users\ROY\Desktop\works\ARDH-Backend\docs\tracking\reports\BATCH-K3-frontend-codex.md` (not committed): Status · Files changed · Tab (columns, filter, actions, permission rule used) · Add/Edit/Delete (payloads, invalidations) · Bulk upload wiring · Build/lint results.
Then reply in chat with just the Status line and the report path.
