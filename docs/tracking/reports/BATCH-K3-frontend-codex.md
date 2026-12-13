Status: Complete ? implemented on roy; changes uncommitted and ready for review.

## Scope and safety

Read frontend AGENTS.md, CLAUDE.md, docs/TRACKING.md, the K3 prompt and the backend charge-history API reference before implementation. Confirmed branch roy and a clean working tree before changes; confirmed roy again after checks. No commits, pushes, staging, deployments, production connections, browser tests, screenshots or new packages. Occupancy, tenant, income and expense screens were not changed.

## Files changed

Modified:
- src/components/ApartmentDetails/ApartmentChargeHistory.jsx
- src/components/DataTableColumns/apartmentChargeHistoryColumns.jsx
- src/components/shared/BulkUpload/BulkUploadDialog.jsx
- src/components/shared/BulkUpload/BulkUploadTemplateDownload.jsx
- src/components/shared/CommonDeleteDialog/CommonDeleteDialog.jsx
- src/hooks/apartment.hook.js
- src/hooks/bulkUpload.hook.js
- src/pages/ApartmentDetails/ApartmentDetails.jsx
- src/pages/dashboard/ApartmentsPage.jsx

Added:
- src/components/ApartmentDetails/ApartmentChargeRangeForm.jsx
- src/hooks/useCanEditApartments.js
- src/utils/bulkUploadHelpers.js
- src/utils/chargeHistoryHelpers.js
- src/zodSchema/chargeHistoryZodSchema.js

This report is written separately in the backend tracking reports directory and left uncommitted.

## Charge History tab

All / Rent / Maintenance / Water select defaults to All. Rows sort by charge type and then From ascending, without mutating the query data. Columns are Charge Type, Amount, From, To, Status and (for editors) Actions. Dates use formatDateOnly; missing/null To displays Open. Status uses the API isCurrent flag: Current or Not current, avoiding incorrectly marking future ranges as past. Includes the exact requested help line, Add Range, Edit and Delete controls.

Permission finding: the existing apartment detail Edit/Delete controls were unconditional; no existing button permission helper was present. Added one shared useCanEditApartments hook and applied it to the detail Edit/Delete controls, charge range controls, and both Apartments bulk upload buttons. It reads the same profile store populated by PrivateRoute, checks effective comma-separated module permissions, and follows the locally inspected backend PermissionAuthorizationFilter: Viewer cannot mutate; other users need apartments or admin permission, or the admin role. Missing profiles fail closed. Read-only users retain the charge table and filter without mutation controls or dialogs. This small adjustment makes the existing flat actions and new range actions use the same rule.

## Add / Edit / Delete

One shared form uses CommonDialog, FormSelect, CommonInput, CommonDatePicker, react-hook-form and a dedicated zod schema. Edit pre-fills type, amount and date-only dates. Amount is required, finite and >= 0; From is required and calendar-valid; To is optional, calendar-valid and >= From, with the date picker's min bound set to From.

POST /apartments/{apartmentId}/charge-history sends only chargeType, numeric amount, effectiveFrom (yyyy-MM-dd) and effectiveTo (yyyy-MM-dd or explicit null). Empty To and an omitted To in a GET row become explicit null on submission. PUT uses /apartments/{apartmentId}/charge-history/{range.id}, including the selected row ID and the same body. Successful writes toast, invalidate queries and close; failed writes keep the form open and render ShowApiErrors, including backend overlap messages.

DELETE uses CommonDeleteDialog's admin password and /apartments/{apartmentId}/charge-history/{range.id}, with X-Admin-Password in the headers only. Optional shared dialog props support permanent-range wording, pending state, inline ShowApiErrors and waiting for success before closing; existing callers retain their default behavior. Failed deletion stays open for retry and does not claim the permanently deleted range can be restored.

Every successful range mutation invalidates QUERY_KEYS.apartments.all() = ['apartments']. TanStack prefix matching includes all apartment lists, all detail queries and all charge-history queries, including active query refetches. The save/delete mutation awaits invalidation before the success callback closes the dialog.

## Bulk upload wiring

Added Bulk Upload Charge History beside the existing apartment bulk upload, with a distinguishable trigger and title. Both use the same apartment edit permission rule. Explicit mapping chargehistory -> ChargeHistory supplies the exact start-job enum. The lowercase module prop passes unchanged to template and status calls, so template parameters are module=chargehistory. Charge history is absent from ATTACHMENTS_ZIP_MODULES: no ZIP picker, ZIP limits request, or ZIP URL in its job payload.

MODULE_QUERY_KEYS.chargehistory uses the apartment prefix, invalidating list/detail/charge history when processing finishes (including partial or failed jobs under the existing completion handling). Existing dashboard/report invalidation is retained. Shared module display formatting labels chargehistory / ChargeHistory as Charge History in the dialog and template download text. Inspected upload history/result components and searched bulk module references: there is no separate module enumeration or module label map there to extend; history is already scoped by the supplied module.

## Verification

- npm.cmd run build: PASS, final run after all changes (Vite built successfully).
- npm.cmd run lint: baseline and final both 22 problems (7 errors, 15 warnings), exit 1 for the existing baseline; no new problems.
- git diff --check: PASS.
- Local Node assertions: PASS for explicit-null open-ended payload, dated payload with decimal amount, zero amount, rejection of blank/negative/nonfinite amounts, missing/invalid From, To before From, acceptance of equal From/To, sorting/filtering without input mutation, and Charge History label formatting.
- Code checks: PUT uses the selected row ID; DELETE sends the password header without query parameters; start-job module is ChargeHistory; template module remains chargehistory; the apartments prefix covers every required cache key.
- API requests and visual checks were not run. Developer/client screen review remains required as instructed.
