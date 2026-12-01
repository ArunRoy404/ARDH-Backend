Status: IMPLEMENTED — committed on roy; visual review deferred to the other agent per developer instruction.

Commit: aa6494a6e6ce0c9fc2e2cebb5da214c494211bc4

Files changed:
- src/components/OccupancyReports/OccupancyReportsList/OccupancyReportsList.jsx
- src/components/shared/BulkUpload/BulkUploadAttachmentsPicker.jsx
- src/components/shared/BulkUpload/BulkUploadDropzone.jsx
- src/components/OwnerDetails/OwnerPropertiesList.jsx

A1: ListSkeleton uses columns.length || 10. No other occupancy page behavior changed.

A2 (1): Selected zip details use "1 file" for exactly one and "<n> files" otherwise; en-US number formatting and the null/undefined behavior are retained.
A2 (2): Both picker button class lists now include dark:border-muted-foreground dark:text-foreground. These give both buttons the same more visible dark outline/text while leaving light styles unchanged. The shared outline variant was not modified. The Excel button's existing label is "Browse Files" and was preserved.
A2 (3): Click, hover, drag-and-drop, keyboard handlers, input handling, and uploading logic were not changed.

A3 (1): Added search state, onSearch={setSearch}, value={search}, and the requested placeholder.
A3 (2): Filters client-side using a trimmed, case-insensitive query on flatNumber || flat, buildingName || building, and apartmentType || type. Values are converted safely to strings; empty/whitespace search returns all rows.
A3 (3): Both table and cards receive filteredData and key={search}, resetting each component's local pagination to page 1 when the search changes.
A3 (4): Heading retains the full data.length. Existing empty messages remain: table "No results found." and cards "No properties found.".

Light/dark/phone check: Not completed. Browser-based testing was stopped after the developer instructed never to open Chrome or perform this type of testing; another agent will handle review. No visual or interaction pass is claimed. A temporary in-memory local preview server was stopped; no preview files were added to the repository.

Build/lint:
- npm.cmd run build: PASS (Vite production build). Existing unresolved <path-to-image> CSS warning was emitted.
- npm.cmd run lint: 28 errors / 15 warnings, within the maximum 29 errors / 15 warnings. No diagnostics in the four changed files. Removing the unused React import from OwnerPropertiesList accounts for one fewer error than the stated limit. Repository-wide lint exits 1 due to errors in other files.
- git diff --check: PASS.
- npm.cmd was used because PowerShell blocks npm.ps1 under the existing execution policy; no policy settings changed.

Branch roy was confirmed first, with a clean starting tree. Exactly one commit was made on roy; final frontend working tree is clean. No push, main changes, deployment, production server action, backend code change, or new dependency. This report is written only in the backend repo and is not committed.