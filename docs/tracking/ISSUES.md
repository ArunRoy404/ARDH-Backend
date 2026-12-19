# ARDH — Issue Analysis & Agreed Solutions

Companion to [STATUS.md](STATUS.md). Each issue was verified against the actual code on branch `roy` (both repos) on 2026-11-26 — findings below cite the files involved. Frontend paths are relative to the `ardh-frontend` repo, backend paths to `ARDH-Backend`.

---

## P-01 — List resets to page 1 after "View Details"

**Client report:** Opening "View Details" on an entry from a later page (e.g. page 4) and coming back lands on page 1, forcing the user to navigate and scroll again.

**Verdict:** Real bug, frontend only. Still present in production.

**Findings**
- Page memory already exists: `src/hooks/useUrlFilters.js` keeps filters + page in the URL and in an in-memory store (`src/store/useFilterMemoryStore.js`). It **is** deployed — the live bundle on ardh.co.in contains the `useUrlFilters` chunk (frontend last deployed 2026-10-06).
- Root cause: `src/components/shared/CommonSearch/CommonSearch.jsx` calls `onSearch(debouncedSearch)` from an effect on **mount**, sending the (empty) search value. List pages pass that to `setFilters({ search: val })`.
- In `useUrlFilters.setValues`, any key other than `page`/`pageSize` counts as a "filter change" and resets `page` to 1 — **without checking whether the value actually changed**. The mount-time echo therefore resets the page and also overwrites the remembered page.
- Affects every list using `CommonSearch` + `useUrlFilters` (tenants, income, expenses, maintenance, equipment, AMC, apartments, owners, vendors, users, …), whether the user returns via browser Back or the sidebar.

**Agreed solution**
- In `useUrlFilters.setValues`: reset `page` only when a filter value has really changed versus the current value.
- In `CommonSearch`: don't emit `onSearch` on mount / when the debounced value equals the incoming `value`.
- Optional: restore the list's scroll position when returning.

---

## P-02 — Bulk delete with a single authorization

**Client report:** Entries can only be deleted one at a time, each requiring the admin password. Need multi-select + one authorization.

**Verdict:** Real — feature does not exist.

**Findings**
- Every module has only `DELETE /api/<module>/{id}`; each call verifies the admin password (query `?password=` or `X-Admin-Password` header) against `settings.AdminPassword` — e.g. `src/CleanArchitecture/Web/Controller/IncomeController.cs` (`Delete`).
- A single delete = soft delete (`IsDeleted = true`) + `DeletedHistory` row + activity + notification (e.g. `IncomeRecordService.Delete`).
- Frontend tables have no row-selection support.
- Side note: passing the password in the query string means it can appear in server/proxy logs.

**Agreed solution**
- **Modules in scope:** Income, Expenses, Maintenance, Equipment, AMC Contracts (standalone records).
- **Out of scope (deliberately):** Buildings, Apartments, Tenants, Owners, Vendors, Users — they have dependent records; keep one-at-a-time deletion.
- Backend: one bulk-delete endpoint per in-scope module, body `{ ids: [...], password }`; password verified once; reuse the existing per-record delete logic so history/activity/notifications stay consistent.
- Max **100** ids per request.
- **Partial success:** delete what can be deleted and return a result like `{ deleted: 18, failed: [{ id, reason }] }` (not all-or-nothing).
- Password goes in the request **body**, not the URL.
- Frontend: checkbox column + select-all on the in-scope tables, a "Delete selected (N)" action bar, one password dialog, a result toast.

---

## P-03 — Attachments from Excel bulk upload don't open

**Client report:** Files linked via the Excel bulk upload appear attached but throw an error when opened; manually uploaded attachments work.

**Verdict:** Real. Matches the diagnosis already given to the client: the sheets contained **local file paths**, which browsers cannot open.

**Findings**
- `src/CleanArchitecture/Application/Services/BulkUploadService.cs` copies attachment cells verbatim (`AttachmentUrl`, `IdProofAttachmentUrl`, `ReceiptAttachmentUrl`) with no validation — a `C:\...` path is saved as-is.
- Manual entry works because files go through `POST /api/upload/document` (stored on the server, real URL returned).
- Affected bulk modules: tenants (`IdProofAttachmentUrl`), income, expenses, equipment (`AttachmentUrl`), maintenance (`ReceiptAttachmentUrl`).
- Upload limits today: Nginx `client_max_body_size 25m`; Kestrel default ≈ 30 MB.
- Local DB is not a copy of prod, so the number of broken prod records is not yet known.

**Client-approved direction (our message to the client):** add a second upload option — a **zip file** with all documents for the sheet. The Excel cell contains the document **file name**, which the server detects and links properly.

**Agreed solution**
- Optional zip alongside the Excel file in the bulk upload flow.
- Server extracts the zip, matches each attachment cell to a file **by file name only** (case-insensitive, ignoring folders inside the zip), stores it via the existing file storage, and saves the real URL.
- A cell that is a local path (`C:\…`, `file://…`) or names a file not in the zip → **row error** with a clear message (no more silently broken links).
- Duplicate file names inside one zip → upload rejected with a clear error.
- **Limits:** zip ≤ **100 MB**, each file ≤ **10 MB**, ≤ **1,000** files — these are now the **defaults**; see "Configurable limits" below.
- **Configurable limits (decided 2026-11-27):** an `admin` (the app's highest role — there is no separate "super admin"; Settings are already admin-only) can change **all three** limits in **Settings**:
  - Max zip size: **10–500 MB**, default **100 MB** (500 MB = fixed server ceiling set in Nginx/Kestrel config; Settings can only choose within it).
  - Max size per file inside the zip: **1–100 MB**, default **10 MB**, never more than the zip limit.
  - Max number of files in the zip: **1–5,000**, default **1,000**.
  - Each field has an **info icon** showing a recommendation — on **hover** on desktop, on **tap** on mobile.
  - Stored in the `settings` table → needs a **schema-only EF migration** (3 new columns with defaults; no existing data changed) — **approved 2026-11-27**.
- **Allowed types:** PDF, JPG/JPEG, PNG, WEBP (+ DOC/DOCX, XLS/XLSX if the client uses them).
- Security: guard against path traversal ("zip slip"), enforce size limits while extracting.
- Infra: raise Nginx `client_max_body_size` to ~110 MB **for the bulk-upload route only**, and the Kestrel request limit for that endpoint only.
- Existing broken records: none found in prod (see results below) — nothing to do. (We would never alter prod data anyway.)

**Prod result — round 1 (2026-11-26):** **0** non-deleted attachments with local paths (values not starting with `http` or `/`) in any table. So the broken links are either web-style URLs that don't resolve, were in rows since deleted, or never got saved (failed rows). 

**Prod result — round 2 (2026-11-26):**
- Attachments exist **only on income records**: 70 point to `https://api.ardh.co.in/document/<guid>.pdf`, 1 to a Google Drive link. Expenses, maintenance, equipment and tenants have **no** attachments at all.
- Spot check of 3 of those URLs: all return **HTTP 200, application/pdf** — they open fine.
- No local-path values exist even among deleted rows.
- ⇒ **No broken attachments exist in prod today**, so no repair/re-attach list is needed. The local-path sheets the client described were evidently not saved with those links (or were redone with uploaded URLs).
- The zip feature remains the agreed solution for **future** bulk uploads, plus rejecting local paths with a clear row error so this can't silently happen again.

---

## P-04 — Occupancy report: flat filter + received income

**Client request:** (1) filter by flat number; (2) show received income per flat for the selected date range, alongside expected and vacancy rent.

**Verdict:** Both genuinely missing.

**Findings**
- `src/CleanArchitecture/Web/Controller/OccupancyReportsController.cs` — list, summary and export accept only `fromDate`, `toDate`, `buildingId`.
- `OccupancyReportItemViewModel` has occupancy days, expected occupied rent, vacancy rent value, total potential rent — no received figure.
- Data for "received" exists: `IncomeRecord` has `ApartmentId`, `PaymentDate`, `Status` (Paid/Pending/Overdue/Partial), `IncomeType` (Rent/Maintenance/SecurityDeposit/WaterCharge/Others), `IsDeleted`.

**Agreed solution**
- **Flat filter:** apartment filter (dependent on the selected building) applied to list, summary and Excel export.
- **Two new figures per flat** (also in summary totals and export):
  - **Received Rent** — income type `Rent` only (directly comparable to Expected Rent).
  - **Other Received** — `Maintenance`, `WaterCharge`, `Others`.
  - **Security deposits excluded** (refundable, not income).
- Counted when: `PaymentDate` within the range, status **Paid or Partial**, not deleted.

---

## P-05 — Flat not offered for a new tenant after move-out (flat 502, prod)

**Report (from client video):** A tenant was moved out of flat 502; adding a new tenant for that building, flat 502 did not appear.

**Verdict (FINAL, 2026-11-26, after 3 rounds of prod diagnostics):** **Not a system fault for flat 502.** The records were changed by hand after a successful move-out + new tenant add, leaving 502 legitimately "occupied" — so the system correctly did not offer it. Separately, the code has a real (preventive) bug that *can* leave flats stuck as occupied (reproduced locally; **0 such flats in prod**). See "Final conclusion" at the end of this section.

**Findings**
- The add-tenant apartment select only lists flats with status `vacant` (`src/components/Tenants/AddTenants/AddTenantsForm.jsx`, same code in prod bundle). The frontend invalidates apartment queries after move-out, so it is not stale cache.
- Backend: "vacant" means `apartments.current_tenant_id IS NULL` (`ApartmentService`).
- `TenantService.Create`: any tenant created as `Active` **always** takes over `apartment.CurrentTenantId` — even a back-dated past lease, which the overlap check deliberately allows. Bulk-uploaded tenants go through the same path (status defaults to `Active`).
- `TenantMoveOutService.CreateMoveOut` (and status changes / deletes in `TenantService`) only clear `CurrentTenantId` **if it equals the tenant being moved out**.
- Result: if a past tenant was recorded after the current one, moving out the real current tenant leaves the flat pointing at the past tenant → never "vacant" → missing from the dropdown.

**Local reproduction (2026-11-26):** flat 101 — added current tenant A, then back-dated past tenant B (2024) → flat's current tenant became B; moved A out → flat's current tenant stayed "B (Active)", flat 101 absent from the vacant list. Test data removed afterwards; flat 101 verified vacant again.

**Agreed solution**
- Only give a tenant the flat's current-tenant slot if their lease covers **today**.
- After move-out / status change / delete / apartment change, **recalculate** the flat's current tenant from its actual leases instead of the equality check.
- ~~One-time prod data repair~~ — **dropped**: we never touch prod data, and prod has 0 stuck flats anyway.

**Prod diagnostic (read-only)** — to confirm 502:
```sql
SELECT a.flat_number, ct.full_name AS current_tenant, ct.status, ct.lease_start_date, ct.lease_end_date
FROM apartments a LEFT JOIN tenants ct ON ct.id = a.current_tenant_id
WHERE a.flat_number = '502';
```
**Prod result — round 1 (2026-11-26, `sql/prod-diagnostics.sql`):**
- Flat 502 (building ARDH, the only non-deleted 502): one tenant on record, **Deepak Kumar, Active, lease 2026-07-25 → open**, correctly set as the flat's current tenant. No other tenant (deleted or not) on that apartment row.
- **No** flat in prod has a wrong current-tenant pointer; **no** flat is marked vacant while an active lease covers today.
- ⇒ The bug reproduced locally is real in the code, but is **not** what happened to 502 in prod. The cause of the video's behaviour is still unknown.

**Prod result — round 2 (2026-11-26, `sql/prod-diagnostics-2.sql`):** activity timeline of flat 502 (times UTC):

| When (UTC) | Event |
|---|---|
| 2026-08-31 19:23 | Flat 502 created; tenant **Shaik Aadil Thulla Basha** moved in |
| 2026-09-08 / 09-09 | Flat 502 (with many other flats) deleted and restored, twice |
| 2026-09-21 14:09 | Tenant **Deepak Kumar** moved in |
| 2026-11-24 03:51 | 23 rent income records for 502 created (bulk upload) |
| 2026-11-24 20:26:24 | **Deepak Kumar moved out** |
| 2026-11-24 20:27:35 | **Jay prakash moved into 502** — i.e. adding a tenant to 502 **worked**, ~70 s after the move-out |

Current state contradicts that history:
- The only tenant row linked to 502 is named **"Deepak Kumar"**, Active, lease from 2026-07-25 — but its `created_at` is **2026-11-24 20:27:34**, the exact moment "Jay prakash" was created. The original Deepak row (moved out) and Shaik's row are no longer linked to 502.
- **No move-out record exists** anywhere in the last 60 days, although the MoveOut activity was logged.
- No Tenant / move-out rows in deleted history.
- Code fact: **permanent delete** (`DeletedHistoryService.DeletePermanently`) hard-deletes the tenant **and its move-out records** and also **removes the deleted-history row**, leaving no trace except activities.
- Working theory: after the move-out and new add, the records were changed by hand — the new tenant row edited to "Deepak Kumar" with a July lease, and the original Deepak tenant deleted then permanently deleted (taking the move-out record with it). If so, 502 is now legitimately "occupied" by that row, which is why it no longer appears as vacant.
- Round 3 (`sql/prod-diagnostics-3.sql`) follows the three tenant names through tenants, activities and notifications to confirm. _Result: pending._

**Video context (from developer, 2026-11-26):** recorded **2026-11-25 morning**, building **ARDH**, on the **live site** (ardh.co.in). In IST (UTC+5:30) the move-out was **01:56 IST** and the successful add of Jay prakash **01:57 IST** on 2026-11-25 — same day as the video.

**Second theory — stale list in the browser (not yet proven):**
- The live frontend *does* invalidate apartment queries after a move-out (confirmed in the deployed `tenant.hook` chunk), so in a single tab the add form refetches.
- But the app's React Query defaults are `staleTime: 5 min` and `refetchOnWindowFocus: false` (`ardh-frontend/src/api/queryClient.js`). Another tab/window, or another user's browser, that loaded the vacant-flat list before the move-out keeps showing the old list (without 502) for up to 5 minutes; a refresh fixes it.
- A 70-second gap between move-out and successful add fits "tried → 502 missing → refreshed → added".
- If confirmed, fix = always refetch the vacant-apartment options when the add-tenant form opens (`staleTime: 0` / `refetchOnMount: 'always'` for that select), and refetch on window focus for key lists.
- **Ruled out** by round 3 + video details (below).

**Prod result — round 3 (2026-11-26, `sql/prod-diagnostics-3.sql`)** — tenant-level timeline (UTC; IST = +5:30):

| When (UTC) | Event | Tenant row |
|---|---|---|
| 2026-08-31 19:23 | Shaik Aadil Thulla Basha moved into 502 | `98A6BC72…` |
| 2026-09-08 17:10 | Shaik Aadil Thulla Basha deleted (row since permanently deleted) | `98A6BC72…` |
| 2026-09-21 14:09 | Deepak Kumar moved into 502 | `F4BB6CB8…` |
| 2026-11-24 20:15, 20:17 | Deepak Kumar details updated (twice) | `F4BB6CB8…` |
| 2026-11-24 20:26 | **Deepak Kumar moved out** of 502 | `F4BB6CB8…` |
| 2026-11-24 20:27 | **Jay prakash added to 502** (flat was offered — add worked) | `804336F1…` |
| 2026-11-24 20:30 | **Original Deepak Kumar deleted**, later **permanently deleted** (row, move-out record and deleted-history row all gone) | `F4BB6CB8…` |
| 2026-11-24 20:35 | **Jay prakash's row edited → renamed "Deepak Kumar", lease start 2026-07-25** | `804336F1…` |

**Video details (developer, 2026-11-26):** no move-out shown in the video — only the new-tenant entry; no refresh; no search; the flat dropdown showed nothing initially (i.e. no vacant flats in ARDH at that moment).

**Final conclusion**
- By the time of the video (2026-11-25 morning), flat 502 had an **Active** tenant ("Deepak Kumar" = the renamed Jay prakash row). An occupied flat is correctly excluded from the add-tenant list. **The system behaved as designed.**
- The hand edits effectively undid the move-out. Correcting 502 is the **client's** job in the app (Edit or Move Out on the current record). **We do not touch prod data** (hard rule — see STATUS.md); our response is the explanation only.
- **Who:** the current 502 tenant row (`804336F1…`) was created **and** last updated by the admin login **`mabdur10493@gmail.com`** (checked 2026-11-26). The deletion/permanent deletion of the original Deepak row is not attributable (no trace kept).
- Contributing weakness: **permanent delete leaves no audit trail** (removes the deleted-history row, logs no activity) — this made the investigation hard.

**Revised scope for P-05**
- Client reply: explain what happened to 502 and ask who should be on that flat now. (Draft in CLIENT_REPLIES.txt.)
- Preventive code fix (still worth doing, small): current-tenant slot only for leases covering today + recalculate on move-out/status change/delete/apartment change.
- ~~One-time prod data repair~~ — **not needed** (0 stuck flats in prod).
- Optional improvement: log an activity on permanent delete (who / what / when) so such changes are traceable.

---

## R-01 — Uploaded documents are not on persistent storage (RELEASE BLOCKER)

**Found:** 2026-11-27 while designing Batch 4. **Verified on prod** (read-only checks).

**Findings**
- The API saves uploads under the container's content root: `/app/image`, `/app/document`, `/app/bulk-upload` (`FileStorageSettings` + `HostingExtensions` static-file setup).
- `docker-compose.yml` mounts a volume **only** for `/app/image` (`api-uploads`). `/app/document` and `/app/bulk-upload` live in the container's writable layer.
- Every backend deploy runs `docker compose build api && docker compose up -d api`, which **recreates the container and deletes everything not on a volume**.
- Prod (2026-11-27): only mount is `/app/image <- ardh-backend_api-uploads`; container created **2026-10-02 10:09 UTC**; files: `image` 49 (4.3 MB, safe), **`document` 74 (596 KB)**, **`bulk-upload` 52 (1.1 MB)** — at risk.
- All 70 document attachments in the DB date from 2026-11-23/24 (after the last container recreate) → **nothing lost so far**. The planned release would have deleted all 74 documents.

**Fix (agreed direction)**
1. **Code:** add named volumes for `/app/document` and `/app/bulk-upload` in `docker-compose.yml` (in the Batch 4 backend spec).
2. **Release procedure:** copy `/app/document`, `/app/bulk-upload` (and `/app/image` as a safety copy) **out of the old container before** recreating it, then **copy them into the new volumes after**, and verify file counts + a sample attachment URL. This is a file backup/restore — no database data is touched. (Steps in PLAN.md → Release procedure.)

---

## R2-03/04 — Bulk upload accepts values that are not in the app's lists (CRITICAL)

**Reported:** client video (2026-12-01). An expense created by bulk upload has Expense Head "Water", which is not in the Add form's list. The client wants every bulk upload to check list values before saving, so reports stay clean. They also say "all the other lists" in bulk upload have the same problem. Video transcribed with Gemini; the developer is checking the transcript against the video.

**Analyzed:** 2026-12-01, against the code on `roy` (backend `BulkUploadService.cs`, frontend option lists). Code only; nothing tested on prod.

**How bulk upload works today (confirmed)**
- Each row is checked on its own. A bad row fails and the other rows still go in. The processed XLSX (download from the upload history) adds `status` and `error` columns to every row (`ProcessAsync`, lines 250-278). The fix keeps this behavior: a list error fails only that row and shows a clear message in the report.
- A missing required **column** fails the whole file (unchanged).

**Root causes**
1. **Fields the screens pick from a fixed list are free text in bulk upload.** The backend has no list. The lists exist only in the frontend, and bulk upload checks only that the cell isn't empty:

   | Module | Field | Screen list (frontend) | Bulk upload today |
   |---|---|---|---|
   | Expenses | ExpenseHead | 30 heads (`AddNewExpensesRecordForm.jsx` `EXPENSE_HEAD_DATA`) | any text |
   | Expenses | SpecificItem | items belonging to the chosen head | any text, not matched to the head |
   | Expenses | Category | auto-set from the head (except "Other") | any valid category, can contradict the head; **blank → "Utility"** silently |
   | Expenses | PaymentMethod | Cash, BankTransfer, UPI, Cheque, Card, Online (form calls these "presets") | any text |
   | Apartments | ApartmentType | 1 BHK, 2 BHK, 3 BHK, 4 BHK, Penthouse, Studio (`apartmentOptions.js`) | any text. **Local DB proof: all 18 apartments are `1BHK`/`2BHK` (no space)** |
   | Maintenance | Category | 14 values (`maintenanceOptions.js`) | any text |
   | Equipment | Type | 14 values (`equipmentOptions.js`) | any text |
   | Equipment | Status | Operational, UnderMaintenance, OutOfService, Decommissioned | any text |

2. **Bulk upload skips the API's validation rules completely.** FluentValidation runs only on HTTP requests (MVC auto-validation). Bulk upload calls `*Service.Create` directly, so none of the `Web/Validations/*CreateRequestValidation` rules run. Examples it lets through:
   - Expenses: amount 0 or negative; **future expense date**; blank Nature / Entity / Status; water-tanker rows without tanker number, driver, time or litres.
   - Income: amount 0 or negative; blank IncomeEntity / IncomeType / PaymentMethod / Status / PaymentDate.
   - Maintenance: blank Priority / Status / ScheduledDate; recurrence without StartDate.
   - Tenants and owners: invalid email; text longer than the limits (fails later as an unreadable database error).
   - Apartments: negative floor, rent or charges; area 0.

3. **Fixed-list (enum) cells accept numbers.** `GetEnum` uses `Enum.TryParse`, which accepts any number (`"7"`, `"99"`) and comma lists (`"Paid,Draft"`). A typo like `99` in Status is saved as an invalid value. This affects every enum column in every module (Status, Nature, Entity, IncomeType, PaymentMethod, Priority, IdType, RecurrenceFrequency and others).

4. **Silent defaults hide mistakes.** If the cell is blank, these get a default with no warning: expense Category → Utility, tenant/owner IdType → Aadhar, owner Status → Active, tenant MoveInDate/LeaseStartDate → today, equipment InstallDate → today.

5. **The download templates' sample rows break the lists:** expenses sample = head "Electricity" / item "Monthly bill" (neither exists). Plus the sample building "Grand Plaza Towers" and similar.

**Notes**
- Video vs code: Gemini read the dropdown as "Electricity / Electricity Bill / Direct Water Bill". The code (on `roy` and on prod `main`) has "Electrical Bill / Sweet Water Bill", so that part of the transcript was a misread of a blurry phone video. **Confirmed by the developer (2026-12-01, local screenshots):** the Add form lists exactly the 30 heads in the code; several contain "Water" (Sweet Water Bill, Supplemental Water Supply, Bore Water to Sump Motor, ...) but none is plain "Water". So the record's "Water" head can only have come from bulk upload.
- Edit form showing "Water" is expected: the edit form adds the record's saved value to the dropdown so it isn't blank.
- Existing bad records in production are **not** changed by us (hard rule). The client corrects them in the app; the reply will say so.

**Direction (to design as Batch F)**
- One backend source of truth for the lists (expense heads with their items and category, apartment types, maintenance categories, equipment types and statuses, expense payment methods), used by bulk upload, by the create/update API, and served to the frontend so the screens and the backend can't drift apart.
- Bulk upload runs the same validators as the API for each row; failures go into that row's error column.
- Enum cells: accept names only (case-insensitive), reject numbers and combinations.
- Remove the silent defaults for required fields, or report them clearly.
- Fix the template sample rows, and optionally add a "Valid values" sheet to each template.

**Decisions (agreed with the developer 2026-12-01)**
- **Lists live in backend code for now** (one file). No new tables and no migration.
- **The backend checks every value** from both the Add/Edit API and bulk upload. Errors are plain, non-technical messages that name the bad value and the valid choices. Bulk upload: the error goes in the row's error column. Forms: the error shows on screen.
- **Existing invalid records in prod stay exactly as they are.** No data changes; read, list, filter and report code is untouched.
- **Edit is strict:** saving the full Edit form validates all list fields, even ones that weren't changed. The admin must pick a valid value or cancel. Quick actions (status change, mark paid, delete) do **not** run the list check.
- **Lenient matching:** case and spaces are ignored when matching (`2BHK` = `2 BHK`), and the value is saved in the list's spelling. A real off-list value ("Water") is still rejected.
- **Future (not now):** dropdown tables plus APIs. Super admin can add, delete (only if unused) or hide items, and can grant that permission to admins. Hidden items are refused on new entries, but records that already have them still save when other fields are edited.
- **Correction (2026-12-01, F1 review):** income already had a duplicate check (same flat + type + amount in the same month). It is kept unchanged. The day + reference rule in the F1 prompt was based on a wrong reading of the code and was not shipped.

---

# Round 3 — client change requests (2026-12-09)

**Client message (2026-12-09):** after a walkthrough of the system with the client's father, the client listed five "major adjustments". **Verdict: all are change requests (new or changed behaviour), not bugs.** Analyzed 2026-12-09 against the code on `roy` (both repos); nothing tested on prod.

Ordered least work → most work. Each item is planned as its own batch (H–M, see [STATUS.md](STATUS.md)). Questions for the client are listed with our recommendation; **nothing is designed until the client answers.** Copy-paste version: [CLIENT_QUESTIONS_ROUND3.txt](CLIENT_QUESTIONS_ROUND3.txt).

**Client's message (verbatim)**
> 1) Rental/maintenance/waterCharges per apartment to be configured in date ranges - and occupancy report should take the expected rent of an apartment during that range only for reporting - now since we have historic records from 2025, we need help with entry of old rents per flat in specific dates (I need provision of this in system for future also)
> 2) I need 2 additional reports - Variance report (for specific dates ranges, what is the expected rent per flat, what is the received rent, what is the difference) - Water tankers report (pull from expenses - all expense water tanker entries for a date ranges)
> 3) All tables shown should have a sorting option per column
> 4) In occupancy report change column names and adjust column indexes as below: Replace 'Expected Occupied rent' col index with 'Total potential Rent'. Received Rent col name change to 'Received in bank'. Replace last column "Other" with variance and display variance between Expected Occupied and total received in bank.
> 5) Add lease start field in each apartment, this date should be considered for calculation of occupancy and other reports for that apartment, and no entry of income against this apartment should he allowed before this date.

---

## R3-01 — Occupancy report column changes (Batch H)

**Client:** point 4.

**Findings**
- Frontend columns: `src/components/DataTableColumns/occupancyReportColumns.jsx` (Building, Flat, Occupied, Vacant, Occupancy %, Expected Occupied Rent, Vacancy Rent Value, Total Potential Rent, Received Rent, Other Received).
- Backend: `OccupancyReportService` computes `ExpectedOccupiedRent`, `VacancyRentValue`, `TotalPotentialRent`, `ReceivedRent` (income type Rent only), `OtherReceived` (Maintenance + Water + Others). The XLSX export has its own header list. No variance value exists.

**To do:** rename "Received Rent" → "Received in bank"; swap the positions of "Total Potential Rent" and "Expected Occupied Rent" (both kept); replace "Other Received" with Variance (Expected Occupied Rent − Received in bank, pending client confirmation); same in the summary and the XLSX export.

**Work:** small (frontend columns + small backend change for variance and export headers).

**Questions**
- Is the variance Expected Occupied Rent − Received in bank, with "Expected Occupied Rent" and "Total Potential Rent" swapping positions (both kept)? → **Recommend: yes.** The client wrote "variance between Expected Occupied and total received in bank", and "replace col index" reads as swapping the positions, not removing a column. _(Corrected 2026-12-13: the first version assumed Expected Occupied was removed and proposed Total Potential − Received, which contradicts the client's wording.)_
- Does "Received in bank" mean bank-type payments only, or all rent received under a new name? → **Recommend: all rent received, renamed only.** Filtering by payment method would hide cash rent and inflate the variance.

---

## R3-02 — Water tankers report (Batch I)

**Client:** point 2 (second report).

**Findings**
- Tanker expenses are expense head "Supplemental Water Supply", item "Water Tanker" (`Application/Common/ReferenceData/ReferenceLists.cs`).
- `ExpenseRecord` already stores `TankerNumber`, `TimeOfDelivery`, `DeliveryDriverName`, `ManagerInAttendance`, `LitersFilled`. There is no preset report or export for them (`ReportsController` has income, expenses, stats and export only).

**To do:** new report (date range) listing tanker expenses with those fields + amount, with XLSX export.

**Work:** small to medium. **Questions:** none.

---

## R3-03 — Lease start date on each apartment (Batch J)

**Client:** point 5.

**Findings**
- `Apartment` has no such field. The only lease dates are on `Tenant` (`LeaseStartDate` / `LeaseEndDate`).
- The occupancy report counts every day before the first lease as vacant and values it at the flat's current `ExpectedRent` (`OccupancyReportService.ComputeVacancyRent`).
- Income Add/Edit (`IncomeRecordService`) and bulk upload have no date-vs-apartment check.

**To do:** add a nullable `LeaseStartDate` to `Apartment` (**schema-only migration, needs approval**); add it to the apartment forms and bulk upload; reports skip days before it; block income before it on Add, Edit and bulk upload.

**Work:** medium.

**Questions**
- What about income already recorded before a flat's lease start? → **Recommend:** leave existing records untouched (hard rule: no prod data changes) and block only new entries and edits. The field is optional; a flat without it behaves as today.

---

## R3-04 — Dated rent / maintenance / water per flat (Batch K)

**Client:** point 1.

**Findings**
- Partly built: `ApartmentChargeHistory` (Rent / Maintenance / Water with `EffectiveFrom` / `EffectiveTo`, migration `AddApartmentChargeHistory`) and a view-only "charge history" table on the apartment details page (`ApartmentChargeHistory.jsx`, `GET api/apartment/{id}/charge-history`).
- Dates are automatic: the first row is dated the apartment's `CreatedAt`, later rows are dated "today" when the apartment's charges are edited (`ApartmentService.ApplyChargeHistoryChangeAsync`). **Past ranges (2025) cannot be entered.**
- **The occupancy report does not read this history at all.** Occupied days use the tenant's rent (`TenantRentHistory` / `Tenant.MonthlyRent`); vacant days use the flat's *current* `ExpectedRent` (or the previous tenant's rent for a gap between two leases).

**To do:** add/edit/delete dated ranges (API + UI) with overlap/gap checks; a bulk upload for the 2025 back-entry (client staff enter the data themselves; we never enter prod data); the occupancy report uses the rate that applied on each day.

**Work:** medium to large; the report calculation change is the delicate part.

**Questions**
- Should "expected rent" in reports be the flat's dated rent for every day, or should occupied days keep the tenant's actual rent? → **Recommend: the flat's dated rent for every day** (matches "expected rent of an apartment during that range" and gives one clear expected figure for the variance).
- How far back do the old rents go, and are they entered screen by screen or from Excel? → **Recommend: an Excel bulk upload**, same style as the existing ones.

---

## R3-05 — Variance report (Batch L)

**Client:** point 2 (first report).

**Findings:** no such report. The pieces exist: the expected-rent calculation (occupancy report) and received income (`IncomeRecord`, Paid/Partial).

**To do:** new report per flat for a date range: expected rent, received rent, difference; XLSX export. **Build after Batches J and K**, otherwise the expected figures are wrong.

**Work:** medium (mostly reuse; depends on J and K).

**Questions**
- Rent only, or rent + maintenance + water? → **Recommend: rent only to start**; maintenance and water can be added as extra columns later.

---

## R3-06 — Sorting on every column (Batch M)

**Client:** point 3.

**Findings**
- The shared `DataTable.jsx` has `enableSorting: false`; `CommonTable.jsx` shows a decorative chevron only. About 15 list screens are affected.
- Lists are **paged on the server**, and **no list endpoint accepts a sort parameter**. Browser-only sorting would sort just the current page, which is misleading.

**To do:** sort parameters on every list endpoint, then clickable sortable headers in the shared table.

**Work:** large (simple but repetitive, backend + frontend).

**Questions**
- Every table, or the main lists and reports first? → **Recommend: main lists and reports first** (Income, Expenses, Apartments, Tenants, Occupancy, the new reports), then the rest, in smaller releases.

---

## R3-08 — Email reminders too frequent; reminder settings (Batch O)

**Client message (2026-12-18):**
> I have one issue the email notifications are very frequent .. can you firstly check and tell me which tasks are assigned to email reminders .. ? And if we can add a configuration to send emails in a configured frequency and when to start it

**Verdict:** change request (behaviour works as built; client wants it configurable and less frequent). Analyzed 2026-12-18 against `roy`.

**Findings (code)**
- All automatic emails come from `ReminderBackgroundService` (registered in `ConfigureServices.cs`). It runs 10 s after app start, then every 24 h counted from that start, so the send time moves after every deploy/restart.
- Three steps send email; all hard-coded:
  | Reminder | Starts | Repeats | Email shape |
  |---|---|---|---|
  | Pending maintenance | when a request becomes Pending | daily until status changes | one digest listing every Pending request |
  | AMC expiry | 30 days before `EndDate` | daily | **one email per contract** |
  | Lease expiry | 7 days before `LeaseEndDate` | daily | **one email per tenant** |
- Recipients: users with `ReceiveEmailNotifications = true` (default) and module access (`HasPermissionForType`: Operations = vendors/equipment/amc_contracts/maintenance; Properties = buildings/owners/apartments/tenants). Role `admin` gets everything.
- "Already sent today" check uses the UTC date on `EmailReminderLog` (per reminder type + entity + user).
- No reminder settings exist (`Setting` has none). Only control: the per-user on/off switch.
- One-off emails (OTP, account created/deactivated, SMTP test) are action-triggered and out of scope.
- Side note: the `Pending` enum comment says only the job sets it, but the create/update/status validators accept `Pending` and no service check blocks it. Not changed in this batch.
- There is no super admin role; roles are `admin`, `property_manager`, `accountant`, `viewer`.

**Client answers (2026-12-19)**
- Reminders repeat **weekly** (AMC, lease).
- Start **30 days** before AMC end or lease end.
- Pending maintenance: **once every 2 days**.

**Agreed design (developer 2026-12-19)**
1. **One short summary email per module per user**, e.g. "12 AMC contracts expiring within the next 30 days" + link to the app. No per-item list. Replaces the per-contract / per-tenant emails and the maintenance item list.
2. **Settings page, role `admin` only**, two audiences: **Admins** (role `admin`) and **Other users** (all other roles, still filtered by module access). Each audience × reminder type (Maintenance, AMC, Lease) has: Enabled, Start days before (not for Maintenance), Repeat every N days.
3. **Defaults** (both audiences): Maintenance every 2 days; AMC start 30, every 7; Lease start 30, every 7. Lease start moves from 7 to 30 days.
4. **Fixed daily send time**, one global setting, default **09:00 IST**. Job checks hourly and sends once the time has passed (fixes drift after restarts).
5. **Frequency:** send a module summary to a user only if their last summary for that module was at least N days ago (by date). Reuses `EmailReminderLog` with new per-module reminder types (no entity). Existing log rows untouched.
6. **Storage:** new `ReminderSettings` table via **schema-only, additive migration; no seed rows**. Missing row = code defaults; a row is written only when an admin saves.
7. In-app notifications unchanged, except the lease notification now starts **30 days** before (was 7), fixed like AMC (in-app notifications are shared by all users, so they can't follow per-audience settings). Per-user "Receive email notifications" switch stays as the master off switch.

**Batches**
- **O1 backend (done 2026-12-19):** `reminder_settings` table + nullable `settings.ReminderSendTime`, admin-only `GET`/`PUT /api/settings/reminders` (GET also returns the defaults; "Reset to defaults" fills the form, Save applies it, so no reset endpoint), `ReminderBackgroundService` rewrite (hourly tick, per-audience settings, frequency check, summary emails), Postman S-05/S-06. Report: [reports/BATCH-O1-backend.md](reports/BATCH-O1-backend.md).
- **O2 frontend (done 2026-12-19):** new admin-only tab **Settings → Email Reminders** (send time; sub-tabs Admins | Other users; 3 cards each; Save, Reset to defaults). Report: [reports/BATCH-O2-frontend.md](reports/BATCH-O2-frontend.md).

**Email link (checked in O1):** `AppSettings.AppUrl` is the container's internal address (`docker-compose.yml`), not the site. The emails link to `EmailTemplateBuilder.WebsiteUrl` (`https://ardh.co.in/`, already used in every email footer) + the module path. Test-server emails therefore also link to the live site, the same as the existing footer.

**Work:** medium (backend job rewrite + one settings screen). Migration needs approval before release.
